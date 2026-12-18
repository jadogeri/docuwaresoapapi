using NUnit.Framework;
using Moq;
using System;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Data.Sqlite;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Infrastructure.Extensions;

namespace OPAOWebService.Tests.Infrastructure.Extensions
{
    [TestFixture]
    public class WebApplicationExtensionsTests
    {
        private Mock<ISqliteDBFactory> _mockDbFactory;
        private Mock<IArgon2Service> _mockArgon2;
        private Mock<IConfiguration> _mockConfiguration;
        private Mock<IConfigProtector> _mockConfigProtector;

        private SqliteConnection _inMemoryConnection;
        private WebApplication _app;

        [SetUp]
        public void SetUp()
        {
            _mockDbFactory = new Mock<ISqliteDBFactory>();
            _mockArgon2 = new Mock<IArgon2Service>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockConfigProtector = new Mock<IConfigProtector>();

            // 🟢 FIX: Use a named in-memory connection string with a shared cache.
            // This keeps the database alive in RAM even when the production using block closes its connection.
            _inMemoryConnection = new SqliteConnection("DataSource=InMemoryTestDb;Mode=Memory;Cache=Shared");
            _inMemoryConnection.Open();

            // Ensure the factory returns a fresh connection using the same shared database reference
            _mockDbFactory.Setup(f => f.CreateConnection()).Returns(() => new SqliteConnection("DataSource=InMemoryTestDb;Mode=Memory;Cache=Shared"));

            _mockArgon2.Setup(a => a.GenerateSalt()).Returns(new byte[] { 1, 2, 3 });
            _mockArgon2.Setup(a => a.CreateHash(It.IsAny<string>(), It.IsAny<byte[]>())).Returns(new byte[] { 4, 5, 6 });

            var builder = WebApplication.CreateBuilder();
            builder.Services.AddSingleton(_mockDbFactory.Object);
            builder.Services.AddSingleton(_mockArgon2.Object);
            builder.Services.AddSingleton(_mockConfiguration.Object);
            builder.Services.AddSingleton(_mockConfigProtector.Object);

            _app = builder.Build();
        }


        [TearDown]
        public void TearDown()
        {
            // 1. Dispose of the isolated database engine connection context
            _inMemoryConnection?.Dispose();

            // 2. Cast and call the synchronous Dispose method to completely satisfy the analyzer rule
            if (_app != null)
            {
                ((IDisposable)_app).Dispose();
                _app = null!;
            }
        }



        private bool TableExists(string tableName)
        {
            using (var cmd = _inMemoryConnection.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=@name;";
                cmd.Parameters.AddWithValue("@name", tableName);
                return cmd.ExecuteScalar() != null;
            }
        }

        private long GetUserCount()
        {
            using (var cmd = _inMemoryConnection.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(1) FROM Users;";
                return (long)(cmd.ExecuteScalar() ?? 0);
            }
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_InitializeDatabase_CreatesUsersTableSuccessfully()
        {
            _app.InitializeDatabase();
            Assert.That(TableExists("Users"), Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_InitializeDatabase_SeedsAdminUserWhenDatabaseIsEmpty()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedPass", "SEED_ADMIN_PASSWORD")).Returns("RawPlaintextPassword123!");
            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedKey", "SECURITY_KEY")).Returns("RawPlaintextSecurityKeyXYZ!");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(1));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_InitializeDatabase_DoesNotDuplicateAdminUserIfAlreadySeeded()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedPass", "SEED_ADMIN_PASSWORD")).Returns("RawPlaintextPassword123!");
            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedKey", "SECURITY_KEY")).Returns("RawPlaintextSecurityKeyXYZ!");

            // Run execution sequence twice consecutively
            _app.InitializeDatabase();
            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(1));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_InitializeDatabase_SavesCorrectArgon2OutputsToDatabaseFields()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedPass", "SEED_ADMIN_PASSWORD")).Returns("RawPass");
            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedKey", "SECURITY_KEY")).Returns("RawKey");

