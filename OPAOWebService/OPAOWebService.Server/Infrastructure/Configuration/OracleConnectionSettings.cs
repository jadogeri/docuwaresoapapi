namespace OPAOWebService.Server.Infrastructure.Configuration
{
    /// <summary>
    /// Holds the formatted Oracle database connection string built at application startup.
    /// </summary>
    /// <param name="ConnectionString">The formatted Oracle connection string.</param>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> OracleConnectionSettings.cs</para>
    /// </remarks>
    public record OracleConnectionSettings(string ConnectionString);
}
