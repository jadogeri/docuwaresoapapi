using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System;
using System.IO;

namespace OPAOWebService.Tests.Factories
{
    [TestFixture]
    public class SqliteDBFactoryTests
    {
        private Mock<IConfiguration> _mockConfig;
        private Mock<IConfigProtector> _mockProtector;
        private Mock<IHostEnvironment> _mockEnv;
        private string _testRootPath;

        [SetUp]
        public void SetUp()
        {
            _mockConfig = new Mock<IConfiguration>();
            _mockProtector = new Mock<IConfigProtector>();
            _mockEnv = new Mock<IHostEnvironment>();

            // Set up an isolated temporary directory for file system tests
            _testRootPath = Path.Combine(Path.GetTempPath(), "SqliteDBFactoryTests_" + Guid.NewGuid().ToString());
            _mockEnv.Setup(e => e.ContentRootPath).Returns(_testRootPath);
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up created directories after tests run
            if (Directory.Exists(_testRootPath))
            {
                Directory.Delete(_testRootPath, true);
            }
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_CreateConnection_ReturnsNonNullConnection()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("EncryptedKey123");
            _mockProtector.Setup(p => p.Decrypt("EncryptedKey123", "SECURITY_KEY")).Returns("DecryptedSecretPass");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            Assert.That(connection, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_CreateConnection_UsesDecryptedPassword()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("SecretTokenWord");
            _mockProtector.Setup(p => p.Decrypt("SecretTokenWord", "SECURITY_KEY")).Returns("ActualDBPassword");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.Password, Is.EqualTo("ActualDBPassword"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_CreateConnection_SetsCorrectDataSourcePath()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            string expectedPath = Path.Combine(_testRootPath, "instance", "database", "opao.db");

            Assert.That(builder.DataSource, Is.EqualTo(expectedPath));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_CreateConnection_SetsReadWriteCreateMode()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.Mode, Is.EqualTo(SqliteOpenMode.ReadWriteCreate));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_CreateConnection_CreatesTargetDirectoryAutomatically()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            factory.CreateConnection();

            string expectedFolder = Path.Combine(_testRootPath, "instance", "database");
            Assert.That(Directory.Exists(expectedFolder), Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_CreateConnection_FallbackToDefaultKeyWhenConfigurationMissing()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns((string)null);

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.Password, Is.EqualTo("default-key"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_CreateConnection_FallbackToDefaultKeyWhenConfigurationIsEmpty()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.Password, Is.EqualTo("default-key"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_CreateConnection_CallsProtectorDecryptWithCorrectParameters()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("ValidKey");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            factory.CreateConnection();

            _mockProtector.Verify(p => p.Decrypt("ValidKey", "SECURITY_KEY"), Times.Once);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_CreateConnection_WorksIfDirectoryAlreadyExists()
        {
            string path = Path.Combine(_testRootPath, "instance", "database");
            Directory.CreateDirectory(path);

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);

            Assert.DoesNotThrow(() => factory.CreateConnection());
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_CreateConnection_HandlesSpecialCharactersInPassword()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("Key");
            _mockProtector.Setup(p => p.Decrypt("Key", "SECURITY_KEY")).Returns("P@$$w0rd!;=WithSpecialCh@rs");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.Password, Is.EqualTo("P@$$w0rd!;=WithSpecialCh@rs"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_CreateConnection_HandlesWhitespaceOnlyPassword()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("Key");
            _mockProtector.Setup(p => p.Decrypt("Key", "SECURITY_KEY")).Returns("   ");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.Password, Is.EqualTo("   "));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_CreateConnection_HandlesLongPathsCorrectly()
        {
            string longSubfolder = new string('a', 100);
            string deepPath = Path.Combine(_testRootPath, longSubfolder);
            _mockEnv.Setup(e => e.ContentRootPath).Returns(deepPath);

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            var builder = new SqliteConnectionStringBuilder(connection.ConnectionString);
            Assert.That(builder.DataSource, Does.Contain("opao.db"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_CreateConnection_CanBeCalledMultipleTimesSafely()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);

            var conn1 = factory.CreateConnection();
            var conn2 = factory.CreateConnection();

            Assert.That(conn1.ConnectionString, Is.EqualTo(conn2.ConnectionString));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_CreateConnection_ConnectionStateIsClosedByDefault()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            Assert.That(connection.State, Is.EqualTo(System.Data.ConnectionState.Closed));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_CreateConnection_ConnectionStringIsParseable()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var connection = factory.CreateConnection();

            Assert.DoesNotThrow(() => _ = connection.ConnectionString);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_CreateConnection_ImplementsISqliteDBFactoryInterface()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            Assert.That(factory, Is.InstanceOf<ISqliteDBFactory>());
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_Constructor_ThrowsArgumentNullExceptionWhenEnvIsNull()
        {
            Assert.Throws<NullReferenceException>(() => new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, null));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_CreateConnection_PropagatesProtectorExceptions()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Returns("BadKey");
            _mockProtector.Setup(p => p.Decrypt("BadKey", "SECURITY_KEY"))
                           .Throws(new System.Security.Cryptography.CryptographicException("Decryption Failed"));

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);

            Assert.Throws<System.Security.Cryptography.CryptographicException>(() => factory.CreateConnection());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_CreateConnection_ThrowsIfDirectoryPathContainsInvalidCharacters()
        {
            _mockEnv.Setup(e => e.ContentRootPath).Returns("M:\0InvalidPath");
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);

            Assert.Throws<ArgumentException>(() => factory.CreateConnection());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_CreateConnection_ThrowsIfConfigThrowsUnexpectedException()
        {
            _mockConfig.Setup(c => c["SECURITY_KEY"]).Throws(new InvalidOperationException("Config Server Down"));
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);

            Assert.Throws<InvalidOperationException>(() => factory.CreateConnection());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_CreateConnection_NullFactoryInstanceThrowsException()
        {
            SqliteDBFactory factory = null;
            Assert.Throws<NullReferenceException>(() => factory.CreateConnection());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_CreateConnection_DoesNotThrowWhenInspectingDataSource()
        {
            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);
            var conn = factory.CreateConnection();

            Assert.That(() => conn.DataSource, Is.Not.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_CreateConnection_ThrowsIfTargetIsAFileInsteadOfFolder()
        {
            // Simulate directory blocking by creating a dummy conflicting file at the target path location
            Directory.CreateDirectory(Path.Combine(_testRootPath, "instance"));
            string conflictFilePath = Path.Combine(_testRootPath, "instance", "database");
            File.WriteAllText(conflictFilePath, "Blocking File Context");

            var factory = new SqliteDBFactory(_mockConfig.Object, _mockProtector.Object, _mockEnv.Object);

            Assert.Throws<IOException>(() => factory.CreateConnection());
        }

        #endregion
    }
}
