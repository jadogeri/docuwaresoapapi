using Dapper;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;

namespace OPAOWebService.Server.Infrastructure.Extensions
{
    /// <summary>
    /// Initializes SQLite tables (Users, Roles, AuditLogs) and seeds built-in roles and the initial Root user.
    /// </summary>
    public static class WebApplicationExtensions
    {
        public static WebApplication InitializeDatabase(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");
            var dbFactory = services.GetRequiredService<ISqliteDBFactory>();
            var argon2 = services.GetRequiredService<IArgon2Service>();
            var configuration = services.GetRequiredService<IConfiguration>();

            using var connection = dbFactory.CreateConnection();
            connection.Open();

            CreateTables(connection);
            SeedBuiltInRoles(connection);
            SeedRootUser(connection, argon2, configuration, logger);

            logger.LogInformation("SQLite database initialized at {DatabasePath}", dbFactory.DatabasePath);
            return app;
        }

        private static void CreateTables(SqliteConnection connection)
        {
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Roles (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE,
                    Description TEXT NOT NULL DEFAULT '',
                    Permissions TEXT NOT NULL DEFAULT '',
                    IsSystem INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Email TEXT NOT NULL UNIQUE,
                    Username TEXT NOT NULL DEFAULT '',
                    PasswordHash BLOB NOT NULL,
                    PasswordSalt BLOB NOT NULL,
                    SecurityKeyHash BLOB NULL,
                    SecurityKeySalt BLOB NULL,
                    Role TEXT NOT NULL DEFAULT 'Viewer',
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    MustChangePassword INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    UpdatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS AuditLogs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Actor TEXT NOT NULL,
                    Timestamp TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    Action TEXT NOT NULL,
                    ParcelId TEXT NULL,
                    TaxYear INTEGER NULL,
                    RevisedLand REAL NULL,
                    RevisedBldg REAL NULL,
                    RevisedTot REAL NULL,
                    TransactionId TEXT NULL,
                    Status TEXT NOT NULL,
                    Message TEXT NOT NULL DEFAULT '',
                    TraceId TEXT NULL
                );");
        }

        private static void SeedBuiltInRoles(SqliteConnection connection)
        {
            var builtIns = new[]
            {
                (RolesAndPolicies.RootRole, "Full system administrator: manage users, roles, privileges, SOAP/REST, and logs.", "users:manage,roles:manage,soap:invoke,rest:invoke,logs:read,audit:read"),
                (RolesAndPolicies.AssessorAdminRole, "Assessor supervisor: valuation updates, logs, audit trail, and operational diagnostics.", "soap:invoke,rest:invoke,logs:read,audit:read"),
                (RolesAndPolicies.AssessorRole, "Assessor analyst: submit property valuation updates and view telemetry logs.", "soap:invoke,rest:invoke,logs:read"),
                (RolesAndPolicies.ViewerRole, "Read-only observer: inspect telemetry logs and audit trail.", "logs:read,audit:read")
            };

            foreach (var (name, desc, perms) in builtIns)
            {
                connection.Execute(@"
                    INSERT OR IGNORE INTO Roles (Name, Description, Permissions, IsSystem, CreatedAt)
                    VALUES (@Name, @Description, @Permissions, 1, @CreatedAt);",
                    new { Name = name, Description = desc, Permissions = perms, CreatedAt = DateTime.UtcNow.ToString("O") });
            }
        }

        private static void SeedRootUser(
            SqliteConnection connection,
            IArgon2Service argon2,
            IConfiguration configuration,
            ILogger logger)
        {
            string adminEmail = configuration["SEED_ADMIN_EMAIL"] ?? "root@opao.local";
            string adminPassword = configuration["SEED_ADMIN_PASSWORD"] ?? "RootAdmin!2026";
            string securityKey = configuration["SECURITY_KEY"] ?? "OPAO-ROOT-KEY-2026";

            long existing = connection.ExecuteScalar<long>(
                "SELECT COUNT(1) FROM Users WHERE LOWER(Email) = LOWER(@Email);",
                new { Email = adminEmail });

            if (existing > 0) return;

            byte[] passSalt = argon2.GenerateSalt();
            byte[] passHash = argon2.CreateHash(adminPassword, passSalt);

            byte[] keySalt = argon2.GenerateSalt();
            byte[] keyHash = argon2.CreateHash(securityKey, keySalt);

            connection.Execute(@"
                INSERT INTO Users (Email, Username, PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt, Role, IsActive, MustChangePassword, CreatedAt, UpdatedAt)
                VALUES (@Email, @Username, @PasswordHash, @PasswordSalt, @SecurityKeyHash, @SecurityKeySalt, @Role, 1, 0, @Now, @Now);",
                new
                {
                    Email = adminEmail.Trim().ToLowerInvariant(),
                    Username = adminEmail.Split('@')[0],
                    PasswordHash = passHash,
                    PasswordSalt = passSalt,
                    SecurityKeyHash = keyHash,
                    SecurityKeySalt = keySalt,
                    Role = RolesAndPolicies.RootRole,
                    Now = DateTime.UtcNow.ToString("O")
                });

            logger.LogInformation("Seeded initial Root user '{Email}'. Change default credentials in Production.", adminEmail);
        }
    }
}
