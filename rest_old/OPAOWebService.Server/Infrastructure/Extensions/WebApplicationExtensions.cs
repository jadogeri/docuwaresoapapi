using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.IO;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    public static class WebApplicationExtensions
    {
        public static WebApplication InitializeDatabase(this WebApplication app)
        {
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var dbFactory = services.GetRequiredService<ISqliteDBFactory>();
                    var argon2 = services.GetRequiredService<IArgon2Service>();
                    var configuration = services.GetRequiredService<IConfiguration>();
                    var configProtector = services.GetRequiredService<IConfigProtector>();

                    using (var connection = dbFactory.CreateConnection())
                    {
                        connection.Open();

                        // 1. Create schemas
                        CreateTables(connection);

                        // 2. Provision initial account using configuration entries
                        SeedAdminUser(connection, argon2, configuration, configProtector);

                        Console.WriteLine("Database initialized and seeded successfully.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Critical: Database initialization failed: {ex.Message}");
                    throw;
                }
            }

            return app;
        }

        private static void CreateTables(SqliteConnection connection)
        {
            using (var command = connection.CreateCommand())
            {
                // Updated schema: SecurityKey is now represented as an unlinked portable Argon2 Hash and Salt pair
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Email TEXT NOT NULL UNIQUE,
                        PasswordHash BLOB NOT NULL,
                        PasswordSalt BLOB NOT NULL,
                        SecurityKeyHash BLOB NULL, 
                        SecurityKeySalt BLOB NULL,
                        CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                    );";
                command.ExecuteNonQuery();
            }
        }

        private static void SeedAdminUser(SqliteConnection connection, IArgon2Service argon2, IConfiguration configuration, IConfigProtector configProtector)
        {
            // Fetch DPAPI encrypted configurations out of web.config safely
            string? adminEmail = configuration["SEED_ADMIN_EMAIL"];
            string? encryptedPassword = configuration["SEED_ADMIN_PASSWORD"];
            string? encryptedSecurityKey = configuration["SECURITY_KEY"];

            // Fallback safety checkpoint to prevent empty account initialization
            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(encryptedPassword) || string.IsNullOrWhiteSpace(encryptedSecurityKey))
            {
                Console.WriteLine("Warning: Seeding skipped. SECURITY_KEY, SEED_ADMIN_EMAIL, or SEED_ADMIN_PASSWORD entries are missing.");
                return;
            }

            // 1. Check if the admin user already exists before executing heavy cryptographic transformations
            using (var checkCmd = connection.CreateCommand())
            {
                checkCmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Email = @Email;";
                checkCmd.Parameters.AddWithValue("@Email", adminEmail);

                long count = (long)(checkCmd.ExecuteScalar() ?? 0);
                if (count > 0) return;
            }

            // 2. Decrypt the password string to obtain the true raw plain text password
            string? rawPassword = configProtector.Decrypt(encryptedPassword, "SEED_ADMIN_PASSWORD");
            if (string.IsNullOrWhiteSpace(rawPassword))
            {
                Console.WriteLine("Critical Error: Failed to decrypt the SEED_ADMIN_PASSWORD.");
                return;
            }

            // 3. Decrypt the security key from web.config to process into a one-way database-safe hash
            string? rawSecurityKey = configProtector.Decrypt(encryptedSecurityKey, "SECURITY_KEY");
            if (string.IsNullOrWhiteSpace(rawSecurityKey))
            {
                Console.WriteLine("Critical Error: Failed to decrypt the SECURITY_KEY payload.");
                return;
            }

            // 4. Hash the true raw admin user password using Argon2
            byte[] passwordSalt = argon2.GenerateSalt();
            byte[] passwordHash = argon2.CreateHash(rawPassword, passwordSalt);

            // 5. Hash the raw security key using Argon2 (Removes machine/DPAPI dependency from the DB row)
            byte[] securityKeySalt = argon2.GenerateSalt();
            byte[] securityKeyHash = argon2.CreateHash(rawSecurityKey, securityKeySalt);

            using (var insertCmd = connection.CreateCommand())
            {
                insertCmd.CommandText = @"
                    INSERT INTO Users (Email, PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt, CreatedAt) 
                    VALUES (@Email, @PasswordHash, @PasswordSalt, @SecurityKeyHash, @SecurityKeySalt, CURRENT_TIMESTAMP);";

                insertCmd.Parameters.AddWithValue("@Email", adminEmail);
                insertCmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                insertCmd.Parameters.AddWithValue("@PasswordSalt", passwordSalt);

                // Save the safe, portable Argon2 hashes instead of configuration raw text wrappers
                insertCmd.Parameters.AddWithValue("@SecurityKeyHash", securityKeyHash);
                insertCmd.Parameters.AddWithValue("@SecurityKeySalt", securityKeySalt);

                insertCmd.ExecuteNonQuery();
                Console.WriteLine($"Default admin user seeded safely via decrypted and re-hashed configuration payloads.");
            }
        }
    }
}
