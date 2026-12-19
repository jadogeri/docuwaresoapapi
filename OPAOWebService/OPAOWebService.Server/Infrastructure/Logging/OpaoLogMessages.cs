using Microsoft.Extensions.Logging;
using Serilog.Core;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace OPAOWebService.Server.Infrastructure.Logging
{
    /// <summary>
    /// Compile-time source-generated structured logging methods ([LoggerMessage]) for zero-allocation logging.
    /// </summary>
    public static partial class OpaoLogMessages
    {
        [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Started valuation update for ParcelId={ParcelId} by Actor={Actor}")]
        public static partial void LogValuationStarted(this ILogger logger, string parcelId, string actor);

        [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Completed valuation update for ParcelId={ParcelId} Status={Status}")]
        public static partial void LogValuationCompleted(this ILogger logger, string parcelId, string status);

        [LoggerMessage(EventId = 1003, Level = LogLevel.Warning, Message = "Duplicate valuation request blocked by IdempotencyGuard for Key={IdempotencyKey}")]
        public static partial void LogDuplicateTransactionBlocked(this ILogger logger, string idempotencyKey);

        [LoggerMessage(EventId = 2001, Level = LogLevel.Information, Message = "Authentication succeeded for Email={Email} Role={Role} Channel={Channel}")]
        public static partial void LogAuthSucceeded(this ILogger logger, string email, string role, string channel);

        [LoggerMessage(EventId = 2002, Level = LogLevel.Warning, Message = "Authentication failed for Email={Email} Channel={Channel}")]
        public static partial void LogAuthFailed(this ILogger logger, string email, string channel);
    }

    /// <summary>
    /// Serilog enricher that masks passwords, tokens, security keys, and connection-string secrets
    /// before logs are written to disk.
    /// </summary>
    public class SecretsMaskingEnricher : ILogEventEnricher
    {
        private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Password", "NewPassword", "CurrentPassword", "Token", "AuthToken",
            "SecurityKey", "OldSecurityKey", "NewSecurityKey", "SecretKey", "Authorization"
        };

        private static readonly Regex ConnectionPasswordRegex = new(
            @"(Password\s*=\s*)([^;""'\s]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex BearerTokenRegex = new(
            @"(Bearer\s+)[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            foreach (var prop in new List<KeyValuePair<string, LogEventPropertyValue>>(logEvent.Properties))
            {
                if (SensitivePropertyNames.Contains(prop.Key))
                {
                    logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty(prop.Key, "********"));
                }
                else if (prop.Value is ScalarValue { Value: string strVal })
                {
                    string masked = ConnectionPasswordRegex.Replace(strVal, "$1********");
                    masked = BearerTokenRegex.Replace(masked, "$1********");
                    if (!ReferenceEquals(masked, strVal) && masked != strVal)
                    {
                        logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty(prop.Key, masked));
                    }
                }
            }
        }
    }
}
