using OPAOWebService.Data.Providers.Interfaces;
using Oracle.ManagedDataAccess.Client;
using Serilog;
using System;
using System.Diagnostics;
using System.Web.Configuration;


namespace OPAOWebService.Models
{
    /// <summary>
    /// Implementation of IDatabaseConnection for Oracle using Managed Data Access.
    /// Handles dynamic connection string construction from Web.config settings.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> DatabaseConnection.cs</para>
    /// </remarks>
    public class DatabaseConnection: IDatabaseConnection
    {

        /// <summary>
        /// Retrieves the connection template and injects credentials from AppSettings.
        /// </summary>
        /// <returns>A fully formatted Oracle connection string.</returns>
        /// <exception cref="Exception">Thrown if the 'OracleIAS' connection string is missing.</exception>
        /// <exception cref="InvalidOperationException">Thrown if One or more required AppSettings are missing.</exception>

        public string GetConnectionString()
        {
            try{ 
                string rawTemplate = WebConfigurationManager.ConnectionStrings["OracleIAS"]?.ConnectionString;

                if (string.IsNullOrEmpty(rawTemplate))
                    throw new Exception("Connection string 'OracleIAS' is missing in Web.config.");

                string host = WebConfigurationManager.AppSettings["DB_HOSTNAME"];
                string port = WebConfigurationManager.AppSettings["DB_PORT"];
                string sid = WebConfigurationManager.AppSettings["DB_SID"];
                string user = WebConfigurationManager.AppSettings["DB_USERNAME"];
                string pass = WebConfigurationManager.AppSettings["DB_PASSWORD"];

                // Validate that critical AppSettings are not null or empty
                if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(port) || string.IsNullOrEmpty(sid) || 
                    string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
                {
                    throw new InvalidOperationException(
                        "One or more required AppSettings (DB_HOSTNAME, DB_PORT, DB_SID, DB_USERNAME, or DB_PASSWORD) are missing.");
                }

                // Inject values into the template
                return string.Format(rawTemplate, host, port, sid, user, pass);
            }
            catch (Exception ex)
            {
                // Log the failure for diagnostics and re-throw with context
                Debug.WriteLine($"[DatabaseConnection.GetConnectionString] Error: {ex.Message}");
                
                throw new Exception("Failed to initialize database connection string. Check Web.config settings.", ex);
            }
        }
        /// <summary>
        /// Instantiates a new OracleConnection using the generated connection string.
        /// </summary>
        /// <returns>An un-opened OracleConnection object.</returns>
        /// <inheritdoc/>
        public OracleConnection CreateConnection()
        {
            return new OracleConnection(GetConnectionString());
        }
    }
}