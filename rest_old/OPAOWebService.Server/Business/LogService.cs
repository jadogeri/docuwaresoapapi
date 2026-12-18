

using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Models.DTOs;
using System.Text.Json;

namespace OPAOWebService.Server.Business
{
    /// <summary>
    /// Provides service layer logic for reading, parsing, and aggregating structured application logs.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 11-JUN-2026</para>
    /// <para><strong>Version:</strong> 1.1.0</para>
    /// <para><strong>File:</strong> LogService.cs</para>
    /// </remarks>
    public class LogService : ILogService
    {
        private readonly string _logPath;

        public LogService(IWebHostEnvironment env)
        {
            // Path to your daily rolling log file
            _logPath = Path.Combine(env.ContentRootPath, "logs", $"api-logs-{DateTime.Now:yyyyMMdd}.json");
        }

        public async Task<List<LogEntry>> GetApiLogsAsync()
        {
            var logs = new List<LogEntry>();

            // 1. Get the directory path (Assuming _logPath was just a file, get its folder)
            string logDirectory = Path.GetDirectoryName(_logPath);
            if (!Directory.Exists(logDirectory)) return logs;

            // 2. Find all files matching the pattern (e.g., api-logs-*.json)
            // Adjust "api-logs-*.json" to match your actual filename prefix
            var logFiles = Directory.GetFiles(logDirectory, "api-logs-*.json");

            foreach (var file in logFiles)
            {
                // Use FileShare.ReadWrite so we don't crash if Serilog is currently writing to the file
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream);

                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        var entry = JsonSerializer.Deserialize<LogEntry>(line, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
                        if (entry != null) logs.Add(entry);
                    }
                    catch { /* Skip malformed lines in older or corrupted files */ }
                }
            }

            // 3. Sort all combined logs by date (newest first)
            return logs.OrderByDescending(l => l.Datetime).ToList();
        }

    }


}
