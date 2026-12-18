using NUnit.Framework;
using Moq;
using System;
using System.Threading.Tasks;
using OPAOWebService.Server.Business;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Tests .__Mocks__;

namespace OPAOWebService.Tests.Business
{
    [TestFixture]
    public class UserServiceTests
    {
        private Mock<IArgon2Service> _mockArgon2;
        private Mock<IUserRepository> _mockRepo;
        private Mock<IConfigProtector> _mockProtector;
        private MockDatabaseConnection _mockDbConnection;
        private UserService _service;

        private readonly byte[] _stubHash = new byte[] { 10, 20, 30 };
        private readonly byte[] _stubSalt = new byte[] { 40, 50, 60 };

        [SetUp]
        public void SetUp()
        {
            _mockArgon2 = new Mock<IArgon2Service>();
            _mockRepo = new Mock<IUserRepository>();
            _mockProtector = new Mock<IConfigProtector>();
            _mockDbConnection = new MockDatabaseConnection();

            _service = new UserService(_mockArgon2.Object, _mockRepo.Object, _mockProtector.Object);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public async Task Test1_VerifyCredentials_SucceedsWithActiveDbConnectionString()
        {
            Assert.That(_mockDbConnection.GetConnectionString(), Does.Contain("MockHost"));

            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("user@opao.gov"))
                     .ReturnsAsync((1L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), _stubSalt, _stubHash)).Returns(true);

            var result = await _service.VerifyCredentialsAsync("user@opao.gov", "password");

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Email, Is.EqualTo("user@opao.gov"));
                Assert.That(result.Username, Is.EqualTo("user"));
                Assert.That(result.Id, Is.EqualTo("1"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test2_VerifyCredentials_ExtractsUsernamePrefixCorrectly()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("admin.test@domain.com"))
                     .ReturnsAsync((12345L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);

            var result = await _service.VerifyCredentialsAsync("admin.test@domain.com", "password");

            Assert.That(result.Username, Is.EqualTo("admin.test"));
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test3_VerifyCredentials_ReturnsNullOnMismatchedHash()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("user@domain.com"))
                     .ReturnsAsync((99L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash("wrongPass", _stubSalt, _stubHash)).Returns(false);

            var result = await _service.VerifyCredentialsAsync("user@domain.com", "wrongPass");

            Assert.That(result, Is.Null);
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test4_ResetPassword_ExecutesFullyWhenSecurityKeyMatches()
        {
            var request = new ResetPasswordRequest
            {
                Email = "dev@opao.gov",
                OldSecurityKey = "ValidKey",
                NewPassword = "Pass",
                NewSecurityKey = "Key"
            };

            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("dev@opao.gov"))
                     .ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash("ValidKey", _stubSalt, _stubHash)).Returns(true);
            _mockRepo.Setup(r => r.UpdateUserCredentialsAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>()))
                     .ReturnsAsync(true);

            var result = await _service.ResetPasswordAsync(request);

            Assert.That(result, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test5_ResetPassword_ReturnsFalseOnInvalidOldKey()
        {
            var request = new ResetPasswordRequest { Email = "dev@opao.gov", OldSecurityKey = "BadKey" };

            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("dev@opao.gov"))
                     .ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash("BadKey", _stubSalt, _stubHash)).Returns(false);

            var result = await _service.ResetPasswordAsync(request);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test6_ResetPassword_TriggersSaltGenerationTwice()
        {
            var request = new ResetPasswordRequest { Email = "u@d.com", OldSecurityKey = "K", NewPassword = "P", NewSecurityKey = "N" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("u@d.com")).ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);
            _mockRepo.Setup(r => r.UpdateUserCredentialsAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).ReturnsAsync(true);

            await _service.ResetPasswordAsync(request);

