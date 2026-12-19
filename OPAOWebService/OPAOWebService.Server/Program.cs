using Asp.Versioning;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Extensions;
using OPAOWebService.Server.Infrastructure.Filters;
using OPAOWebService.Server.Infrastructure.Health;
using OPAOWebService.Server.Infrastructure.Logging;
using OPAOWebService.Server.Infrastructure.Middleware;
using OPAOWebService.Server.Infrastructure.Realtime;
using OPAOWebService.Server.Infrastructure.Serialization;
using OPAOWebService.Server.Infrastructure.Soap;
using OPAOWebService.Server.Services;
using OPAOWebService.Server.Services.Interfaces;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Structured Serilog Logging with Secrets Masking Enricher
builder.Host.UseSerilog((context, services, loggerConfig) =>
{
    loggerConfig
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.With(new SecretsMaskingEnricher());
});

// 2. Kestrel Body Size Alignment with IIS web.config (100 MB)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 104_857_600;
});

// 3. Strongly Typed Options + Data Protection API (Cross-platform safe key persistence)
builder.Services.Configure<DataProtectionSettings>(builder.Configuration.GetSection(DataProtectionSettings.SectionName));
builder.Services.Configure<CorsSettings>(builder.Configuration.GetSection(CorsSettings.SectionName));
builder.Services.Configure<RateLimitingSettings>(builder.Configuration.GetSection(RateLimitingSettings.SectionName));

var dpSettings = builder.Configuration.GetSection(DataProtectionSettings.SectionName).Get<DataProtectionSettings>() ?? new DataProtectionSettings();
string resolvedKeyPath = OperatingSystem.IsWindows()
    ? dpSettings.KeyPath
    : Path.Combine(builder.Environment.ContentRootPath, "instance", "keys");
try
{
    Directory.CreateDirectory(resolvedKeyPath);
    builder.Services.AddDataProtection()
        .SetApplicationName(dpSettings.ApplicationName)
        .PersistKeysToFileSystem(new DirectoryInfo(resolvedKeyPath));
}
catch
{
    builder.Services.AddDataProtection().SetApplicationName(dpSettings.ApplicationName);
}

// 4. Problem Details (RFC 9457) + Global Exception Handler
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 5. Controllers, Source-Generated JSON, API Versioning (v1 & v2), OpenAPI
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.TypeInfoResolverChain.Insert(0, OpaoJsonSerializerContext.Default);
    });

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("X-Api-Version"));
}).AddMvc();

builder.Services.AddOpenApi();

// 6. JWT Bearer Authentication & Policy-Based Authorization (No Windows Auth)
builder.Services.AddJwtAndPolicyAuthorization(builder.Configuration);

