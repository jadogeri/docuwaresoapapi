using IasworldTransactionService;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Providers;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Health;
using OPAOWebService.Server.Infrastructure.Proxy;
using OPAOWebService.Server.Infrastructure.Proxy.Interfaces;
using System;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    /// <summary>
    /// Configures and registers external integrations (iasWorld WCF clients, Keyed DI,
    /// Cached ChannelFactory, Oracle connection pooling, and Resilient HttpClient).
    /// </summary>
    public static class ExternalIntegrationExtensions
    {
        public static IServiceCollection AddExternalIntegrations(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var submitMode = ParseSubmitMode(configuration[EnvironmentVariables.IAS_SUBMIT_MODE] ?? "Save");

            services.AddOptions<IasSettings>()
                .Configure(options =>
                {
                    options.EndpointAddress = configuration[EnvironmentVariables.IAS_ENDPOINT_ADDRESS]
                        ?? configuration["IasSettings:EndpointAddress"]
                        ?? "https://iasworld.opao.local/Transaction.svc";
                    options.GisEndpointAddress = configuration[EnvironmentVariables.IAS_GIS_ENDPOINT_ADDRESS]
                        ?? configuration["IasSettings:GisEndpointAddress"]
                        ?? "https://iasworld.opao.local/gis/Transaction.svc";
                    options.Username = configuration[EnvironmentVariables.IAS_USERNAME]
                        ?? configuration["IasSettings:Username"]
                        ?? "placeholder";
                    options.Password = configuration[EnvironmentVariables.IAS_PASSWORD]
                        ?? configuration["IasSettings:Password"]
                        ?? "placeholder";
                    options.Jur = configuration[EnvironmentVariables.IAS_JUR]
                        ?? configuration["IasSettings:Jur"]
                        ?? "OPAO";
                    options.SubmitMode = submitMode;
                })
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // iasWorld WCF Client, Cached ChannelFactory & Keyed DI (standard vs gis)
            services.AddSingleton<ITransactionBindingProvider, WsBindingProvider>();
            services.AddSingleton<CachedTransactionChannelFactory>();
            services.AddSingleton<ITransactionGetRequestFactory, TransactionGetRequestFactory>();
            services.AddScoped<ITransactionClientFactory, TransactionClientFactory>();
            services.AddKeyedScoped<ITransactionClientFactory, TransactionClientFactory>("standard");
            services.AddKeyedScoped<ITransactionClientFactory, TransactionClientFactory>("gis");
            services.AddScoped<ITransactionServiceProxy, TransactionServiceProxy>();
            services.AddScoped<ITransactionManager, IasWorldTransactionManager>();

            // Typed HTTP Client with Microsoft.Extensions.Http.Resilience (Retries + Circuit Breaker + Timeouts)
            services.AddHttpClient<IasWorldHttpClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(15);
            })
            .AddStandardResilienceHandler();

            // Oracle Database Connection with explicit Pool Size & Timeout tuning
            int minPool = int.TryParse(configuration["Oracle:MinPoolSize"], out var minP) ? minP : 2;
            int maxPool = int.TryParse(configuration["Oracle:MaxPoolSize"], out var maxP) ? maxP : 50;
            int connTimeout = int.TryParse(configuration["Oracle:ConnectionTimeoutSeconds"], out var ct) ? ct : 30;
            int cmdTimeout = int.TryParse(configuration["Oracle:CommandTimeoutSeconds"], out var cmdT) ? cmdT : 30;

            var oracleConnectionString = BuildOracleConnectionString(configuration, minPool, maxPool, connTimeout);
            services.AddSingleton(new OracleConnectionSettings(oracleConnectionString, minPool, maxPool, connTimeout, cmdTimeout));
            services.AddScoped<IDatabaseConnection, DatabaseConnection>();

            return services;
        }

        private static TransactionSubmitMode ParseSubmitMode(string rawMode)
        {
            var normalized = rawMode.Trim().Replace("_", "", StringComparison.OrdinalIgnoreCase);
            if (!Enum.TryParse<TransactionSubmitMode>(normalized, ignoreCase: true, out var mode) ||
                !Enum.IsDefined(typeof(TransactionSubmitMode), mode))
            {
                throw new InvalidOperationException(
                    $"Invalid IAS_SUBMIT_MODE '{rawMode}'. Allowed values are: Save, Commit, Validate, Force_Commit.");
            }
            return mode;
        }

        private static string BuildOracleConnectionString(
            IConfiguration configuration,
            int minPoolSize,
            int maxPoolSize,
            int connectionTimeout)
        {
            var template = configuration[EnvironmentVariables.ORACLE_CONNECTION_STRING]
                ?? "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={0})(PORT={1}))(CONNECT_DATA=(SID={2})));User Id={3};Password={4};";
            var host = configuration[EnvironmentVariables.ORACLE_HOST] ?? "placeholder";
            var port = configuration[EnvironmentVariables.ORACLE_PORT] ?? "1521";
            var sid = configuration[EnvironmentVariables.ORACLE_SID] ?? "placeholder";
            var user = configuration[EnvironmentVariables.ORACLE_USERNAME] ?? "placeholder";
            var password = configuration[EnvironmentVariables.ORACLE_PASSWORD] ?? "placeholder";

            string baseConn = string.Format(template, host, port, sid, user, password);
            if (!baseConn.Contains("Min Pool Size", StringComparison.OrdinalIgnoreCase))
            {
                baseConn = $"{baseConn.TrimEnd(';')};Min Pool Size={minPoolSize};Max Pool Size={maxPoolSize};Connection Timeout={connectionTimeout};";
            }
            return baseConn;
        }
    }
}