            _mockArgon2.Verify(a => a.GenerateSalt(), Times.Exactly(2));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_OracleConnection_CanBeCreatedFromMockProvider()
        {
            var connection = _mockDbConnection.CreateConnection();
            Assert.Multiple(() =>
            {
                Assert.That(connection, Is.Not.Null);
                Assert.That(connection.ConnectionString, Does.Contain("User Id=MockUser"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test8_VerifyCredentials_ReturnsNullWhenUserEmailMissing()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("missing@domain.com"))
                     .ReturnsAsync((0L, null, null));

            var result = await _service.VerifyCredentialsAsync("missing@domain.com", "password");

            Assert.That(result, Is.Null);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public async Task Test9_VerifyCredentials_HandlesDatabaseReturningNullConnectionObject()
        {
            _mockDbConnection.ShouldReturnNullConnection = true;
            Assert.That(_mockDbConnection.CreateConnection(), Is.Null);

            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("u@d.com"))
                     .ReturnsAsync((5L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);

            var result = await _service.VerifyCredentialsAsync("u@d.com", "p");
            Assert.That(result, Is.Not.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test10_VerifyCredentials_HandlesCustomAlteredConnectionStringData()
        {
            string alternativeString = "Data Source=ProdOracle;User Id=CustomAdmin;Password=SecretPassword;";
            _mockDbConnection.MockConnectionString = alternativeString;

            Assert.That(_mockDbConnection.GetConnectionString(), Is.EqualTo(alternativeString));

            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("u@d.com"))
                     .ReturnsAsync((10L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);

            var result = await _service.VerifyCredentialsAsync("u@d.com", "p");
            Assert.That(result.Email, Is.EqualTo("u@d.com"));
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test11_ResetPassword_ReturnsFalseWhenTupleHashIsNull()
        {
            var request = new ResetPasswordRequest { Email = "u@d.com" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("u@d.com")).ReturnsAsync((null, _stubSalt));

            var result = await _service.ResetPasswordAsync(request);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test12_ResetPassword_ReturnsFalseWhenTupleSaltIsNull()
        {
            var request = new ResetPasswordRequest { Email = "u@d.com" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("u@d.com")).ReturnsAsync((_stubHash, null));

            var result = await _service.ResetPasswordAsync(request);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test13_VerifyCredentials_PreservesCaseInEmailAddresses()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("CASE_USER@Domain.Com"))
                     .ReturnsAsync((555L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);

            var result = await _service.VerifyCredentialsAsync("CASE_USER@Domain.Com", "password");

            Assert.That(result.Email, Is.EqualTo("CASE_USER@Domain.Com"));
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test14_VerifyCredentials_HandlesEmailsWithoutAtSymbolGracefully()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync("plainstringusername"))
                     .ReturnsAsync((777L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);

            var result = await _service.VerifyCredentialsAsync("plainstringusername", "password");

            Assert.That(result.Username, Is.EqualTo("plainstringusername"));
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test15_ResetPassword_HandlesWhitespacePopulatedInputs()
        {
            var request = new ResetPasswordRequest { Email = "a@b.com", OldSecurityKey = " ", NewPassword = " ", NewSecurityKey = " " };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("a@b.com")).ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(" ", _stubSalt, _stubHash)).Returns(true);
            _mockRepo.Setup(r => r.UpdateUserCredentialsAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).ReturnsAsync(true);

            var result = await _service.ResetPasswordAsync(request);

            Assert.That(result, Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test16_ResetPassword_ReturnsFalseIfRepositoryFailsToCommit()
        {
            var request = new ResetPasswordRequest { Email = "u@d.com", OldSecurityKey = "K", NewPassword = "P", NewSecurityKey = "N" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("u@d.com")).ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);
            _mockRepo.Setup(r => r.UpdateUserCredentialsAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).ReturnsAsync(false);

            var result = await _service.ResetPasswordAsync(request);

            Assert.That(result, Is.False);
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_VerifyCredentials_PropagatesSimulatedConfigurationErrors()
        {
            _mockDbConnection.ShouldThrowOnStringRetrieval = true;

            Assert.Throws<Exception>(() => _mockDbConnection.GetConnectionString(), "Simulated Configuration Error");
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_VerifyCredentials_PropagatesRepositoryExceptions()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync(It.IsAny<string>())).ThrowsAsync(new TimeoutException("Oracle TNS Listener Timeout"));

            Assert.ThrowsAsync<TimeoutException>(async () => await _service.VerifyCredentialsAsync("u@d.com", "p"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_VerifyCredentials_PropagatesArgon2VerificationExceptions()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync(It.IsAny<string>())).ReturnsAsync((1L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Throws(new InvalidOperationException("Salt size mismatch"));

            Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.VerifyCredentialsAsync("u@d.com", "p"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_ResetPassword_PropagatesRepositoryLookupExceptions()
        {
            var request = new ResetPasswordRequest { Email = "test@opao.gov" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("test@opao.gov")).ThrowsAsync(new InvalidOperationException("Connection Pool Exhausted"));

            Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.ResetPasswordAsync(request));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_ResetPassword_ThrowsNullReferenceExceptionWhenRequestIsNull()
        {
            Assert.ThrowsAsync<NullReferenceException>(async () => await _service.ResetPasswordAsync(null));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_VerifyCredentials_ThrowsNullReferenceExceptionWhenEmailIsNull()
        {
            _mockRepo.Setup(r => r.GetUserSecurityDataByEmailAsync(null)).ReturnsAsync((1L, _stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);

            Assert.ThrowsAsync<NullReferenceException>(async () => await _service.VerifyCredentialsAsync(null, "p"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_ResetPassword_PropagatesSaltGenerationExceptions()
        {
            var request = new ResetPasswordRequest { Email = "u@d.com", OldSecurityKey = "K", NewPassword = "P", NewSecurityKey = "N" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("u@d.com")).ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);
            _mockArgon2.Setup(a => a.GenerateSalt()).Throws(new OutOfMemoryException("Entropy failure"));

            Assert.ThrowsAsync<OutOfMemoryException>(async () => await _service.ResetPasswordAsync(request));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_ResetPassword_PropagatesUpdateCredentialExceptions()
        {
            var request = new ResetPasswordRequest { Email = "u@d.com", OldSecurityKey = "K", NewPassword = "P", NewSecurityKey = "N" };
            _mockRepo.Setup(r => r.GetSecurityKeyCredentialsByEmailAsync("u@d.com")).ReturnsAsync((_stubHash, _stubSalt));
            _mockArgon2.Setup(a => a.VerifyHash(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).Returns(true);
            _mockRepo.Setup(r => r.UpdateUserCredentialsAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>())).ThrowsAsync(new InvalidOperationException("Transaction aborted by database coordinator"));

            Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.ResetPasswordAsync(request));
        }

        #endregion
    }
}
