using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens; // 🟢 Add this for the high-performance handler
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var secretKey = configuration["JwtSettings:SecretKey"];
            var issuer = configuration["JwtSettings:Issuer"] ?? "OPAOWebService";
            var audience = configuration["JwtSettings:Audience"] ?? "OPAOApplication";

            if (string.IsNullOrEmpty(secretKey) || secretKey.Length < 32)
            {
                throw new InvalidOperationException("JWT Secret Key must be at least 32 characters long.");
            }

            // 🟢 FIX: Explicitly bind the default options so [Authorize] triggers JWT processing
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme; // Added for absolute coverage
            })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options => // 🟢 FIX: Ensure the scheme string name is passed here explicitly
            {
                options.TokenHandlers.Clear();
                options.TokenHandlers.Add(new JsonWebTokenHandler());

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = issuer,
                    ValidAudience = audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.FromMinutes(5)
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        string? authHeader = context.Request.Headers["Authorization"].FirstOrDefault();

                        if (!string.IsNullOrEmpty(authHeader))
                        {
                            string cleanHeader = authHeader.Trim();
                            if (cleanHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                            {
                                string tokenOnly = cleanHeader.Substring(7).Trim().Replace("\"", "").Replace("\\\"", "").Trim();

                                if (tokenOnly.Count(c => c == '.') == 2)
                                {
                                    context.Token = tokenOnly;
                                    return Task.CompletedTask;
                                }
                            }
                        }

                        if (context.Request.Cookies.TryGetValue("AuthToken", out string? cookieToken))
                        {
                            string cleanCookieToken = cookieToken.Trim().Replace("\"", "").Replace("\\\"", "").Trim();
                            if (cleanCookieToken.Count(c => c == '.') == 2)
                            {
                                context.Token = cleanCookieToken;
                            }
                        }

                        return Task.CompletedTask;
                    },
                    OnAuthenticationFailed = context =>
                    {
                        Debug.WriteLine($"[Auth Failure Logged]: {context.Exception.Message}");
                        return Task.CompletedTask;
                    }
                };
            });

            return services;
        }

    }
}
