using OPAOWebService.Server.Infrastructure.Logger.Interfaces;
using Serilog;
using Serilog.Events;
using System;
using System.Diagnostics;
using System.IO;

namespace OPAOWebService.Server.Infrastructure.Logger
{
    /// <summary>
    /// Implements the logging configuration using Serilog.
    /// Configures multiple file sinks with specific filtering for Database and General application logs.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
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
                string logDirectory = Path.Combine(AppContext.BaseDirectory, "logs");

                Debug.WriteLine($"Serilog: log directory path: {logDirectory}");

                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }

                // Native Func<LogEvent, bool> predicate replacing Serilog.Expressions string filter
                Func<LogEvent, bool> isOracleOrDbLog = logEvent =>
                    (logEvent.Properties.TryGetValue("SourceContext", out var sourceContext) &&
                     sourceContext.ToString().Trim('"').Equals("Database", StringComparison.OrdinalIgnoreCase)) ||
                    logEvent.RenderMessage().Contains("DB Error", StringComparison.OrdinalIgnoreCase) ||
                    (logEvent.Exception != null &&
                     logEvent.Exception.ToString().Contains("Oracle", StringComparison.OrdinalIgnoreCase));

                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Debug()

                    // FILE A: General Logs (Excludes Oracle/DB)
                    .WriteTo.Logger(lc => lc
                        .Filter.ByExcluding(isOracleOrDbLog)
                        .WriteTo.File(
                            path: Path.Combine(logDirectory, "general-exceptions-.txt"),
                            rollingInterval: RollingInterval.Day,
                            fileSizeLimitBytes: 10 * 1024 * 1024,
                            retainedFileCountLimit: 14))

                    // FILE B: Database Logs (Includes ONLY Oracle/DB)
                    .WriteTo.Logger(lc => lc
                        .Filter.ByIncludingOnly(isOracleOrDbLog)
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
                Debug.WriteLine("SERILOG CRITICAL INIT FAILURE: " + ex.ToString());
            }
        }
    }
}
