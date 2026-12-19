using System.Collections.Generic;
using System.Threading.Tasks;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Server.Data.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByIdAsync(long id);
        Task<List<User>> GetAllAsync();
        Task<long> CreateAsync(User user);
        Task<bool> DeleteAsync(long id);
        Task<bool> SetActiveStatusAsync(long id, bool isActive);
        Task<bool> UpdateRoleAsync(long id, string role);
        Task<bool> UpdatePasswordAndSecurityKeyAsync(string email, byte[] passwordHash, byte[] passwordSalt, byte[]? securityKeyHash, byte[]? securityKeySalt, bool mustChangePassword = false);
        Task<bool> UpdatePasswordByIdAsync(long id, byte[] passwordHash, byte[] passwordSalt, byte[]? securityKeyHash, byte[]? securityKeySalt, bool mustChangePassword);
        Task<int> CountActiveRootUsersAsync();
    }

    public interface IRoleRepository
    {
        Task<List<RoleEntity>> GetAllAsync();
        Task<RoleEntity?> GetByNameAsync(string name);
        Task<RoleEntity?> GetByIdAsync(long id);
        Task<long> CreateAsync(RoleEntity role);
        Task<bool> DeleteAsync(long id);
    }

    public interface IAuditRepository
    {
        Task<long> InsertAsync(AuditLogEntry entry);
        Task<List<AuditLogEntry>> GetRecentAsync(int limit = 200);
    }
}
