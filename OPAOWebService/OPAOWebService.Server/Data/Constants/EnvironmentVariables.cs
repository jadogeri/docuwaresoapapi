using IasworldTransactionService;
using Microsoft.Extensions.Options;

namespace OPAOWebService.Server.Data.Constants
{
    /// <summary>
    /// Defines standard integer status codes returned in transaction responses to external consumers such as DocuWare.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 11-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> EnvironmentVariables.cs</para>
    /// </remarks>
    public static class EnvironmentVariables
    {
        /// <summary>
        /// Indicates the transaction failed due to validation, parcel lock, or system error.
        /// </summary>
        public const int FAILURE = 0;

        /// <summary>
        /// Indicates the transaction completed and was submitted successfully.
        /// </summary>
        public const int SUCCESS = 1;

        //IAS ENVIRONMENT VARIABLES

        public const string IAS_SUBMIT_MODE = "IAS_SUBMIT_MODE";
        public const string IAS_ENDPOINT_ADDRESS = "IAS_ENDPOINT_ADDRESS";
        public const string IAS_GIS_ENDPOINT_ADDRESS = "IAS_GIS_ENDPOINT_ADDRESS";
        public const string IAS_USERNAME = "IAS_USERNAME";
        public const string IAS_PASSWORD = "IAS_PASSWORD";
        public const string IAS_JUR = "IAS_JUR";


        // ORACLE ENVIRONMENT VARIABLES
        public const string ORACLE_CONNECTION_STRING = "ConnectionStrings:OracleDbConnection";
        public const string ORACLE_HOST = "ORACLE_HOST";
        public const string ORACLE_PORT = "ORACLE_PORT";
        public const string ORACLE_SID = "ORACLE_SID";
        public const string ORACLE_USERNAME = "ORACLE_USERNAME";
        public const string ORACLE_PASSWORD = "ORACLE_PASSWORD";


    }
}

