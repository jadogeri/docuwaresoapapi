namespace OPAOWebService.Server.Infrastructure.Configuration
{
    /// <summary>
    /// Holds the formatted Oracle database connection string and pooling/timeout tuning parameters.
    /// </summary>
    public record OracleConnectionSettings(
        string ConnectionString,
        int MinPoolSize = 2,
        int MaxPoolSize = 50,
        int ConnectionTimeoutSeconds = 30,
        int CommandTimeoutSeconds = 30);

    public class DataProtectionSettings
    {
        public const string SectionName = "DataProtection";
        public string KeyPath { get; set; } = @"C:\Keys\OPAOWebService\";
        public string ApplicationName { get; set; } = "OPAOWebService";
    }

    public class CorsSettings
    {
        public const string SectionName = "Cors";
        public string[] AllowedOrigins { get; set; } =
        [
            "https://localhost:59959",
            "https://localhost:7169",
            "http://localhost:5173"
        ];
    }

    public class RateLimitingSettings
    {
        public const string SectionName = "RateLimiting";
        public int GlobalPermitLimit { get; set; } = 120;
        public int GlobalWindowSeconds { get; set; } = 60;
        public int AuthPermitLimit { get; set; } = 20;
        public int AuthWindowSeconds { get; set; } = 60;
    }
}
