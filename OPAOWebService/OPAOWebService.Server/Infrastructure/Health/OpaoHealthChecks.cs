using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Infrastructure.Health
{
    /// <summary>
    /// Typed HTTP client for checking iasWorld / GIS endpoint reachability with Standard Resilience Handler.
    /// </summary>
    public class IasWorldHttpClient
    {
        private readonly HttpClient _httpClient;

        public IasWorldHttpClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<bool> IsReachableAsync(string endpointUrl, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(endpointUrl) ||
                endpointUrl.Equals("placeholder", StringComparison.OrdinalIgnoreCase) ||
                !Uri.TryCreate(endpointUrl, UriKind.Absolute, out var uri))
            {
                return false;
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Head, uri);
                using var response = await _httpClient.SendAsync(request, cancellationToken);
                return (int)response.StatusCode < 500;
            }
            catch
            {
                return false;
            }
        }
    }

    public class SqliteHealthCheck : IHealthCheck
    {
        private readonly ISqliteDBFactory _dbFactory;

        public SqliteHealthCheck(ISqliteDBFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                using var conn = _dbFactory.CreateConnection();
                await conn.OpenAsync(cancellationToken);
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT 1;";
                await cmd.ExecuteScalarAsync(cancellationToken);
                return HealthCheckResult.Healthy("SQLite identity & audit database is reachable.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("SQLite database check failed.", ex);
            }
        }
    }

    public class OracleHealthCheck : IHealthCheck
    {
        private readonly IDatabaseConnection _dbConnection;

        public OracleHealthCheck(IDatabaseConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            string connStr = _dbConnection.GetConnectionString();
            if (string.IsNullOrWhiteSpace(connStr) || connStr.Contains("placeholder", StringComparison.OrdinalIgnoreCase))
            {
                return HealthCheckResult.Degraded("Oracle connection is configured with placeholder values.");
            }

            try
            {
                using var conn = _dbConnection.CreateConnection();
                await conn.OpenAsync(cancellationToken);
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT 1 FROM DUAL";
                await cmd.ExecuteScalarAsync(cancellationToken);
                return HealthCheckResult.Healthy("Oracle database is reachable.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Degraded($"Oracle connectivity check failed: {ex.Message}");
            }
        }
    }

    public class IasWorldHealthCheck : IHealthCheck
    {
        private readonly IOptionsMonitor<IasSettings> _iasOptions;
        private readonly IasWorldHttpClient _client;

        public IasWorldHealthCheck(IOptionsMonitor<IasSettings> iasOptions, IasWorldHttpClient client)
        {
            _iasOptions = iasOptions;
            _client = client;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var endpoint = _iasOptions.CurrentValue.EndpointAddress;
            if (string.IsNullOrWhiteSpace(endpoint) || endpoint.Equals("placeholder", StringComparison.OrdinalIgnoreCase))
            {
                return HealthCheckResult.Degraded("iasWorld endpoint is configured with placeholder values.");
            }

            bool reachable = await _client.IsReachableAsync(endpoint, cancellationToken);
            return reachable
                ? HealthCheckResult.Healthy($"iasWorld endpoint reachable: {endpoint}")
                : HealthCheckResult.Degraded($"iasWorld endpoint unreachable: {endpoint}");
        }
    }

    public class DiskSpaceHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var root = Path.GetPathRoot(AppContext.BaseDirectory) ?? "/";
                var drive = new DriveInfo(root);
                long freeMb = drive.AvailableFreeSpace / (1024 * 1024);
                return Task.FromResult(freeMb > 256
                    ? HealthCheckResult.Healthy($"Disk free space: {freeMb} MB")
                    : HealthCheckResult.Degraded($"Low disk space: {freeMb} MB remaining"));
            }
            catch (Exception ex)
            {
                return Task.FromResult(HealthCheckResult.Degraded($"Disk check unavailable: {ex.Message}"));
            }
        }
    }
}
