using Microsoft.Data.Sqlite;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System.Configuration;
using System.Diagnostics;

namespace OPAOWebService.Server.Factories
{
    public class SqliteDBFactory : ISqliteDBFactory
    {
        private readonly IConfiguration _configuration;
        private readonly IConfigProtector _configProtector;
        private readonly string _dbPath;

        public SqliteDBFactory(IConfiguration configuration, IConfigProtector configProtector, IHostEnvironment env)
        {
            _configuration = configuration;
            _configProtector = configProtector;
            // This ensures the DB goes into the /instance/database folder relative to app root
            _dbPath = Path.Combine(env.ContentRootPath, "instance", "database", "opao.db");
        }

        public SqliteConnection CreateConnection()
        {
            // Ensure folder exists before returning connection
            string folder = Path.GetDirectoryName(_dbPath);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            // Retrieve and decrypt the password using your protector interface
            string? encryptedKey = _configuration["SECURITY_KEY"];
            Debug.WriteLine("encrypted security key ==> " + encryptedKey);
            Console.WriteLine("encrypted security key ==> " + encryptedKey);

            string dbPassword = !string.IsNullOrEmpty(encryptedKey) ? _configProtector.Decrypt(encryptedKey, "SECURITY_KEY") : "default-key";

            Debug.WriteLine("db password ==> " + dbPassword);
            Console.WriteLine("db password ==> " + dbPassword);

            var builder = new SqliteConnectionStringBuilder()
            {
                DataSource = _dbPath,
                Password = dbPassword,
                Mode = SqliteOpenMode.ReadWriteCreate
            };

            return new SqliteConnection(builder.ToString());
        }

    }
}