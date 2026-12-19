using System.Collections.Generic;
using System.Threading.Tasks;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Server.Business.Interfaces
{
    public interface IAuthService
    {
        Task<(UserDto? User, string? Token, string? Error)> LoginAsync(LoginRequest request);
        Task<(AuthenticateTokenResponse? Response, string? Error)> AuthenticateAsync(AuthenticateRequest request);
        Task<GenericResponse> ResetPasswordAsync(ResetPasswordRequest request);
        Task<GenericResponse> ChangePasswordAsync(long userId, ChangePasswordRequest request);
    }

    public interface IUserService
    {
        Task<(UserDto? User, string? Error)> VerifyCredentialsAsync(string email, string password);
        Task<UserDto?> GetByIdAsync(long id);
        Task<List<UserDto>> GetAllUsersAsync();
        Task<(UserDto? User, string? Error)> CreateUserAsync(CreateUserRequest request, string actor);
        Task<GenericResponse> DeleteUserAsync(long targetUserId, long actorUserId, string actor);
        Task<GenericResponse> SetUserActiveStatusAsync(long targetUserId, bool isActive, long actorUserId, string actor);
        Task<GenericResponse> AdminResetPasswordAsync(long targetUserId, AdminResetPasswordRequest request, string actor);
        Task<GenericResponse> AssignRoleAsync(long targetUserId, string roleName, long actorUserId, string actor);
        Task<bool> ResetPasswordWithSecurityKeyAsync(ResetPasswordRequest request);
        Task<GenericResponse> ChangePasswordAsync(long userId, ChangePasswordRequest request);
    }

    public interface IRoleService
    {
        Task<List<RoleDto>> GetAllRolesAsync();
        Task<(RoleDto? Role, string? Error)> CreateRoleAsync(CreateRoleRequest request, string actor);
        Task<GenericResponse> DeleteRoleAsync(long roleId, string actor);
    }

    public interface ILogService
    {
        Task<List<LogEntryDto>> GetApiLogsAsync();
    }

    public interface IAuditService
    {
        Task EnqueueAuditAsync(AuditLogEntry entry);
        Task<List<AuditLogEntry>> GetRecentAuditLogsAsync(int limit = 200);
    }

    public interface IIdempotencyService
    {
        bool TryAcquire(string key, out string? existingMessage);
        void Complete(string key, string message);
        void Release(string key);
    }
}
