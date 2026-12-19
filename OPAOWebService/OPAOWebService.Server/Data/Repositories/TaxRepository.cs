using Dapper;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using Oracle.ManagedDataAccess.Client;
using Serilog;
using System;

namespace OPAOWebService.Server.Data.Repositories
{
    /// <summary>
    /// Repository implementation for Oracle tax data operations using Dapper with strongly typed bind parameters
    /// and tuned command timeout settings.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 18-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TaxRepository.cs</para>
    /// </remarks>
    public class TaxRepository : ITaxRepository
    {
        private readonly IDatabaseConnection _dbConnection;
        private readonly int _commandTimeout;

        public TaxRepository(IDatabaseConnection dbConnection, OracleConnectionSettings oracleSettings)
        {
            _dbConnection = dbConnection ?? throw new ArgumentNullException(nameof(dbConnection));
            _commandTimeout = oracleSettings?.CommandTimeoutSeconds > 0 ? oracleSettings.CommandTimeoutSeconds : 30;
        }

        public int GetCurrentTaxYear()
        {
            using OracleConnection conn = _dbConnection.CreateConnection();
            conn.Open();
            string sqlQuery = DatabaseQueries.GetCurrentTaxYearQuery();
            var result = conn.QueryFirstOrDefault<int?>(sqlQuery, commandTimeout: _commandTimeout);
            return result ?? -1;
        }

        public bool IsValidParcelId(string parcelId, int taxYear)
        {
            using OracleConnection conn = _dbConnection.CreateConnection();
            try
            {
                conn.Open();
                string sqlQuery = DatabaseQueries.IsValidParcelIdQuery();
                var result = conn.ExecuteScalar<string>(
                    sqlQuery,
                    new { parid = parcelId, taxyr = taxYear },
                    commandTimeout: _commandTimeout);
                return string.Equals(result, "true", StringComparison.OrdinalIgnoreCase);
            }
            catch (OracleException ex)
            {
                Log.ForContext("SourceContext", "Database")
                   .Error(ex, "Oracle Error validating Parid: {Parid}", parcelId);
                throw;
            }
        }
    }
}
