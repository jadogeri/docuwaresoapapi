using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace OPAOWebService.Server.Infrastructure.Security
{
    /// <summary>
    /// Generates and validates signed HMAC-SHA256 JWT tokens shared across REST controllers and CoreWCF SOAP endpoints.
    /// </summary>
    public class TokenService : ITokenService
    {
        private readonly IOptionsMonitor<JwtSettings> _jwtOptions;
        private readonly JwtSecurityTokenHandler _tokenHandler = new();

        public TokenService(IOptionsMonitor<JwtSettings> jwtOptions)
        {
            _jwtOptions = jwtOptions;
        }

        public string GenerateToken(string userId, string email, string role, int? expirySecondsOverride = null)
        {
            var settings = _jwtOptions.CurrentValue;
            if (string.IsNullOrWhiteSpace(settings.SecretKey) || settings.SecretKey.Length < 32)
            {
                throw new InvalidOperationException("JWT Secret Key must be at least 32 characters long.");
            }

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecretKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Name, email),
                new Claim(ClaimTypes.Role, role),
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var expires = expirySecondsOverride.HasValue
                ? DateTime.UtcNow.AddSeconds(expirySecondsOverride.Value)
                : DateTime.UtcNow.AddDays(settings.ExpiryDays);

            var token = new JwtSecurityToken(
                issuer: settings.Issuer,
                audience: settings.Audience,
                claims: claims,
                expires: expires,
                signingCredentials: credentials);

            return _tokenHandler.WriteToken(token);
        }

        public ClaimsPrincipal? ValidateToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            var settings = _jwtOptions.CurrentValue;
            if (string.IsNullOrWhiteSpace(settings.SecretKey) || settings.SecretKey.Length < 32)
                return null;

            var parameters = new TokenValidationParameters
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

            try
            {
                return _tokenHandler.ValidateToken(token, parameters, out _);
            }
            catch
            {
                return null;
            }
        }
    }
}
