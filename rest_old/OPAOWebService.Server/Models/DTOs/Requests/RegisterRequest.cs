namespace OPAOWebService.Server.Models.DTOs.Requests
{
    public class RegisterRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Password { get; set; } // Nullable matching 'password?' layout
        public string SecurityKey { get; set; } = string.Empty;
    }
}
