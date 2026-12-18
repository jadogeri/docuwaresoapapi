using System.Text.Json.Serialization;

namespace OPAOWebService.Server.Models.DTOs.Responses
{
    public class AuthResponse
    {
        [JsonPropertyName("user")]
        public UserDto User { get; set; } = new();
        public string? Token { get; set; }

    }
}
