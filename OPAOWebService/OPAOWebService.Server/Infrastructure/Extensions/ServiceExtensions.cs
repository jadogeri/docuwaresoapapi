using Microsoft.Extensions.DependencyInjection;
using OPAOWebService.Server.Business;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Repositories;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Middleware;
using OPAOWebService.Server.Infrastructure.Realtime;
using OPAOWebService.Server.Infrastructure.Security;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Infrastructure.Soap;
using OPAOWebService.Server.Services;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddProjectServices(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();

            // Business & Data Layers
            services.AddScoped<ITaxService, TaxService>();
            services.AddScoped<ITaxRepository, TaxRepository>();

            services.AddScoped<ILogService, LogService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IAuditService, AuditService>();

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IAuditRepository, AuditRepository>();

            // SQLite, Security, Idempotency & Caching
            services.AddSingleton<ISqliteDBFactory, SqliteDBFactory>();
            services.AddSingleton<IArgon2Service, Argon2Service>();
            services.AddSingleton<ITokenService, TokenService>();
            services.AddSingleton<IIdempotencyService, IdempotencyService>();

            // Real-time SignalR & Channel-backed Background Worker
            services.AddSingleton<AuditChannelQueue>();
            services.AddHostedService<TransactionAuditWorker>();

            // Custom Middleware & CoreWCF Behaviors
            services.AddTransient<AuditContextMiddleware>();
            services.AddSingleton<SoapMessageInspector>();
            services.AddSingleton<SoapErrorHandler>();
            services.AddSingleton<OpaoSoapServiceBehavior>();

            // CoreWCF SOAP Service
            services.AddScoped<OPAOService>();

            return services;
        }
    }
}