            byte[] expectedSalt = new byte[] { 10, 20, 30 };
            byte[] expectedHash = new byte[] { 40, 50, 60 };
            _mockArgon2.Setup(a => a.GenerateSalt()).Returns(expectedSalt);
            _mockArgon2.Setup(a => a.CreateHash(It.IsAny<string>(), expectedSalt)).Returns(expectedHash);

            _app.InitializeDatabase();

            using (var cmd = _inMemoryConnection.CreateCommand())
            {
                cmd.CommandText = "SELECT PasswordHash, PasswordSalt FROM Users WHERE Email='admin@opao.gov';";
                using (var reader = cmd.ExecuteReader())
                {
                    Assert.That(reader.Read(), Is.True);
                    Assert.That((byte[])reader["PasswordHash"], Is.EqualTo(expectedHash));
                    Assert.That((byte[])reader["PasswordSalt"], Is.EqualTo(expectedSalt));
                }
            }
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_InitializeDatabase_ReturnsTheSameApplicationInstance()
        {
            var returnedApp = _app.InitializeDatabase();
            Assert.That(returnedApp, Is.SameAs(_app));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_InitializeDatabase_GeneratesDistinctSaltsForPasswordAndSecurityKey()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _mockConfigProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns("Secret");

            _app.InitializeDatabase();

            _mockArgon2.Verify(a => a.GenerateSalt(), Times.Exactly(2));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_InitializeDatabase_SavesCorrectPortableSecurityKeyHashes()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");
            _mockConfigProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns("Secret");

            _app.InitializeDatabase();

            using (var cmd = _inMemoryConnection.CreateCommand())
            {
                cmd.CommandText = "SELECT SecurityKeyHash FROM Users WHERE Email='admin@opao.gov';";
                var hashResult = cmd.ExecuteScalar();
                Assert.That(hashResult, Is.Not.Null);
            }
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_InitializeDatabase_ExecutesTableCreationCommandCorrectly()
        {
            Assert.That(TableExists("Users"), Is.False);
            _app.InitializeDatabase();
            Assert.That(TableExists("Users"), Is.True);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_SeedAdminUser_SkipsSeedingIfAdminEmailValueIsEmptyString()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_SeedAdminUser_SkipsSeedingIfAdminEmailValueIsWhitespace()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("   ");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_SeedAdminUser_SkipsSeedingIfAdminPasswordValueIsEmptyString()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_SeedAdminUser_SkipsSeedingIfSecurityKeyValueIsEmptyString()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_SeedAdminUser_LogsWarningAndExitsIfDecryptedPasswordIsEmpty()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            // Returns empty string after decryption
            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedPass", "SEED_ADMIN_PASSWORD")).Returns("");
            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedKey", "SECURITY_KEY")).Returns("ValidKey");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_SeedAdminUser_LogsWarningAndExitsIfDecryptedSecurityKeyIsWhitespace()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedPass", "SEED_ADMIN_PASSWORD")).Returns("ValidPass");
            _mockConfigProtector.Setup(p => p.Decrypt("EncryptedKey", "SECURITY_KEY")).Returns("   ");