// 7. CORS Policy (Approved Origins + AllowCredentials for HttpOnly Cookies)
var corsSettings = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
builder.Services.AddCors(options =>
{
    options.AddPolicy("OpaoSpaPolicy", policy =>
    {
        policy.WithOrigins(corsSettings.AllowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// 8. Anti-Forgery, Rate Limiting, Request Timeouts, Response Compression, Caching & SignalR
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

var rateSettings = builder.Configuration.GetSection(RateLimitingSettings.SectionName).Get<RateLimitingSettings>() ?? new RateLimitingSettings();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("global", opt =>
    {
        opt.PermitLimit = rateSettings.GlobalPermitLimit;
        opt.Window = TimeSpan.FromSeconds(rateSettings.GlobalWindowSeconds);
        opt.QueueLimit = 10;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
    options.AddSlidingWindowLimiter("auth", opt =>
    {
        opt.PermitLimit = rateSettings.AuthPermitLimit;
        opt.Window = TimeSpan.FromSeconds(rateSettings.AuthWindowSeconds);
        opt.SegmentsPerWindow = 4;
        opt.QueueLimit = 2;
    });
});

builder.Services.AddRequestTimeouts(options =>
{
    options.DefaultPolicy = new Microsoft.AspNetCore.Http.Timeouts.RequestTimeoutPolicy
    {
        Timeout = TimeSpan.FromSeconds(60)
    };
});

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);

builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("RolesCache", policy => policy.Expire(TimeSpan.FromMinutes(5)).Tag("roles"));
});
builder.Services.AddHybridCache();
builder.Services.AddSignalR();

// 9. HTTP Logging (with sensitive headers redacted) & OpenTelemetry
builder.Services.AddHttpLogging(logging =>
{
    logging.LoggingFields = HttpLoggingFields.RequestMethod |
                            HttpLoggingFields.RequestPath |
                            HttpLoggingFields.ResponseStatusCode |
                            HttpLoggingFields.Duration;
    logging.RequestHeaders.Remove("Authorization");
    logging.RequestHeaders.Remove("Cookie");
});

builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("OPAOWebService", serviceVersion: "2.0.0"))
    .WithTracing(tracing => tracing
        .AddSource("OPAOWebService")
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation());

// 10. Forwarded Headers for IIS / Reverse Proxy
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// 11. Health Checks (SQLite, Oracle, iasWorld, Disk Space)
builder.Services.AddHealthChecks()
    .AddCheck<SqliteHealthCheck>("sqlite")
    .AddCheck<OracleHealthCheck>("oracle")
    .AddCheck<IasWorldHealthCheck>("iasworld")
    .AddCheck<DiskSpaceHealthCheck>("disk");

// 12. Business Services, External Integrations & CoreWCF
builder.Services.AddProjectServices();
builder.Services.AddExternalIntegrations(builder.Configuration);
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();

var app = builder.Build();

// Initialize SQLite tables, built-in roles, and seed initial Root account
app.InitializeDatabase();

// IHostApplicationLifetime hooks for graceful IIS recycle & log flushing
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStarted.Register(() =>
    Log.Information("OPAOWebService v2.0.0 started in {Environment} environment.", app.Environment.EnvironmentName));
lifetime.ApplicationStopping.Register(() =>
    Log.Information("OPAOWebService v2.0.0 stopping — flushing logs and releasing connections."));
lifetime.ApplicationStopped.Register(Log.CloseAndFlush);

// Middleware Pipeline
app.UseForwardedHeaders();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<AuditContextMiddleware>();
app.UseHttpLogging();
app.UseResponseCompression();
app.UseCors("OpaoSpaPolicy");
app.UseRateLimiter();
app.UseRequestTimeouts();
app.UseOutputCache();

// Pre-CoreWCF Token Guard (Short-circuits unauthenticated /OPAOService.svc requests BEFORE CoreWCF)
app.UseMiddleware<CoreWcfTokenGuardMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// CoreWCF SOAP Endpoint & WSDL (Must run BEFORE MapStaticAssets / MapFallbackToFile)
app.UseServiceModel(serviceBuilder =>
{
    var serverAddresses = app.Services.GetService<Microsoft.AspNetCore.Hosting.Server.IServer>()?
        .Features.Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()?.Addresses;

    serviceBuilder.AddService<OPAOService>(serviceOptions =>
    {
        serviceOptions.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment();
        if (serverAddresses == null || serverAddresses.Count == 0)
        {
            serviceOptions.BaseAddresses.Add(new Uri("http://localhost"));
            serviceOptions.BaseAddresses.Add(new Uri("https://localhost"));
        }
    });

    serviceBuilder.ConfigureServiceHostBase<OPAOService>(host =>
    {
        var behavior = app.Services.GetRequiredService<OpaoSoapServiceBehavior>();
        host.Description.Behaviors.Add(behavior);
    });

    var httpsBinding = new BasicHttpBinding(BasicHttpSecurityMode.Transport)
    {
        MaxReceivedMessageSize = 104_857_600
    };
    serviceBuilder.AddServiceEndpoint<OPAOService, ICamaResSoapService>(httpsBinding, "/OPAOService.svc");

    var httpBinding = new BasicHttpBinding
    {
        MaxReceivedMessageSize = 104_857_600
    };
    serviceBuilder.AddServiceEndpoint<OPAOService, ICamaResSoapService>(httpBinding, "/OPAOService.svc");

    var serviceMetadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    serviceMetadataBehavior.HttpGetEnabled = true;
    serviceMetadataBehavior.HttpsGetEnabled = true;
});

// Minimal API Route Group with IEndpointFilter, Typed Results, Anti-Forgery & Embedded IFileProvider
var systemGroup = app.MapGroup("/api/v1/system")
    .AddEndpointFilter<AuditEndpointFilter>();

systemGroup.MapGet("/status", (HttpContext ctx, IWebHostEnvironment env) =>
{
    var dto = new SystemStatusDto
    {
        Service = "OPAOWebService",
        Version = "2.0.0",
        Environment = env.EnvironmentName,
        UtcTime = DateTime.UtcNow,
        TraceId = Activity.Current?.Id ?? ctx.TraceIdentifier
    };
    return TypedResults.Ok(dto);
});

systemGroup.MapGet("/antiforgery-token", (HttpContext ctx, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(ctx);
    return TypedResults.Ok(new { token = tokens.RequestToken, headerName = tokens.HeaderName });
});

systemGroup.MapGet("/templates/cama-res", Results<ContentHttpResult, NotFound> () =>
{
    var provider = new EmbeddedFileProvider(Assembly.GetExecutingAssembly(), "OPAOWebService.Server.Templates");
    var file = provider.GetFileInfo("CamaResTemplate.xml");
    if (!file.Exists) return TypedResults.NotFound();
    using var stream = file.CreateReadStream();
    using var reader = new StreamReader(stream);
    return TypedResults.Content(reader.ReadToEnd(), "application/xml");
}).RequireAuthorization();

// Health Checks Endpoint (/healthz)
app.MapHealthChecks("/healthz", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                durationMs = e.Value.Duration.TotalMilliseconds
            })
        };
        await context.Response.WriteAsJsonAsync(payload);
    }
});

// SignalR Real-Time Notifications Hub
app.MapHub<NotificationHub>("/hubs/notifications");

// REST API Controllers
app.MapControllers();

// Static Assets & React SPA Fallback (Keep AFTER UseServiceModel)
app.UseDefaultFiles();
app.MapStaticAssets();
app.MapFallbackToFile("/index.html");

app.Run();

public partial class Program { }
