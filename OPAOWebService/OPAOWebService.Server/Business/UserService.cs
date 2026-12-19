using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Business
{
    public class UserService : IUserService
    {
        private readonly IArgon2Service _argon2Service;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IAuditService _auditService;

        public UserService(
            IArgon2Service argon2Service,
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            IAuditService auditService)
        {
            _argon2Service = argon2Service;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _auditService = auditService;
        }

        public async Task<(UserDto? User, string? Error)> VerifyCredentialsAsync(string email, string password)
        {
            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null || user.PasswordHash.Length == 0 || user.PasswordSalt.Length == 0)
                return (null, "Invalid email or password.");

            if (!user.IsActive)
                return (null, "This user account has been disabled. Contact a Root administrator.");

            if (!_argon2Service.VerifyHash(password, user.PasswordSalt, user.PasswordHash))
                return (null, "Invalid email or password.");

            return (MapToDto(user), null);
        }

        public async Task<UserDto?> GetByIdAsync(long id)
        {
            var user = await _userRepository.GetByIdAsync(id);
            return user == null ? null : MapToDto(user);
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllAsync();
            return users.Select(MapToDto).ToList();
        }

        public async Task<(UserDto? User, string? Error)> CreateUserAsync(CreateUserRequest request, string actor)
        {
            var existing = await _userRepository.GetByEmailAsync(request.Email);
            if (existing != null)
                return (null, $"A user with email '{request.Email}' already exists.");

            var role = await _roleRepository.GetByNameAsync(request.Role);
            if (role == null)
                return (null, $"Role '{request.Role}' does not exist. Create the role first or choose an existing role.");

            byte[] passSalt = _argon2Service.GenerateSalt();
            byte[] passHash = _argon2Service.CreateHash(request.Password, passSalt);

            byte[] keySalt = _argon2Service.GenerateSalt();
            byte[] keyHash = _argon2Service.CreateHash(request.SecurityKey, keySalt);

            var entity = new User
            {
                Email = request.Email.Trim().ToLowerInvariant(),
                Username = string.IsNullOrWhiteSpace(request.Username)
                    ? request.Email.Split('@')[0]
                    : request.Username.Trim(),
                PasswordHash = passHash,
                PasswordSalt = passSalt,
                SecurityKeyHash = keyHash,
                SecurityKeySalt = keySalt,
                Role = role.Name,
                IsActive = true,
                MustChangePassword = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            long id = await _userRepository.CreateAsync(entity);
            entity.Id = id;

            await _auditService.EnqueueAuditAsync(new AuditLogEntry
            {
                Actor = actor,
                Action = "USER_CREATED",
                Status = "SUCCESS",
                Message = $"Created user '{entity.Email}' with role '{entity.Role}'."
            });

            return (MapToDto(entity), null);
        }

        public async Task<GenericResponse> DeleteUserAsync(long targetUserId, long actorUserId, string actor)
        {
            if (targetUserId == actorUserId)
                return new GenericResponse { Success = false, Message = "You cannot delete your own account." };

            var target = await _userRepository.GetByIdAsync(targetUserId);
            if (target == null)
                return new GenericResponse { Success = false, Message = "User not found." };

            if (string.Equals(target.Role, RolesAndPolicies.RootRole, StringComparison.OrdinalIgnoreCase))
            {
                int rootCount = await _userRepository.CountActiveRootUsersAsync();
                if (rootCount <= 1)
                    return new GenericResponse { Success = false, Message = "Cannot delete the last active Root user." };
            }

            bool deleted = await _userRepository.DeleteAsync(targetUserId);
            if (deleted)
            {
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = "USER_DELETED",
                    Status = "SUCCESS",
                    Message = $"Deleted user '{target.Email}' (ID: {targetUserId})."
                });
            }

            return new GenericResponse
            {
                Success = deleted,
                Message = deleted ? $"User '{target.Email}' deleted." : "Failed to delete user."
            };
        }

        public async Task<GenericResponse> SetUserActiveStatusAsync(long targetUserId, bool isActive, long actorUserId, string actor)
        {
            if (targetUserId == actorUserId && !isActive)
                return new GenericResponse { Success = false, Message = "You cannot disable your own account." };

            var target = await _userRepository.GetByIdAsync(targetUserId);
            if (target == null)
                return new GenericResponse { Success = false, Message = "User not found." };

            if (!isActive && string.Equals(target.Role, RolesAndPolicies.RootRole, StringComparison.OrdinalIgnoreCase))
            {
                int rootCount = await _userRepository.CountActiveRootUsersAsync();
                if (rootCount <= 1)
                    return new GenericResponse { Success = false, Message = "Cannot disable the last active Root user." };
            }

            bool updated = await _userRepository.SetActiveStatusAsync(targetUserId, isActive);
            if (updated)
            {
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = isActive ? "USER_ENABLED" : "USER_DISABLED",
                    Status = "SUCCESS",
                    Message = $"{(isActive ? "Enabled" : "Disabled")} user '{target.Email}'."
                });
            }

            return new GenericResponse
            {
                Success = updated,
                Message = updated
                    ? $"User '{target.Email}' has been {(isActive ? "enabled" : "disabled")}."
                    : "Failed to update user status."
            };
        }

        public async Task<GenericResponse> AdminResetPasswordAsync(long targetUserId, AdminResetPasswordRequest request, string actor)
        {
            var target = await _userRepository.GetByIdAsync(targetUserId);
            if (target == null)
                return new GenericResponse { Success = false, Message = "User not found." };

            byte[] passSalt = _argon2Service.GenerateSalt();
            byte[] passHash = _argon2Service.CreateHash(request.NewPassword, passSalt);

            byte[]? keySalt = null;
            byte[]? keyHash = null;
            if (!string.IsNullOrWhiteSpace(request.NewSecurityKey))
            {
                keySalt = _argon2Service.GenerateSalt();
                keyHash = _argon2Service.CreateHash(request.NewSecurityKey, keySalt);
            }

            bool updated = await _userRepository.UpdatePasswordByIdAsync(
                targetUserId, passHash, passSalt, keyHash, keySalt, request.MustChangePassword);

            if (updated)
            {
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = "ADMIN_PASSWORD_RESET",
                    Status = "SUCCESS",
                    Message = $"Root reset password for user '{target.Email}'."
                });
            }

            return new GenericResponse
            {
                Success = updated,
                Message = updated ? $"Password reset for '{target.Email}'." : "Failed to reset user password."
            };
        }

        public async Task<GenericResponse> AssignRoleAsync(long targetUserId, string roleName, long actorUserId, string actor)
        {
            var target = await _userRepository.GetByIdAsync(targetUserId);
            if (target == null)
                return new GenericResponse { Success = false, Message = "User not found." };

            var role = await _roleRepository.GetByNameAsync(roleName);
            if (role == null)
                return new GenericResponse { Success = false, Message = $"Role '{roleName}' does not exist." };

            if (string.Equals(target.Role, RolesAndPolicies.RootRole, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(role.Name, RolesAndPolicies.RootRole, StringComparison.OrdinalIgnoreCase))
            {
                int rootCount = await _userRepository.CountActiveRootUsersAsync();
                if (rootCount <= 1)
                    return new GenericResponse { Success = false, Message = "Cannot demote the last active Root user." };
            }

            string previousRole = target.Role;
            bool updated = await _userRepository.UpdateRoleAsync(targetUserId, role.Name);
            if (updated)
            {
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = "ROLE_ASSIGNED",
                    Status = "SUCCESS",
                    Message = $"Changed role for '{target.Email}' from '{previousRole}' to '{role.Name}'."
                });
            }

            return new GenericResponse
            {
                Success = updated,
                Message = updated
                    ? $"Role for '{target.Email}' updated to '{role.Name}'."
                    : "Failed to assign role."
            };
        }

        public async Task<bool> ResetPasswordWithSecurityKeyAsync(ResetPasswordRequest request)
        {
            var user = await _userRepository.GetByEmailAsync(request.Email);
            if (user == null || !user.IsActive || user.SecurityKeyHash == null || user.SecurityKeySalt == null)
                return false;

            if (!_argon2Service.VerifyHash(request.OldSecurityKey, user.SecurityKeySalt, user.SecurityKeyHash))
                return false;

            byte[] newPassSalt = _argon2Service.GenerateSalt();
            byte[] newPassHash = _argon2Service.CreateHash(request.NewPassword, newPassSalt);

            byte[] newKeySalt = _argon2Service.GenerateSalt();
            byte[] newKeyHash = _argon2Service.CreateHash(request.NewSecurityKey, newKeySalt);

            bool updated = await _userRepository.UpdatePasswordAndSecurityKeyAsync(
                request.Email, newPassHash, newPassSalt, newKeyHash, newKeySalt, mustChangePassword: false);

            if (updated)
            {
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = user.Email,
                    Action = "SELF_PASSWORD_RESET",
                    Status = "SUCCESS",
                    Message = $"User '{user.Email}' reset their password using security key."
                });
            }

            return updated;
        }

        public async Task<GenericResponse> ChangePasswordAsync(long userId, ChangePasswordRequest request)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || !user.IsActive)
                return new GenericResponse { Success = false, Message = "Account not found or disabled." };

            if (!_argon2Service.VerifyHash(request.CurrentPassword, user.PasswordSalt, user.PasswordHash))
                return new GenericResponse { Success = false, Message = "Current password is incorrect." };

            byte[] newPassSalt = _argon2Service.GenerateSalt();
            byte[] newPassHash = _argon2Service.CreateHash(request.NewPassword, newPassSalt);

            byte[]? newKeySalt = null;
            byte[]? newKeyHash = null;
            if (!string.IsNullOrWhiteSpace(request.NewSecurityKey))
            {
                newKeySalt = _argon2Service.GenerateSalt();
                newKeyHash = _argon2Service.CreateHash(request.NewSecurityKey, newKeySalt);
            }

            bool updated = await _userRepository.UpdatePasswordByIdAsync(
                userId, newPassHash, newPassSalt, newKeyHash, newKeySalt, mustChangePassword: false);

            if (updated)
            {
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = user.Email,
                    Action = "SELF_PASSWORD_CHANGE",
                    Status = "SUCCESS",
                    Message = $"User '{user.Email}' changed their password."
                });
            }

            return new GenericResponse
            {
                Success = updated,
                Message = updated ? "Password changed successfully." : "Failed to update password."
            };
        }

        private static UserDto MapToDto(User user) => new()
        {
            Id = user.Id.ToString(),
            Username = string.IsNullOrWhiteSpace(user.Username) ? user.Email.Split('@')[0] : user.Username,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
