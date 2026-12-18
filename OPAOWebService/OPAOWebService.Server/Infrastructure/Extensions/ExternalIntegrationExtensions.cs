using IasworldTransactionService;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Providers;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Proxy;
using OPAOWebService.Server.Infrastructure.Proxy.Interfaces;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    /// <summary>
    /// Provides extension methods for configuring and registering external integrations
    /// (iasWorld SOAP clients and Oracle database connections) into the dependency injection container.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ExternalIntegrationExtensions.cs</para>
    /// </remarks>
    public static class ExternalIntegrationExtensions
    {
        /// <summary>
        /// Validates required environment settings and registers iasWorld WCF services and Oracle database providers.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add services to.</param>
        /// <param name="configuration">The application <see cref="IConfiguration"/> source.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> for chaining.</returns>
        public static IServiceCollection AddExternalIntegrations(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var submitMode = ParseSubmitMode(configuration[EnvironmentVariables.IAS_SUBMIT_MODE]);

            services.AddOptions<IasSettings>()
                .Configure(options =>
                {
                    options.EndpointAddress = GetRequiredValue(configuration, EnvironmentVariables.IAS_ENDPOINT_ADDRESS);
                    options.GisEndpointAddress = GetRequiredValue(configuration, EnvironmentVariables.IAS_GIS_ENDPOINT_ADDRESS);
                    options.Username = GetRequiredValue(configuration, EnvironmentVariables.IAS_USERNAME);
                    options.Password = GetRequiredValue(configuration, EnvironmentVariables.IAS_PASSWORD);
                    options.Jur = GetRequiredValue(configuration, EnvironmentVariables.IAS_JUR);
                    options.SubmitMode = submitMode;
                });

            // iasWorld WCF Client & Proxy Pipeline
            services.AddSingleton<ITransactionBindingProvider, WsBindingProvider>();
            services.AddSingleton<ITransactionGetRequestFactory, TransactionGetRequestFactory>();
            services.AddScoped<ITransactionClientFactory, TransactionClientFactory>();
            services.AddScoped<ITransactionServiceProxy, TransactionServiceProxy>();
            services.AddScoped<ITransactionManager, IasWorldTransactionManager>();

            // Oracle Database Connection
            var oracleConnectionString = BuildOracleConnectionString(configuration);
            services.AddSingleton(new OracleConnectionSettings(oracleConnectionString));
            services.AddScoped<IDatabaseConnection, DatabaseConnection>();

            return services;
        }

        private static TransactionSubmitMode ParseSubmitMode(string? rawMode)
        {
            if (string.IsNullOrWhiteSpace(rawMode))
            {
                throw new InvalidOperationException(
                    "IAS_SUBMIT_MODE is missing. Allowed values are: Save, Commit, Validate, Force_Commit.");
            }

            var normalized = rawMode.Trim().Replace("_", "", StringComparison.OrdinalIgnoreCase);

            if (!Enum.TryParse<TransactionSubmitMode>(normalized, ignoreCase: true, out var mode) ||
                !Enum.IsDefined(typeof(TransactionSubmitMode), mode))
            {
                throw new InvalidOperationException(
                    $"Invalid IAS_SUBMIT_MODE '{rawMode}'. Allowed values are: Save, Commit, Validate, Force_Commit.");
            }

            return mode;
        }

        private static string BuildOracleConnectionString(IConfiguration configuration)
        {
            var template = GetRequiredValue(configuration, EnvironmentVariables.ORACLE_CONNECTION_STRING);
            var host = GetRequiredValue(configuration, EnvironmentVariables.ORACLE_HOST);
            var port = configuration[EnvironmentVariables.ORACLE_PORT] ?? "1521";
            var sid = GetRequiredValue(configuration, EnvironmentVariables.ORACLE_SID);
            var user = GetRequiredValue(configuration, EnvironmentVariables.ORACLE_USERNAME);
            var password = GetRequiredValue(configuration, EnvironmentVariables.ORACLE_PASSWORD);

            return string.Format(template, host, port, sid, user, password);
        }

        private static string GetRequiredValue(IConfiguration configuration, string key)
        {
            var value = configuration[key];
            if (string.IsNullOrWhiteSpace(value) || value == "placeholder")
            {
                throw new InvalidOperationException(
                    $"Configuration key '{key}' is missing or still set to 'placeholder'. " +
                    "Set it in .NET User Secrets (Development) or IIS App Pool Environment Variables (Server).");
            }
            return value;
        }
    }
}
