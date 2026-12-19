using Dapper;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Data.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ISqliteDBFactory _dbFactory;

        public UserRepository(ISqliteDBFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            return await conn.QueryFirstOrDefaultAsync<User>(
                @"SELECT Id, Email, Username, PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt,
                         Role, IsActive, MustChangePassword, CreatedAt, UpdatedAt
                  FROM Users WHERE LOWER(Email) = LOWER(@Email) LIMIT 1;",
                new { Email = email.Trim() });
        }

        public async Task<User?> GetByIdAsync(long id)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            return await conn.QueryFirstOrDefaultAsync<User>(
                @"SELECT Id, Email, Username, PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt,
                         Role, IsActive, MustChangePassword, CreatedAt, UpdatedAt
                  FROM Users WHERE Id = @Id LIMIT 1;",
                new { Id = id });
        }

        public async Task<List<User>> GetAllAsync()
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            var rows = await conn.QueryAsync<User>(
                @"SELECT Id, Email, Username, Role, IsActive, MustChangePassword, CreatedAt, UpdatedAt
                  FROM Users ORDER BY CreatedAt DESC;");
            return rows.ToList();
        }

        public async Task<long> CreateAsync(User user)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            const string sql = @"
                INSERT INTO Users (Email, Username, PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt, Role, IsActive, MustChangePassword, CreatedAt, UpdatedAt)
                VALUES (@Email, @Username, @PasswordHash, @PasswordSalt, @SecurityKeyHash, @SecurityKeySalt, @Role, @IsActive, @MustChangePassword, @CreatedAt, @UpdatedAt);
                SELECT last_insert_rowid();";

            return await conn.ExecuteScalarAsync<long>(sql, new
            {
                Email = user.Email.Trim().ToLowerInvariant(),
                Username = string.IsNullOrWhiteSpace(user.Username) ? user.Email.Split('@')[0] : user.Username.Trim(),
                user.PasswordHash,
                user.PasswordSalt,
                user.SecurityKeyHash,
                user.SecurityKeySalt,
                user.Role,
                IsActive = user.IsActive ? 1 : 0,
                MustChangePassword = user.MustChangePassword ? 1 : 0,
                CreatedAt = DateTime.UtcNow.ToString("O"),
                UpdatedAt = DateTime.UtcNow.ToString("O")
            });
        }

        public async Task<bool> DeleteAsync(long id)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            int affected = await conn.ExecuteAsync("DELETE FROM Users WHERE Id = @Id;", new { Id = id });
            return affected > 0;
        }

        public async Task<bool> SetActiveStatusAsync(long id, bool isActive)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            int affected = await conn.ExecuteAsync(
                "UPDATE Users SET IsActive = @IsActive, UpdatedAt = @UpdatedAt WHERE Id = @Id;",
                new { Id = id, IsActive = isActive ? 1 : 0, UpdatedAt = DateTime.UtcNow.ToString("O") });
            return affected > 0;
        }

        public async Task<bool> UpdateRoleAsync(long id, string role)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            int affected = await conn.ExecuteAsync(
                "UPDATE Users SET Role = @Role, UpdatedAt = @UpdatedAt WHERE Id = @Id;",
                new { Id = id, Role = role, UpdatedAt = DateTime.UtcNow.ToString("O") });
            return affected > 0;
        }

        public async Task<bool> UpdatePasswordAndSecurityKeyAsync(
            string email,
            byte[] passwordHash,
            byte[] passwordSalt,
            byte[]? securityKeyHash,
            byte[]? securityKeySalt,
            bool mustChangePassword = false)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            const string sql = @"
                UPDATE Users
                SET PasswordHash = @PasswordHash,
                    PasswordSalt = @PasswordSalt,
                    SecurityKeyHash = COALESCE(@SecurityKeyHash, SecurityKeyHash),
                    SecurityKeySalt = COALESCE(@SecurityKeySalt, SecurityKeySalt),
                    MustChangePassword = @MustChangePassword,
                    UpdatedAt = @UpdatedAt
                WHERE LOWER(Email) = LOWER(@Email);";

            int affected = await conn.ExecuteAsync(sql, new
            {
                Email = email.Trim(),
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                SecurityKeyHash = securityKeyHash,
                SecurityKeySalt = securityKeySalt,
                MustChangePassword = mustChangePassword ? 1 : 0,
                UpdatedAt = DateTime.UtcNow.ToString("O")
            });
            return affected > 0;
        }

        public async Task<bool> UpdatePasswordByIdAsync(
            long id,
            byte[] passwordHash,
            byte[] passwordSalt,
            byte[]? securityKeyHash,
            byte[]? securityKeySalt,
            bool mustChangePassword)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            const string sql = @"
                UPDATE Users
                SET PasswordHash = @PasswordHash,
                    PasswordSalt = @PasswordSalt,
                    SecurityKeyHash = COALESCE(@SecurityKeyHash, SecurityKeyHash),
                    SecurityKeySalt = COALESCE(@SecurityKeySalt, SecurityKeySalt),
                    MustChangePassword = @MustChangePassword,
                    UpdatedAt = @UpdatedAt
                WHERE Id = @Id;";

            int affected = await conn.ExecuteAsync(sql, new
            {
                Id = id,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                SecurityKeyHash = securityKeyHash,
                SecurityKeySalt = securityKeySalt,
                MustChangePassword = mustChangePassword ? 1 : 0,
                UpdatedAt = DateTime.UtcNow.ToString("O")
            });
            return affected > 0;
        }

        public async Task<int> CountActiveRootUsersAsync()
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Users WHERE Role = @Role AND IsActive = 1;",
                new { Role = RolesAndPolicies.RootRole });
        }
    }

    public class RoleRepository : IRoleRepository
    {
        private readonly ISqliteDBFactory _dbFactory;

        public RoleRepository(ISqliteDBFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<List<RoleEntity>> GetAllAsync()
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            var roles = await conn.QueryAsync<RoleEntity>(
                "SELECT Id, Name, Description, Permissions, IsSystem, CreatedAt FROM Roles ORDER BY IsSystem DESC, Name ASC;");
            return roles.ToList();
        }

        public async Task<RoleEntity?> GetByNameAsync(string name)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            return await conn.QueryFirstOrDefaultAsync<RoleEntity>(
                "SELECT Id, Name, Description, Permissions, IsSystem, CreatedAt FROM Roles WHERE LOWER(Name) = LOWER(@Name) LIMIT 1;",
                new { Name = name.Trim() });
        }

        public async Task<RoleEntity?> GetByIdAsync(long id)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            return await conn.QueryFirstOrDefaultAsync<RoleEntity>(
                "SELECT Id, Name, Description, Permissions, IsSystem, CreatedAt FROM Roles WHERE Id = @Id LIMIT 1;",
                new { Id = id });
        }

        public async Task<long> CreateAsync(RoleEntity role)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            const string sql = @"
                INSERT INTO Roles (Name, Description, Permissions, IsSystem, CreatedAt)
                VALUES (@Name, @Description, @Permissions, @IsSystem, @CreatedAt);
                SELECT last_insert_rowid();";

            return await conn.ExecuteScalarAsync<long>(sql, new
            {
                Name = role.Name.Trim(),
                role.Description,
                role.Permissions,
                IsSystem = role.IsSystem ? 1 : 0,
                CreatedAt = DateTime.UtcNow.ToString("O")
            });
        }

        public async Task<bool> DeleteAsync(long id)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            int affected = await conn.ExecuteAsync(
                "DELETE FROM Roles WHERE Id = @Id AND IsSystem = 0;",
                new { Id = id });
            return affected > 0;
        }
    }

    public class AuditRepository : IAuditRepository
    {
        private readonly ISqliteDBFactory _dbFactory;

        public AuditRepository(ISqliteDBFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<long> InsertAsync(AuditLogEntry entry)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            const string sql = @"
                INSERT INTO AuditLogs (Actor, Timestamp, Action, ParcelId, TaxYear, RevisedLand, RevisedBldg, RevisedTot, TransactionId, Status, Message, TraceId)
                VALUES (@Actor, @Timestamp, @Action, @ParcelId, @TaxYear, @RevisedLand, @RevisedBldg, @RevisedTot, @TransactionId, @Status, @Message, @TraceId);
                SELECT last_insert_rowid();";

            return await conn.ExecuteScalarAsync<long>(sql, new
            {
                entry.Actor,
                Timestamp = entry.Timestamp.ToString("O"),
                entry.Action,
                entry.ParcelId,
                entry.TaxYear,
                entry.RevisedLand,
                entry.RevisedBldg,
                entry.RevisedTot,
                entry.TransactionId,
                entry.Status,
                entry.Message,
                entry.TraceId
            });
        }

        public async Task<List<AuditLogEntry>> GetRecentAsync(int limit = 200)
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            var rows = await conn.QueryAsync<AuditLogEntry>(
                @"SELECT Id, Actor, Timestamp, Action, ParcelId, TaxYear, RevisedLand, RevisedBldg, RevisedTot, TransactionId, Status, Message, TraceId
                  FROM AuditLogs ORDER BY Id DESC LIMIT @Limit;",
                new { Limit = limit });
            return rows.ToList();
        }
    }
}
