using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.DTO.Responses
{
    public class GenericResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "Viewer";
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class RoleDto
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Permissions { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AuthResponse
    {
        public UserDto? User { get; set; }
        public string? Token { get; set; }
    }

    public class AuthenticateTokenResponse
    {
        public string Token { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Bearer";
        public int ExpiresIn { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class LogEntryDto
    {
        public string? Datetime { get; set; }
        public string? Level { get; set; }
        public string? Tier { get; set; }
        public string? ParcelId { get; set; }
        public string? Message { get; set; }
        public string? Exception { get; set; }
        public string? TraceId { get; set; }
    }

    public class SystemStatusDto
    {
        public string Service { get; set; } = "OPAOWebService";
        public string Version { get; set; } = "2.0.0";
        public string Environment { get; set; } = string.Empty;
        public DateTime UtcTime { get; set; } = DateTime.UtcNow;
        public string TraceId { get; set; } = string.Empty;
    }

    [DataContract(Namespace = "http://orleansassessors.com")]
    public class SoapAuthenticateResponse : BaseTransactionResponse
    {
        [DataMember(Order = 3)]
        public string? Token { get; set; }

        [DataMember(Order = 4)]
        public string TokenType { get; set; } = "Bearer";

        [DataMember(Order = 5)]
        public int ExpiresIn { get; set; }

        [DataMember(Order = 6)]
        public string? Role { get; set; }
    }
}
