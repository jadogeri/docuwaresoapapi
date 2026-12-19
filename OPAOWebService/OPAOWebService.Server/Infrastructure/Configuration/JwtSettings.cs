using System.ComponentModel.DataAnnotations;

namespace OPAOWebService.Server.Infrastructure.Configuration
{
    /// <summary>
    /// Strongly typed JWT authentication configuration with startup DataAnnotations validation.
    /// </summary>
    public class JwtSettings
    {
        public const string SectionName = "JwtSettings";

        [Required(ErrorMessage = "JwtSettings:SecretKey is required.")]
        [MinLength(32, ErrorMessage = "JwtSettings:SecretKey must be at least 32 characters.")]
        public string SecretKey { get; set; } = string.Empty;

        [Required]
        public string Issuer { get; set; } = "OPAOWebService";

        [Required]
        public string Audience { get; set; } = "OPAOApplication";

        [Range(1, 90)]
        public int ExpiryDays { get; set; } = 7;

        [Range(300, 86400)]
        public int ApiTokenExpirySeconds { get; set; } = 7200;
    }
}
