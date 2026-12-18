using System.Text.Json.Serialization;

namespace OPAOWebService.Server.Models.DTOs.Requests
{
    public class AuthenticateRequest
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        public string? Password { get; set; }

    }
}
