using Microsoft.AspNetCore.Hosting;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.DTO.Responses;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Business
{
    public class LogService : ILogService
    {
        private readonly string _logDirectory;

        public LogService(IWebHostEnvironment env)
        {
            _logDirectory = Path.Combine(env.ContentRootPath, "logs");
        }

        public async Task<List<LogEntryDto>> GetApiLogsAsync()
        {
            var logs = new List<LogEntryDto>();
            if (!Directory.Exists(_logDirectory)) return logs;

            var logFiles = Directory.GetFiles(_logDirectory, "api-log*.json")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Take(10);

            foreach (var file in logFiles)
            {
                try
                {
                    using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var reader = new StreamReader(stream);

                    string? line;
                    while ((line = await reader.ReadLineAsync()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        try
                        {
                            using var doc = JsonDocument.Parse(line);
                            var root = doc.RootElement;

                            string? datetime = GetStringProp(root, "Timestamp", "datetime", "@t");
                            string? level = GetStringProp(root, "Level", "level", "@l") ?? "Information";
                            string? message = GetStringProp(root, "RenderedMessage", "MessageTemplate", "message", "@mt");
                            string? exception = GetStringProp(root, "Exception", "exception", "@x");
                            string? tier = GetStringProp(root, "Tier", "tier");
                            string? parcelId = GetStringProp(root, "ParcelId", "parcelId");
                            string? traceId = GetStringProp(root, "TraceId", "traceId");

                            if (root.TryGetProperty("Properties", out var props) && props.ValueKind == JsonValueKind.Object)
                            {
                                tier ??= GetStringProp(props, "Tier", "SourceContext") ?? "Infrastructure";
                                parcelId ??= GetStringProp(props, "ParcelId", "Parid");
                                traceId ??= GetStringProp(props, "TraceId", "RequestId");
                            }

                            logs.Add(new LogEntryDto
                            {
                                Datetime = datetime ?? DateTime.UtcNow.ToString("O"),
                                Level = level,
                                Tier = tier ?? "Infrastructure",
                                ParcelId = parcelId,
                                Message = message,
                                Exception = exception,
                                TraceId = traceId
                            });
                        }
                        catch
                        {
                            // Skip malformed lines
                        }
                    }
                }
                catch
                {
                    // Skip unreadable log files
                }
            }

            return logs
                .OrderByDescending(l => DateTime.TryParse(l.Datetime, out var dt) ? dt : DateTime.MinValue)
                .Take(500)
                .ToList();
        }

        private static string? GetStringProp(JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
                    return prop.GetString();
            }
            return null;
        }
    }
}
