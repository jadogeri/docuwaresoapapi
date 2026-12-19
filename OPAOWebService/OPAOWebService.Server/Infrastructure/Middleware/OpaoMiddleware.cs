using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Infrastructure.Middleware
{
    /// <summary>
    /// Pre-CoreWCF token guard middleware.
    /// Intercepts POST requests to /OPAOService.svc BEFORE CoreWCF runs.
    /// Allows WSDL GET requests and the SOAP Authenticate operation without a token;
    /// requires a valid JWT Bearer token for all other SOAP operations and short-circuits
    /// with a structured SOAP Fault if missing or invalid.
    /// </summary>
    public class CoreWcfTokenGuardMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ITokenService _tokenService;
        private readonly ILogger<CoreWcfTokenGuardMiddleware> _logger;

        public CoreWcfTokenGuardMiddleware(
            RequestDelegate next,
            ITokenService tokenService,
            ILogger<CoreWcfTokenGuardMiddleware> logger)
        {
            _next = next;
            _tokenService = tokenService;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Path.Value?.EndsWith(".svc", StringComparison.OrdinalIgnoreCase) == true)
            {
                await _next(context);
                return;
            }

            // Allow WSDL/metadata GET requests
            if (HttpMethods.IsGet(context.Request.Method))
            {
                await _next(context);
                return;
            }

            // Check if this is the SOAP Authenticate operation
            string soapAction = context.Request.Headers["SOAPAction"].FirstOrDefault() ?? string.Empty;
            bool isAuthenticateAction = soapAction.Contains("Authenticate", StringComparison.OrdinalIgnoreCase);

            string? bodySnippet = null;
            if (!isAuthenticateAction)
            {
                context.Request.EnableBuffering();
                using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                bodySnippet = await reader.ReadToEndAsync();
                context.Request.Body.Position = 0;

                if (bodySnippet.Contains(":Authenticate", StringComparison.OrdinalIgnoreCase) ||
                    bodySnippet.Contains("<Authenticate", StringComparison.OrdinalIgnoreCase))
                {
                    isAuthenticateAction = true;
                }
            }

            if (isAuthenticateAction)
            {
                await _next(context);
                return;
            }

            // Extract JWT from Authorization: Bearer header, AuthToken cookie, or SOAP <AuthToken> header
            string? token = ExtractToken(context, bodySnippet);
            if (string.IsNullOrWhiteSpace(token))
            {
                _logger.LogWarning("CoreWCF request blocked: missing Bearer token for {Path} (SOAPAction: {Action})",
                    context.Request.Path, soapAction);
                await WriteSoapAuthFailureAsync(context, "Unauthorized: Missing Bearer token. Call Authenticate first to obtain a valid JWT token.");
                return;
            }

            var principal = _tokenService.ValidateToken(token);
            if (principal == null)
            {
                _logger.LogWarning("CoreWCF request blocked: invalid or expired Bearer token for {Path}", context.Request.Path);
                await WriteSoapAuthFailureAsync(context, "Unauthorized: Invalid or expired Bearer token. Re-authenticate via Authenticate.");
                return;
            }

            context.User = principal;
            await _next(context);
        }

        private static string? ExtractToken(HttpContext context, string? soapBody)
        {
            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(authHeader) &&
                authHeader.Trim().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return authHeader.Trim().Substring(7).Trim().Trim('"');
            }

            if (context.Request.Cookies.TryGetValue("AuthToken", out var cookieToken) &&
                !string.IsNullOrWhiteSpace(cookieToken))
            {
                return cookieToken.Trim().Trim('"');
            }

            if (!string.IsNullOrWhiteSpace(soapBody))
            {
                const string openTag = "<AuthToken>";
                const string closeTag = "</AuthToken>";
                int start = soapBody.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
                if (start >= 0)
                {
                    int end = soapBody.IndexOf(closeTag, start, StringComparison.OrdinalIgnoreCase);
                    if (end > start)
                    {
                        return soapBody.Substring(start + openTag.Length, end - (start + openTag.Length)).Trim();
                    }
                }
            }

            return null;
        }

        private static async Task WriteSoapAuthFailureAsync(HttpContext context, string message)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "text/xml; charset=utf-8";
            string safeMessage = SecurityElement.Escape(message) ?? "Unauthorized";
            string traceId = Activity.Current?.Id ?? context.TraceIdentifier;

            string faultXml = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/"">
  <s:Body>
    <s:Fault>
      <faultcode>s:Client.Unauthorized</faultcode>
      <faultstring>{safeMessage}</faultstring>
      <detail>
        <OpaoAuthError xmlns=""http://opao.org/services/cama-res"">
          <StatusCode>0</StatusCode>
          <Message>{safeMessage}</Message>
          <TraceId>{SecurityElement.Escape(traceId)}</TraceId>
        </OpaoAuthError>
      </detail>
    </s:Fault>
  </s:Body>
</s:Envelope>";

            await context.Response.WriteAsync(faultXml, Encoding.UTF8);
        }
    }

    /// <summary>
    /// Custom IMiddleware injecting W3C TraceId, Jurisdiction context, and response timing headers.
    /// </summary>
    public class AuditContextMiddleware : IMiddleware
    {
        private readonly Microsoft.Extensions.Options.IOptionsMonitor<IasSettings> _iasOptions;

        public AuditContextMiddleware(Microsoft.Extensions.Options.IOptionsMonitor<IasSettings> iasOptions)
        {
            _iasOptions = iasOptions;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            var sw = Stopwatch.StartNew();
            string traceId = Activity.Current?.Id ?? context.TraceIdentifier;

            context.Response.OnStarting(() =>
            {
                sw.Stop();
                context.Response.Headers["X-Trace-Id"] = traceId;
                context.Response.Headers["X-Jurisdiction"] = _iasOptions.CurrentValue.Jur ?? "OPAO";
                context.Response.Headers["X-Response-Time-Ms"] = sw.ElapsedMilliseconds.ToString();
                return Task.CompletedTask;
            });

            await next(context);
        }
    }

    /// <summary>
    /// Adds hardened security response headers on REST and SPA responses.
    /// </summary>
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["X-Permitted-Cross-Domain-Policies"] = "none";

                // Apply CSP to non-Scalar/non-WSDL routes so Scalar UI continues to work in Dev
                var path = context.Request.Path.Value ?? string.Empty;
                if (!path.StartsWith("/scalar", StringComparison.OrdinalIgnoreCase) &&
                    !path.EndsWith(".svc", StringComparison.OrdinalIgnoreCase))
                {
                    headers["Content-Security-Policy"] =
                        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; connect-src 'self' ws: wss: https:; frame-ancestors 'none';";
                }
                return Task.CompletedTask;
            });

            await _next(context);
        }
    }

    /// <summary>
    /// Global IExceptionHandler returning RFC 9457 ProblemDetails with W3C TraceId.
    /// </summary>
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IHostEnvironment _env;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            string traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
            _logger.LogError(exception, "Unhandled exception captured by GlobalExceptionHandler. TraceId={TraceId}", traceId);

            var problem = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9457",
                Title = "An unexpected error occurred while processing the request.",
                Status = StatusCodes.Status500InternalServerError,
                Detail = _env.IsDevelopment() ? exception.Message : "Please contact OPAO IT support with your traceId.",
                Instance = httpContext.Request.Path
            };
            problem.Extensions["traceId"] = traceId;

            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }
    }
}
