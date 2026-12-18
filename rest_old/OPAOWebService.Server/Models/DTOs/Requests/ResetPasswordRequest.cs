using System.Text.Json.Serialization;

namespace OPAOWebService.Server.Models.DTOs.Requests
{
    public class ResetPasswordRequest
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("newPassword")]
        public string? NewPassword { get; set; }

        // 🟢 FIXED: Perfectly maps your frontend's 'oldSecurityKey' property
        [JsonPropertyName("oldSecurityKey")]
        public string OldSecurityKey { get; set; } = string.Empty;

        [JsonPropertyName("newSecurityKey")]
        public string? NewSecurityKey { get; set; }
    }
}
