using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace OPAOWebService.Server.DTO.Requests
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class LoginRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class AuthenticateRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class ResetPasswordRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string OldSecurityKey { get; set; } = string.Empty;

        [Required, MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        [Required, MinLength(4)]
        public string NewSecurityKey { get; set; } = string.Empty;
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class ChangePasswordRequest
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        public string? NewSecurityKey { get; set; }
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class CreateUserRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        public string? Username { get; set; }

        [Required, MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required, MinLength(4)]
        public string SecurityKey { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Viewer";
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class UpdateUserStatusRequest
    {
        public bool IsActive { get; set; }
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class AdminResetPasswordRequest
    {
        [Required, MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        public string? NewSecurityKey { get; set; }

        public bool MustChangePassword { get; set; } = true;
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class AssignRoleRequest
    {
        [Required]
        public string Role { get; set; } = string.Empty;
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class CreateRoleRequest
    {
        [Required, MinLength(2), MaxLength(64)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(256)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(512)]
        public string Permissions { get; set; } = string.Empty;
    }

    [DataContract(Namespace = "http://orleansassessors.com")]
    public class SoapAuthenticateRequest
    {
        [DataMember(Order = 1, IsRequired = true)]
        public string Email { get; set; } = string.Empty;

        [DataMember(Order = 2, IsRequired = true)]
        public string Password { get; set; } = string.Empty;
    }
}
