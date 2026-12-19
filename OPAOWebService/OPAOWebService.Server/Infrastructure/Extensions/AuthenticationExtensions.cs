using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Infrastructure.Configuration;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    /// <summary>
    /// Configures JWT Bearer authentication (header, HttpOnly cookie, and SignalR query string)
    /// and Policy-Based Authorization. Note: Windows Authentication (Negotiate/Kerberos/NTLM)
    /// is intentionally excluded per v2.0.0 security specification.
    /// </summary>
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtAndPolicyAuthorization(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddOptions<JwtSettings>()
                .Bind(configuration.GetSection(JwtSettings.SectionName))
                .ValidateDataAnnotations()
                .Validate(s => !string.Equals(s.SecretKey, "placeholder", StringComparison.OrdinalIgnoreCase),
                    "JwtSettings:SecretKey cannot remain 'placeholder'. Configure via .NET User Secrets or IIS App Pool environment variables (JwtSettings__SecretKey).")
                .ValidateOnStart();

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtSettings>>((options, jwtOptions) =>
                {
                    var settings = jwtOptions.Value;
                    options.TokenHandlers.Clear();
                    options.TokenHandlers.Add(new JsonWebTokenHandler());

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = settings.Issuer,
                        ValidAudience = settings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecretKey)),
                        ClockSkew = TimeSpan.FromMinutes(2)
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            // 1. Authorization: Bearer <token>
                            string? authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
                            if (!string.IsNullOrEmpty(authHeader) &&
                                authHeader.Trim().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                            {
                                string tokenOnly = authHeader.Trim().Substring(7).Trim().Trim('"');
                                if (tokenOnly.Count(c => c == '.') == 2)
                                {
                                    context.Token = tokenOnly;
                                    return Task.CompletedTask;
                                }
                            }

                            // 2. SignalR WebSocket access_token query string
                            var accessToken = context.Request.Query["access_token"];
                            var path = context.HttpContext.Request.Path;
                            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                            {
                                context.Token = accessToken;
                                return Task.CompletedTask;
                            }

                            // 3. HttpOnly AuthToken cookie for React SPA
                            if (context.Request.Cookies.TryGetValue("AuthToken", out string? cookieToken) &&
                                !string.IsNullOrWhiteSpace(cookieToken))
                            {
                                string cleanCookie = cookieToken.Trim().Trim('"');
                                if (cleanCookie.Count(c => c == '.') == 2)
                                {
                                    context.Token = cleanCookie;
                                }
                            }

                            return Task.CompletedTask;
                        }
                    };
                });

            services.AddAuthorizationBuilder()
                .AddPolicy(RolesAndPolicies.RootOnlyPolicy, policy =>
                    policy.RequireRole(RolesAndPolicies.RootRole))
                .AddPolicy(RolesAndPolicies.AssessorAdminPolicy, policy =>
                    policy.RequireRole(RolesAndPolicies.RootRole, RolesAndPolicies.AssessorAdminRole))
                .AddPolicy(RolesAndPolicies.AssessorOrAbovePolicy, policy =>
                    policy.RequireRole(RolesAndPolicies.RootRole, RolesAndPolicies.AssessorAdminRole, RolesAndPolicies.AssessorRole))
                .AddPolicy(RolesAndPolicies.AuthenticatedUserPolicy, policy =>
                    policy.RequireAuthenticatedUser());

            return services;
        }
    }
}
