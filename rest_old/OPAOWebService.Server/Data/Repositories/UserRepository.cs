using Microsoft.Data.Sqlite;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Data.Repositories
{
    // ✅ Inherits from BaseRepository and your domain Interface contract
    public class UserRepository : BaseRepository<User>, IUserRepository
    {
        // ✅ Pass factory instance to base constructor class using : base syntax
        public UserRepository(ISqliteDBFactory dbFactory) : base(dbFactory)
        {
        }

        // ✅ Cleanly returns the safe, portable security key tuple matching your interface
        public async Task<(byte[]? SecurityKeyHash, byte[]? SecurityKeySalt)> GetSecurityKeyCredentialsByEmailAsync(string email)
        {
            using (var connection = _dbFactory.CreateConnection())
            {
                await connection.OpenAsync();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT SecurityKeyHash, SecurityKeySalt FROM Users WHERE Email = @Email LIMIT 1;";
                    command.Parameters.AddWithValue("@Email", email);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (!await reader.ReadAsync()) return (null, null);

                        var hash = reader["SecurityKeyHash"] as byte[];
                        var salt = reader["SecurityKeySalt"] as byte[];
                        return (hash, salt);
                    }
                }
            }
        }

        // ✅ Extracts Password hash details for user authentication
        public async Task<(long userId, byte[] hash, byte[] salt)> GetUserSecurityDataByEmailAsync(string email)
        {
            using (var connection = _dbFactory.CreateConnection())
            {
                await connection.OpenAsync();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT Id, PasswordHash, PasswordSalt FROM Users WHERE Email = @Email LIMIT 1;";
                    command.Parameters.AddWithValue("@Email", email);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (!await reader.ReadAsync()) return (0, Array.Empty<byte>(), Array.Empty<byte>());

                        long id = Convert.ToInt64(reader["Id"]);
                        byte[] hash = reader["PasswordHash"] as byte[] ?? Array.Empty<byte>();
                        byte[] salt = reader["PasswordSalt"] as byte[] ?? Array.Empty<byte>();

                        return (id, hash, salt);
                    }
                }
            }
        }

        // ✅ Updates user credentials securely into your SQLCipher database
        public async Task<bool> UpdateUserCredentialsAsync(string email, byte[] passwordHash, byte[] passwordSalt, byte[] securityKeyHash, byte[] securityKeySalt)
        {
            using (var connection = _dbFactory.CreateConnection())
            {
                await connection.OpenAsync();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        UPDATE Users 
                        SET PasswordHash = @PassHash, 
                            PasswordSalt = @PassSalt, 
                            SecurityKeyHash = @KeyHash, 
                            SecurityKeySalt = @KeySalt 
                        WHERE Email = @Email;";

                    command.Parameters.AddWithValue("@Email", email);
                    command.Parameters.AddWithValue("@PassHash", passwordHash);
                    command.Parameters.AddWithValue("@PassSalt", passwordSalt);
                    command.Parameters.AddWithValue("@KeyHash", securityKeyHash);
                    command.Parameters.AddWithValue("@KeySalt", securityKeySalt);

                    int affectedRows = await command.ExecuteNonQueryAsync();
                    return affectedRows > 0;
                }
            }
        }
    }
}
