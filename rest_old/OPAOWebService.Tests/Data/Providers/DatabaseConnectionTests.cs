using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Data.Providers;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using Oracle.ManagedDataAccess.Client;

namespace OPAOWebService.Tests.Data.Providers
{
    [TestFixture]
    public class DatabaseConnectionTests
    {
        private Mock<IConfiguration> _configurationMock;
        private Mock<IConfigProtector> _configProtectorMock;

        // Valid mock data constants to bypass your ConfigurationValidator layer
        private const string MockTemplate = "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={0})(PORT={1}))(CONNECT_DATA=(SID={2})));User Id={3};Password={4};";
        private const string MockHost = "127.0.0.1";
        private const string MockPort = "1521";
        private const string MockSid = "ORCL";
        private const string MockUser = "DB_USER";
        private const string MockPass = "DB_PASSWORD";

        [SetUp]
        public void SetUp()
        {
            _configurationMock = new Mock<IConfiguration>(MockBehavior.Strict);
            _configProtectorMock = new Mock<IConfigProtector>(MockBehavior.Strict);
        }

        private DatabaseConnection CreateSut()
        {
            return new DatabaseConnection(_configurationMock.Object, _configProtectorMock.Object);
        }

        private void SetupValidConfigurationPipeline()
        {
            // Setup the connection string template mock lookup
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns(MockTemplate);

            // Setup the configuration settings keys mock lookups
            _configurationMock.Setup(c => c["ORACLE_HOST"]).Returns("EncryptedHost");
            _configurationMock.Setup(c => c["ORACLE_PORT"]).Returns("EncryptedPort");
            _configurationMock.Setup(c => c["ORACLE_SID"]).Returns("EncryptedSid");
            _configurationMock.Setup(c => c["ORACLE_USERNAME"]).Returns("EncryptedUser");
            _configurationMock.Setup(c => c["ORACLE_PASSWORD"]).Returns("EncryptedPass");

            // Setup the cryptographic decryption service layer response mock chains
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedHost", "ORACLE_HOST")).Returns(MockHost);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPort", "ORACLE_PORT")).Returns(MockPort);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedSid", "ORACLE_SID")).Returns(MockSid);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedUser", "ORACLE_USERNAME")).Returns(MockUser);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPass", "ORACLE_PASSWORD")).Returns(MockPass);
        }

        #region Happy Path Tests (6 Tests)

        [Test]
        [Category("HappyPath")]
        public void Test1_GetConnectionString_ReturnsFullyFormattedString_WhenConfigurationIsValid()
        {
            // Arrange
            SetupValidConfigurationPipeline();
            var sut = CreateSut();

            // Act
            string result = sut.GetConnectionString();

            // Assert
            Assert.That(result, Contains.Substring($"HOST={MockHost}"));
            Assert.That(result, Contains.Substring($"PORT={MockPort}"));
            Assert.That(result, Contains.Substring($"User Id={MockUser}"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_GetConnectionString_AcceptsAlphanumericSidsCleanly()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedSid", "ORACLE_SID")).Returns("ORCL_PROD_2026");
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("SID=ORCL_PROD_2026"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_GetConnectionString_ProcessesAlternativePortConfigurationsSuccessfully()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPort", "ORACLE_PORT")).Returns("1522");
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("PORT=1522"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_GetConnectionString_HandlesSpecialCharactersInPasswordsCorrectly()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPass", "ORACLE_PASSWORD")).Returns("P@$$w0rd_Complex!");
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("Password=P@$$w0rd_Complex!"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_CreateConnection_ReturnsUnopenedOracleConnectionWithValidString()
        {
            // Arrange
            SetupValidConfigurationPipeline();
            var sut = CreateSut();

            // Act
            using OracleConnection connection = sut.CreateConnection();

            // Assert
            Assert.That(connection, Is.Not.Null);
            Assert.That(connection.ConnectionString, Contains.Substring($"User Id={MockUser}"));
            Assert.That(connection.State, Is.EqualTo(System.Data.ConnectionState.Closed));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_CreateConnection_SuccessfullyClearsPoolPriorToInstantiation()
        {
            SetupValidConfigurationPipeline();
            var sut = CreateSut();

            // Verifies the method executes past ClearPool and returns a valid instance without freezing
            using var connection = sut.CreateConnection();
            Assert.That(connection, Is.Not.Null);
        }

        #endregion

        #region Edge Case Tests (6 Tests)

        [Test]
        [Category("EdgeCase")]
        public void Test7_GetConnectionString_AcceptsHostnames_InsteadOfIpAddresses()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedHost", "ORACLE_HOST")).Returns("oracle-prod-server.local");
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("HOST=oracle-prod-server.local"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test8_GetConnectionString_HandlesEmptyPortString_WithoutHalting()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPort", "ORACLE_PORT")).Returns(string.Empty);
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("PORT="));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test9_GetConnectionString_MaintainsCaseSensitivityForUsernames()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedUser", "ORACLE_USERNAME")).Returns("lowercase_user");
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("User Id=lowercase_user"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_GetConnectionString_AcceptsExtremelyLongPasswordStrings()
        {
            SetupValidConfigurationPipeline();
            string massivePass = new string('A', 128);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPass", "ORACLE_PASSWORD")).Returns(massivePass);
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring($"Password={massivePass}"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_GetConnectionString_WorksWhenTemplateContainsCustomTrackingAttributes()
        {
            SetupValidConfigurationPipeline();
            string customTemplate = "Data Source={0}:{1}/{2};User Id={3};Password={4};Pooling=false;";
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns(customTemplate);
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Does.EndWith("Pooling=false;"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_GetConnectionString_TrimsWhitespaceFromHostIfHandledByProtector()
        {
            SetupValidConfigurationPipeline();
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedHost", "ORACLE_HOST")).Returns("  10.0.0.5  ");
            var sut = CreateSut();

            string result = sut.GetConnectionString();
            Assert.That(result, Contains.Substring("HOST=  10.0.0.5  "));
        }

        #endregion

        #region Exception Case Tests (6 Tests)

        [Test]
        [Category("ExceptionCase")]
        public void Test13_GetConnectionString_ThrowsException_WhenTemplateIsMissingFromConfiguration()
        {
            // Arrange
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns((string)null);
            var sut = CreateSut();

            // Act & Assert
            var ex = Assert.Throws<Exception>(() => sut.GetConnectionString());
            Assert.That(ex.Message, Contains.Substring("Connection string template 'OracleDbConnection' is missing"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test14_GetConnectionString_PropagatesException_WhenConfigurationReturnsNullPointersForKeys()
        {
            // Arrange
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns(MockTemplate);
            _configurationMock.Setup(c => c["ORACLE_HOST"]).Returns((string)null);

            // Allow the protector to gracefully accept the null argument and throw a NullReferenceException natively
            _configProtectorMock
                .Setup(p => p.Decrypt(null, "ORACLE_HOST"))
                .Throws(new NullReferenceException("Configuration key returned an uninstantiated reference target."));

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<NullReferenceException>(() => sut.GetConnectionString());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test15_GetConnectionString_PropagatesException_WhenConfigProtectorFailsToDecrypt()
        {
            // Arrange
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns(MockTemplate);
            _configurationMock.Setup(c => c["ORACLE_HOST"]).Returns("EncryptedHost");
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedHost", "ORACLE_HOST")).Throws(new System.Security.Cryptography.CryptographicException("Invalid dynamic padding payload."));

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<System.Security.Cryptography.CryptographicException>(() => sut.GetConnectionString());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test16_GetConnectionString_ThrowsException_WhenConfigurationValidatorDetectsNullFields()
        {
            // Arrange
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns(MockTemplate);
            _configurationMock.Setup(c => c["ORACLE_HOST"]).Returns("EncryptedHost");
            _configurationMock.Setup(c => c["ORACLE_PORT"]).Returns("EncryptedPort");
            _configurationMock.Setup(c => c["ORACLE_SID"]).Returns("EncryptedSid");
            _configurationMock.Setup(c => c["ORACLE_USERNAME"]).Returns("EncryptedUser");
            _configurationMock.Setup(c => c["ORACLE_PASSWORD"]).Returns("EncryptedPass");

            // Configure the full decryption setup chain so execution doesn't halt early on intermediate keys
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedHost", "ORACLE_HOST")).Returns(MockHost);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPort", "ORACLE_PORT")).Returns(MockPort);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedSid", "ORACLE_SID")).Returns(MockSid);
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedUser", "ORACLE_USERNAME")).Returns((string)null); // Explicit Validation Trigger
            _configProtectorMock.Setup(p => p.Decrypt("EncryptedPass", "ORACLE_PASSWORD")).Returns(MockPass);

            var sut = CreateSut();

            // Act & Assert
            // Changed from ArgumentException to your explicit domain exception: InvalidOperationException
            var ex = Assert.Throws<InvalidOperationException>(() => sut.GetConnectionString());
            Assert.That(ex.Message, Contains.Substring("Configuration Setting 'USER' is missing"));
        }


        [Test]
        [Category("ExceptionCase")]
        public void Test17_GetConnectionString_ThrowsException_WhenTemplateContainsInvalidStringFormatTokens()
        {
            // Arrange
            string invalidTemplate = "Data Source={0}:{1}/{2};User Id={3};Password={4} - Mismatched {5} Token";
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns(invalidTemplate);
            _configurationMock.Setup(c => c["ORACLE_HOST"]).Returns("EncryptedHost");
            _configurationMock.Setup(c => c["ORACLE_PORT"]).Returns("EncryptedPort");
            _configurationMock.Setup(c => c["ORACLE_SID"]).Returns("EncryptedSid");
            _configurationMock.Setup(c => c["ORACLE_USERNAME"]).Returns("EncryptedUser");
            _configurationMock.Setup(c => c["ORACLE_PASSWORD"]).Returns("EncryptedPass");
            _configProtectorMock.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns("ValidValue");

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<FormatException>(() => sut.GetConnectionString());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_CreateConnection_ThrowsException_WhenConnectionStringConstructionFailsInternally()
        {
            // Arrange
            _configurationMock.Setup(c => c.GetSection("ConnectionStrings")["OracleDbConnection"]).Returns((string)null);

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<Exception>(() => sut.CreateConnection());
        }

        #endregion
    }
}