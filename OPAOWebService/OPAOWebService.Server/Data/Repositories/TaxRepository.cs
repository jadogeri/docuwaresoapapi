using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using Oracle.ManagedDataAccess.Client;
using Serilog;
using System;
using System.Diagnostics;

namespace OPAOWebService.Server.Data.Repositories
{
    /// <summary>
    /// Repository implementation for tax data operations.
    /// Handles database interactions for tax years and parcel validations using Oracle.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TaxRepository.cs</para>
    /// </remarks>
    public class TaxRepository : ITaxRepository
    {
        private readonly IDatabaseConnection _dbConnection;

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxRepository"/> class.
        /// </summary>
        /// <param name="dbConnection">The database connection factory for Oracle.</param>
        public TaxRepository(IDatabaseConnection dbConnection)
        {
            _dbConnection = dbConnection ?? throw new ArgumentNullException(nameof(dbConnection));
        }

        /// <summary>
        /// Queries the database to retrieve the active tax year from the AASYSJUR table.
        /// </summary>
        /// <returns>The current tax year as an integer; returns -1 if not found.</returns>
        /// <exception cref="Exception">Re-throws database exceptions for WCF fault handling.</exception>
        public int GetCurrentTaxYear()
        {
            int currentTaxYear = -1;

            // 'using' ensures the connection is CLOSED and DISPOSED automatically
            using (OracleConnection conn = _dbConnection.CreateConnection())
            {
                try
                {
                    conn.Open();
                    string sqlQuery = DatabaseQueries.GetCurrentTaxYearQuery();
                    Debug.WriteLine("sql query get tax year: " + sqlQuery);

                    using (OracleCommand cmd = new OracleCommand(sqlQuery, conn))
                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            currentTaxYear = reader.GetInt32(reader.GetOrdinal("THISYEAR"));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Database Error: " + ex.ToString());
                    throw; // Important for WCF to report the fault
                }
            } // <--- Connection closes HERE automatically

            return currentTaxYear;
        }

        /// <summary>
        /// Checks if a parcel is valid for a specific tax year using secure bind variables.
        /// </summary>
        /// <param name="parcelId">The parcel identification string.</param>
        /// <param name="taxYear">The numeric tax year.</param>
        /// <returns>True if the database returns 'true', otherwise false.</returns>
        public bool IsValidParcelId(string parcelId, int taxYear)
        {
            // 'using' ensures the connection is CLOSED and DISPOSED automatically
            using (OracleConnection conn = _dbConnection.CreateConnection())
            {
                try
                {
                    conn.Open();
                    string sqlQuery = DatabaseQueries.IsValidParcelIdQuery();
                    Debug.WriteLine("sql query is valid parid : " + sqlQuery);

                    using (var cmd = new OracleCommand(sqlQuery, conn))
                    {
                        // ADD PARAMETERS HERE - Safe and Secure
                        cmd.Parameters.Add(new OracleParameter("parid", parcelId));
                        cmd.Parameters.Add(new OracleParameter("taxyr", taxYear));

                        var result = cmd.ExecuteScalar()?.ToString();
                        return result == "true";
                    }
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
}
