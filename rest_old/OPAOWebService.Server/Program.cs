using Microsoft.AspNetCore.DataProtection;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Infrastructure.Extensions;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Models.Entities;
using OPAOWebService.Shared.Constants;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis; // Added to enable code coverage exclusions
using System.IO;

namespace OPAOWebService.Server
{
    // =========================================================================
    // EXCLUDED FROM CODE COVERAGE: This attribute explicitly instructs the test
    // platform engine to drop this class from the hierarchy results window.
    // =========================================================================
    [ExcludeFromCodeCoverage]
    public class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                ConsoleHelper.DisplayApplicationLogo();

                // Keep this enabled during development to view detailed JWT payload details on error
                Microsoft.IdentityModel.Logging.IdentityModelEventSource.ShowPII = true;

                DotNetEnv.Env.Load();

                var builder = WebApplication.CreateBuilder(args);

                // Explicitly set the SQLCipher provider
                SQLitePCL.Batteries_V2.Init();

                var logPath = Path.Combine(builder.Environment.ContentRootPath, "logs");

                builder.Configuration.AddEnvironmentVariables();

                builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

                // Retrieve key path from appsettings.json or appsettings.Development.json
                var keyPath = builder.Configuration[AppConfigConstants.DataProtectionConfigPath];

                // Added safety fallback layer to completely prevent ArgumentNullException crashes on startup.
                // If the configuration key is missing, empty, or misspelled, it falls back to your constant default path.
                if (string.IsNullOrWhiteSpace(keyPath))
                {
                    keyPath = AppConfigConstants.DefaultProdPath;
                }

                Console.WriteLine($"key path ==> {keyPath}");
                Debug.WriteLine($"key path ==> {keyPath}");

                // Wrapped inside an automated check. Now cleanly builds the directories if they don't yet exist.
                if (!Directory.Exists(keyPath))
                {
                    Directory.CreateDirectory(keyPath);
                }

                builder.Services.AddDataProtection()
                    .SetApplicationName(AppConfigConstants.ApplicationName)
                    .PersistKeysToFileSystem(new DirectoryInfo(keyPath));

                // CORS STEP 1: Register CORS configuration with the DI services container
                // Because you are authenticating via Cookies, you MUST allow credentials and specify explicit external origins.
                // Replace "http://localhost:3000" with your actual external React deployment URL if it runs on its own server domain!
                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("AllowReactExternalApp", policy =>
                    {
                        policy.WithOrigins("http://localhost:3000", "https://localhost:3000")
                              .AllowAnyMethod()
                              .AllowAnyHeader()
                              .AllowCredentials(); // CRITICAL: Required so browsers send the "AuthToken" cookie across domains
                    });
                });

                builder.Services.AddProjectServices();
                builder.Services.AddSwaggerDocumentation();

                // ADD THIS LINE: Tells your app how to process JWTs and the AuthToken Cookie
                builder.Services.AddJwtAuthentication(builder.Configuration);

                builder.Host.AddSerilogLogging(builder.Configuration, builder.Environment.ContentRootPath);

                builder.Services.AddControllers()
                    .AddJsonOptions(options =>
                    {
                        options.JsonSerializerOptions.UnmappedMemberHandling =
                            System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
                    });

                builder.Services.AddEndpointsApiExplorer();

                var app = builder.Build();

                // OPTIMIZATION 1: Initialize database ONCE at startup, not twice
                app.InitializeDatabase();

                // OPTIMIZATION 2: Consolidated Swagger blocks to keep pipeline readable
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "OPAOWebService v1");
                    options.DocumentTitle = "OPAOWebService Documentation";
                    options.DocExpansion(DocExpansion.List);
                    options.EnableDeepLinking();
                    options.DisplayRequestDuration();
                });

                app.UseHttpsRedirection();

                // OPTIMIZATION 3: Serve SPA assets early so images/scripts bypass Auth evaluations entirely
                app.UseDefaultFiles();
                app.UseStaticFiles();

                // OPTIMIZATION 4: Explicit Routing initialization required for accurate controller mapping
                app.UseRouting();

                // CORS STEP 2: Activate CORS middleware inside the HTTP request pipeline
                // It MUST be placed exactly here: after UseRouting() but strictly before UseAuthentication().
                app.UseCors("AllowReactExternalApp");

                // OPTIMIZATION 5: Authentication MUST execute immediately after Routing and before Authorization
                app.UseAuthentication();
                app.UseAuthorization();

                // Map your API endpoints 
                app.MapControllers();

                // OPTIMIZATION 6: Fallback rule must be the absolute final definition in the mapping engine
                app.MapFallbackToFile("index.html");

                app.Run();
            }
            catch (Exception ex)
            {
                // Safe fallback if system permissions restrict file writing during a critical crash event
                try
                {
                    File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CRASH_LOG.txt"), ex.ToString());
                }
                catch
                {
                    // Suppress nested exceptions if disk access writes fail during a crash loop
                }

                Console.WriteLine(ex.Message);
                throw;
            }
        }
    }
}
