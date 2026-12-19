using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OPAOWebService.Server.Factories.Interfaces;
using System.IO;

namespace OPAOWebService.Server.Factories
{
    /// <summary>
    /// Creates SQLite connections for OPAOWebService's local identity, RBAC, and audit trail database.
    /// </summary>
    public class SqliteDBFactory : ISqliteDBFactory
    {
        private readonly string _connectionString;
        public string DatabasePath { get; }

        public SqliteDBFactory(IConfiguration configuration, IHostEnvironment env)
        {
            var configuredPath = configuration["Sqlite:DatabasePath"];
            DatabasePath = !string.IsNullOrWhiteSpace(configuredPath)
                ? configuredPath
                : Path.Combine(env.ContentRootPath, "instance", "database", "opao.db");

            var folder = Path.GetDirectoryName(DatabasePath);
            if (!string.IsNullOrWhiteSpace(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared
            };

            _connectionString = builder.ToString();
        }

        public SqliteConnection CreateConnection()
        {
            return new SqliteConnection(_connectionString);
        }
    }
}
