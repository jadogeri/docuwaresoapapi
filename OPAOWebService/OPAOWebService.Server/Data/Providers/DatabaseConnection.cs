using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using Oracle.ManagedDataAccess.Client;

namespace OPAOWebService.Server.Data.Providers
{
    /// <summary>
    /// Implementation of IDatabaseConnection for Oracle using Managed Data Access.
    /// Wraps <see cref="OracleConnectionSettings"/> to create configured Oracle connections.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> DatabaseConnection.cs</para>
    /// </remarks>
    public class DatabaseConnection : IDatabaseConnection
    {
        private readonly OracleConnectionSettings _settings;

        public DatabaseConnection(OracleConnectionSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Retrieves the pre-configured Oracle connection string.
        /// </summary>
        /// <returns>A fully formatted Oracle connection string.</returns>
        public string GetConnectionString() => _settings.ConnectionString;

        /// <summary>
        /// Instantiates a new OracleConnection using the configured connection string.
        /// </summary>
        /// <returns>An un-opened <see cref="OracleConnection"/> object.</returns>
        public OracleConnection CreateConnection() => new OracleConnection(_settings.ConnectionString);
    }
}