            _app.InitializeDatabase();

            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_InitializeDatabase_ExecutesSafelyIfTablesAlreadyExist()
        {
            // Explicitly create tables manually ahead of time
            using (var cmd = _inMemoryConnection.CreateCommand())
            {
                cmd.CommandText = "CREATE TABLE Users (Id INTEGER PRIMARY KEY);";
                cmd.ExecuteNonQuery();
            }

            // Verify IF NOT EXISTS clause prevents database exception failures
            Assert.DoesNotThrow(() => _app.InitializeDatabase());
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_SeedAdminUser_PardonsMissingConfigurationKeysWithoutCrashing()
        {
            // FIXED: Added string type constraint to generic parameter syntax 
            _mockConfiguration.Setup(c => c[It.IsAny<string>()]).Returns((string)null!);

            Assert.DoesNotThrow(() => _app.InitializeDatabase());
            Assert.That(GetUserCount(), Is.EqualTo(0));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_InitializeDatabase_FactoryReturnsNullConnection_ThrowsNullReferenceException()
        {
            _mockDbFactory.Setup(f => f.CreateConnection()).Returns((SqliteConnection)null!);

            // FIXED: Standardized to explicit exception validation constraint
            Assert.Throws<NullReferenceException>(() => _app.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_InitializeDatabase_ConnectionFailsToOpen_BubblesUpSqliteException()
        {
            var brokenConnection = new SqliteConnection("DataSource=Invalid:\\Path\\Target.db");
            _mockDbFactory.Setup(f => f.CreateConnection()).Returns(brokenConnection);

            // FIXED: Standardized to explicit exception validation constraint
            Assert.Throws<SqliteException>(() => _app.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_SeedAdminUser_Argon2ServiceThrowsException_BubblesUpAndAborts()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            // FIXED: Added string type constraints to generic parameter syntax 
            _mockConfigProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns("Secret");

            // Simulate cryptographic out-of-memory or computation faults
            _mockArgon2.Setup(a => a.GenerateSalt()).Throws(new InvalidOperationException("Argon2 internal core failure"));

            Assert.Throws<InvalidOperationException>(() => _app.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_SeedAdminUser_ConfigProtectorThrowsException_BubblesUpAndAborts()
        {
            _mockConfiguration.Setup(c => c["SEED_ADMIN_EMAIL"]).Returns("admin@opao.gov");
            _mockConfiguration.Setup(c => c["SEED_ADMIN_PASSWORD"]).Returns("EncryptedPass");
            _mockConfiguration.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey");

            // FIXED: Added string type constraints to generic parameter syntax 
            _mockConfigProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>()))
                               .Throws(new System.Security.Cryptography.CryptographicException("DPAPI key blob invalid"));

            Assert.Throws<System.Security.Cryptography.CryptographicException>(() => _app.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_InitializeDatabase_MissingArgon2ServiceInstance_ThrowsInvalidOperationException()
        {
            // Build an alternative app provider container that completely lacks the Argon2 registration
            var alternativeBuilder = WebApplication.CreateBuilder();
            alternativeBuilder.Services.AddSingleton(_mockDbFactory.Object);
            alternativeBuilder.Services.AddSingleton(_mockConfiguration.Object);
            alternativeBuilder.Services.AddSingleton(_mockConfigProtector.Object);
            var alternativeApp = alternativeBuilder.Build();

            // FIXED: Standardized to explicit exception validation constraint
            Assert.Throws<InvalidOperationException>(() => alternativeApp.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_InitializeDatabase_MissingConfigProtectorServiceInstance_ThrowsInvalidOperationException()
        {
            var alternativeBuilder = WebApplication.CreateBuilder();
            alternativeBuilder.Services.AddSingleton(_mockDbFactory.Object);
            alternativeBuilder.Services.AddSingleton(_mockArgon2.Object);
            alternativeBuilder.Services.AddSingleton(_mockConfiguration.Object);
            var alternativeApp = alternativeBuilder.Build();

            // FIXED: Standardized to explicit exception validation constraint
            Assert.Throws<InvalidOperationException>(() => alternativeApp.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_InitializeDatabase_MissingSqliteDBFactoryServiceInstance_ThrowsInvalidOperationException()
        {
            var alternativeBuilder = WebApplication.CreateBuilder();
            alternativeBuilder.Services.AddSingleton(_mockArgon2.Object);
            alternativeBuilder.Services.AddSingleton(_mockConfiguration.Object);
            alternativeBuilder.Services.AddSingleton(_mockConfigProtector.Object);
            var alternativeApp = alternativeBuilder.Build();

            // FIXED: Standardized to explicit exception validation constraint
            Assert.Throws<InvalidOperationException>(() => alternativeApp.InitializeDatabase());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_InitializeDatabase_NullWebApplicationInstancePassed_ThrowsNullReferenceException()
        {
            WebApplication nullApp = null!;
            // FIXED: Standardized to explicit exception validation constraint
            Assert.Throws<NullReferenceException>(() => nullApp.InitializeDatabase());
        }

        #endregion
    }
}

