using Serilog;
using Serilog.Expressions;
using System;
using System.Diagnostics;
using System.IO;
using System.Web;

namespace OPAOWebService.Infrastructure.Logger
{
    /// <summary>
    /// Implements the logging configuration using Serilog.
    /// Configures multiple file sinks with specific filtering for Database and General application logs.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> LoggingConfig.cs</para>
    /// </remarks>
    public class LoggingConfig : ILoggingConfig
    {
        /// <summary>
        /// Initializes the Serilog logger, defines log directories, and sets up conditional file rolling sinks.
        /// </summary>
        public void Initialize()
        {
            try
            {
                string logDirectory = Path.Combine(HttpRuntime.AppDomainAppPath, "logs");

                Debug.WriteLine($"Serilog: log directory path: {logDirectory}");

                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }

                // THE FIX: We use '@x <> null and @x like "%Oracle%"' 
                // This is the most compatible way to find Oracle errors in .NET 4.8
                string oracleFilter = "SourceContext = 'Database' or @m like '%DB Error%' or (@x is not null and @x like '%Oracle%')";

                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Debug()

                    // FILE A: General Logs (Excludes Oracle/DB)
                    .WriteTo.Logger(lc => lc
                        .Filter.ByExcluding(oracleFilter)
                        .WriteTo.File(
                            path: Path.Combine(logDirectory, "general-exceptions-.txt"),
                            rollingInterval: RollingInterval.Day,
                            fileSizeLimitBytes: 10 * 1024 * 1024,
                            retainedFileCountLimit: 14))

                    // FILE B: Database Logs (Includes ONLY Oracle/DB)
                    .WriteTo.Logger(lc => lc
                        .Filter.ByIncludingOnly(oracleFilter)
                        .WriteTo.File(
                            path: Path.Combine(logDirectory, "database-errors-.txt"),
                            rollingInterval: RollingInterval.Day,
                            fileSizeLimitBytes: 10 * 1024 * 1024,
                            retainedFileCountLimit: 14))

                    // FILE C: Audit Log (Everything)
                    .WriteTo.File(
                        path: Path.Combine(logDirectory, "full-audit-.txt"),
                        rollingInterval: RollingInterval.Day,
                        fileSizeLimitBytes: 10 * 1024 * 1024,
                        retainedFileCountLimit: 14)
                    .CreateLogger();

                //Log.Information("Serilog system initialized successfully.");
            }
            catch (Exception ex)
            {
                // Fallback to Debug window if file logging fails
                System.Diagnostics.Debug.WriteLine("SERILOG CRITICAL INIT FAILURE: " + ex.ToString());
            }
        }
    }
}
