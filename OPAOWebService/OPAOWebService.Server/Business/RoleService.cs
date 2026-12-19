using Microsoft.Extensions.Caching.Hybrid;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Business
{
    public class RoleService : IRoleService
    {
        private const string RolesCacheKey = "opao:roles:all";
        private readonly IRoleRepository _roleRepository;
        private readonly IAuditService _auditService;
        private readonly HybridCache _cache;

        public RoleService(IRoleRepository roleRepository, IAuditService auditService, HybridCache cache)
        {
            _roleRepository = roleRepository;
            _auditService = auditService;
            _cache = cache;
        }

        public async Task<List<RoleDto>> GetAllRolesAsync()
        {
            return await _cache.GetOrCreateAsync(
                RolesCacheKey,
                async cancel =>
                {
                    var entities = await _roleRepository.GetAllAsync();
                    return entities.Select(MapToDto).ToList();
                },
                new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(5),
                    LocalCacheExpiration = TimeSpan.FromMinutes(2)
                });
        }

        public async Task<(RoleDto? Role, string? Error)> CreateRoleAsync(CreateRoleRequest request, string actor)
        {
            var normalizedName = request.Name.Trim();
            var existing = await _roleRepository.GetByNameAsync(normalizedName);
            if (existing != null)
                return (null, $"Role '{normalizedName}' already exists.");

            var entity = new RoleEntity
            {
                Name = normalizedName,
                Description = request.Description?.Trim() ?? string.Empty,
                Permissions = request.Permissions?.Trim() ?? string.Empty,
                IsSystem = false,
                CreatedAt = DateTime.UtcNow
            };

            entity.Id = await _roleRepository.CreateAsync(entity);
            await _cache.RemoveAsync(RolesCacheKey);

            await _auditService.EnqueueAuditAsync(new AuditLogEntry
            {
                Actor = actor,
                Action = "ROLE_CREATED",
                Status = "SUCCESS",
                Message = $"Created role '{entity.Name}'."
            });

            return (MapToDto(entity), null);
        }

        public async Task<GenericResponse> DeleteRoleAsync(long roleId, string actor)
        {
            var existing = await _roleRepository.GetByIdAsync(roleId);
            if (existing == null)
                return new GenericResponse { Success = false, Message = "Role not found." };

            if (existing.IsSystem)
                return new GenericResponse { Success = false, Message = $"Built-in system role '{existing.Name}' cannot be deleted." };

            bool deleted = await _roleRepository.DeleteAsync(roleId);
            if (deleted)
            {
                await _cache.RemoveAsync(RolesCacheKey);
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = "ROLE_DELETED",
                    Status = "SUCCESS",
                    Message = $"Deleted custom role '{existing.Name}'."
                });
            }

            return new GenericResponse
            {
                Success = deleted,
                Message = deleted ? $"Role '{existing.Name}' deleted." : "Failed to delete role."
            };
        }

        private static RoleDto MapToDto(RoleEntity r) => new()
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            Permissions = r.Permissions,
            IsSystem = r.IsSystem,
            CreatedAt = r.CreatedAt
        };
    }
}
