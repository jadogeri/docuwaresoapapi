using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi; // 👈 CRITICAL: Flat namespace containing all OpenAPI models
using OPAOWebService.Server.Business;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Providers;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Data.Repositories;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Collections.Generic;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddProjectServices(this IServiceCollection services)
        {
            // Cookies creation
            services.AddHttpContextAccessor();

            // Data Protection Decryption
            services.AddSingleton<IConfigProtector, ConfigProtector>();

            // Database Connection
            services.AddSingleton<IDatabaseConnection, DatabaseConnection>();

            services.AddScoped<ITransactionClientFactory, TransactionClientFactory>();
            services.AddScoped<ITransactionGetRequestFactory, TransactionGetRequestFactory>();
            services.AddScoped<ITransactionBindingProvider, IasWorldBindingProvider>();

            // Business & Data Layers
       
            services.AddScoped<ITaxService, TaxService>();
            services.AddScoped<ITaxRepository, TaxRepository>();

            services.AddScoped<ILogService, LogService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IUserRepository, UserRepository>();

            // Register your Sqlite Factory
            services.AddSingleton<ISqliteDBFactory, SqliteDBFactory>();
            services.AddScoped<IArgon2Service, Argon2Service>();
            services.AddSingleton<ITokenService, TokenService>();

            return services;
        }

        // ✅ FIXED MODERN .NET 10 / SWASHBUCKLE 10.1.7 VERSION
        public static void AddSwaggerDocumentation(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "OPAOWebService API",
                    Version = "v1.0.0",
                    Description = "A comprehensive web service for OPAO operations."
                });

            });
        }

    }
}
