using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Infrastructure.Filters
{
    /// <summary>
    /// Reusable IEndpointFilter for Minimal API route groups providing structured timing and trace logging.
    /// </summary>
    public class AuditEndpointFilter : IEndpointFilter
    {
        private readonly ILogger<AuditEndpointFilter> _logger;

        public AuditEndpointFilter(ILogger<AuditEndpointFilter> logger)
        {
            _logger = logger;
        }

        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var sw = Stopwatch.StartNew();
            var path = context.HttpContext.Request.Path.Value;
            var user = context.HttpContext.User?.Identity?.Name ?? "anonymous";

            var result = await next(context);

            sw.Stop();
            _logger.LogInformation("Minimal API {Path} invoked by {User} in {ElapsedMs}ms", path, user, sw.ElapsedMilliseconds);
            return result;
        }
    }
}
