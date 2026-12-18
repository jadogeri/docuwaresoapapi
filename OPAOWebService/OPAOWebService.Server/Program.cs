using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Microsoft.Extensions.Options;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Extensions;
using OPAOWebService.Server.Services;
using OPAOWebService.Server.Services.Interfaces;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. REST API for React Frontend
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// 2. Shared Business Services, External Integrations (Oracle + iasWorld WCF) & CoreWCF SOAP Server
builder.Services.AddProjectServices();
builder.Services.AddExternalIntegrations(builder.Configuration);

builder.Services.AddScoped<OPAOService>(); // Required if OPAOService has constructor parameters
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();

var app = builder.Build();

// Optional: Verify loaded configuration values on startup (Development only, with secrets masked)
if (app.Environment.IsDevelopment())
{
    var ias = app.Services.GetRequiredService<IOptions<IasSettings>>().Value;
    Console.WriteLine($"[Config Check] IAS Endpoint   : {ias.EndpointAddress}");
    Console.WriteLine($"[Config Check] IAS Username   : {ias.Username}");
    Console.WriteLine($"[Config Check] IAS Password   : {(string.IsNullOrEmpty(ias.Password) ? "(empty)" : "********")}");
    Console.WriteLine($"[Config Check] IAS Jur        : {ias.Jur}");
    Console.WriteLine($"[Config Check] IAS SubmitMode : {ias.SubmitMode}");
    Console.WriteLine($"[Config Check] Oracle Host    : {app.Configuration["ORACLE_HOST"]}");
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// 3. OpenAPI + Interactive UI for React Frontend REST Endpoints
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            // JSON spec: /openapi/v1.json
    app.MapScalarApiReference(); // Visual UI: /scalar/v1
}

// 4. CoreWCF SOAP Endpoint & WSDL (Must run BEFORE MapStaticAssets / MapFallbackToFile)
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<OPAOService>(serviceOptions =>
    {
        serviceOptions.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment();
    });

    // Use BasicHttpSecurityMode.Transport for HTTPS
    var httpsBinding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
    serviceBuilder.AddServiceEndpoint<OPAOService, ICamaResSoapService>(
        httpsBinding, "/OPAOService.svc");

    // Optional: Also allow plain HTTP if needed
    serviceBuilder.AddServiceEndpoint<OPAOService, ICamaResSoapService>(
        new BasicHttpBinding(), "/OPAOService.svc");

    var serviceMetadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    serviceMetadataBehavior.HttpGetEnabled = true;
    serviceMetadataBehavior.HttpsGetEnabled = true;
});

app.MapControllers();

// 5. Static Files & React SPA Fallback (Keep AFTER UseServiceModel)
app.UseDefaultFiles();
app.MapStaticAssets();
app.MapFallbackToFile("/index.html");

app.Run();
