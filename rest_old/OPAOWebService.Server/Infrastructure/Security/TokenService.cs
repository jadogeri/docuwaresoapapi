using Microsoft.IdentityModel.Tokens;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


namespace OPAOWebService.Server.Infrastructure.Security
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _configuration;

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(string userId, string email)
        {
            var secretKey = _configuration["JwtSettings:SecretKey"] ?? "fallback-long-secret-key-32-chars-min-for-opao-web-service-docuware-api"; var issuer = _configuration["JwtSettings:Issuer"] ?? "OPAOWebService";
            var audience = _configuration["JwtSettings:Audience"] ?? "OPAOApplication";
            var expiryDays = double.Parse(_configuration["JwtSettings:ExpiryDays"] ?? "7");

            if (string.IsNullOrEmpty(secretKey) || secretKey.Length < 32)
            {
                throw new InvalidOperationException("JWT Secret Key must be at least 32 characters long.");
            }

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {

                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Email, email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };
            // Establish claims inside the modern mapping dictionary
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(expiryDays),
                signingCredentials: credentials);


            // 3. Serialize the token down to its standard base64 string shape
            return new JwtSecurityTokenHandler().WriteToken(token);

        }
    }
}
