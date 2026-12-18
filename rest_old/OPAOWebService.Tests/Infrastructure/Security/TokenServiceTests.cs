using NUnit.Framework;
using Moq;
using Microsoft.Extensions.Configuration;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using OPAOWebService.Server.Infrastructure.Security;

namespace OPAOWebService.Tests.Infrastructure.Security
{
    [TestFixture]
    public class TokenServiceTests
    {
        private Mock<IConfiguration> _mockConfiguration;
        private TokenService _service;
        private readonly string _validUserId = "user-123";
        private readonly string _validEmail = "test@opao.org";

        [SetUp]
        public void SetUp()
        {
            _mockConfiguration = new Mock<IConfiguration>();
            _service = new TokenService(_mockConfiguration.Object);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_GenerateToken_ReturnsNonNullOrEmptyString()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var token = _service.GenerateToken(_validUserId, _validEmail);

            Assert.That(token, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_GenerateToken_ReturnsWellFormedJwtTokenStructure()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var handler = new JwtSecurityTokenHandler();

            Assert.That(handler.CanReadToken(tokenString), Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_GenerateToken_ContainsCorrectUserIdClaim()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
            var nameIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;

            Assert.That(nameIdClaim, Is.EqualTo(_validUserId));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_GenerateToken_ContainsCorrectEmailClaim()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
            var emailClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;

            Assert.That(emailClaim, Is.EqualTo(_validEmail));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_GenerateToken_ContainsUniqueJtiClaimAsGuid()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
            var jtiClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;

            Assert.That(Guid.TryParse(jtiClaim, out _), Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_GenerateToken_UsesConfiguredIssuer()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:Issuer"]).Returns("CustomIssuer");

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That(jwtToken.Issuer, Is.EqualTo("CustomIssuer"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_GenerateToken_UsesConfiguredAudience()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:Audience"]).Returns("CustomAudience");

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That(jwtToken.Audiences.First(), Is.EqualTo("CustomAudience"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_GenerateToken_CalculatesCorrectExpirationFromConfiguration()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:ExpiryDays"]).Returns("2");

            var expectedExpiry = DateTime.UtcNow.AddDays(2);
            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That(jwtToken.ValidTo, Is.GreaterThan(DateTime.UtcNow));
            Assert.That((jwtToken.ValidTo - expectedExpiry).Duration().TotalMinutes, Is.LessThan(1));
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_GenerateToken_UsesFallbackIssuerWhenConfigNull()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:Issuer"]).Returns((string)null);

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That(jwtToken.Issuer, Is.EqualTo("OPAOWebService"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_GenerateToken_UsesFallbackAudienceWhenConfigNull()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:Audience"]).Returns((string)null);

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That(jwtToken.Audiences.First(), Is.EqualTo("OPAOApplication"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_GenerateToken_UsesFallbackExpiryDaysWhenConfigNull()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:ExpiryDays"]).Returns((string)null);

            var expectedExpiry = DateTime.UtcNow.AddDays(7);
            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That((jwtToken.ValidTo - expectedExpiry).Duration().TotalMinutes, Is.LessThan(1));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_GenerateToken_UsesFallbackSecretKeyWhenConfigNull()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns((string)null);

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);

            Assert.That(tokenString, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_GenerateToken_AcceptsSecretKeyAtExactly32Characters()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns(new string('a', 32));

            var tokenString = _service.GenerateToken(_validUserId, _validEmail);

            Assert.That(tokenString, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_GenerateToken_WorksWithEmptyUserId()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var tokenString = _service.GenerateToken(string.Empty, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
            var nameIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;

            Assert.That(nameIdClaim, Is.EqualTo(string.Empty));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_GenerateToken_WorksWithEmptyEmail()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            var tokenString = _service.GenerateToken(_validUserId, string.Empty);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);
            var emailClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;

            Assert.That(emailClaim, Is.EqualTo(string.Empty));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_GenerateToken_AcceptsFractionalExpiryDays()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:ExpiryDays"]).Returns("0.5");

            var expectedExpiry = DateTime.UtcNow.AddDays(0.5);
            var tokenString = _service.GenerateToken(_validUserId, _validEmail);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(tokenString);

            Assert.That((jwtToken.ValidTo - expectedExpiry).Duration().TotalMinutes, Is.LessThan(1));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_GenerateToken_SecretKeyTooShort_ThrowsInvalidOperationException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("short-key-123");

            var ex = Assert.Throws<InvalidOperationException>(() => _service.GenerateToken(_validUserId, _validEmail));
            Assert.That(ex.Message, Is.EqualTo("JWT Secret Key must be at least 32 characters long."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_GenerateToken_SecretKeyIsEmptyString_ThrowsInvalidOperationException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns(string.Empty);

            var ex = Assert.Throws<InvalidOperationException>(() => _service.GenerateToken(_validUserId, _validEmail));
            Assert.That(ex.Message, Is.EqualTo("JWT Secret Key must be at least 32 characters long."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_GenerateToken_InvalidExpiryDaysFormat_ThrowsFormatException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");
            _mockConfiguration.Setup(c => c["JwtSettings:ExpiryDays"]).Returns("not-a-number");

            Assert.Throws<FormatException>(() => _service.GenerateToken(_validUserId, _validEmail));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_NullUserId_ThrowsArgumentNullExceptionWhenAddingClaim()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            Assert.Throws<ArgumentNullException>(() => _service.GenerateToken(null, _validEmail));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_NullEmail_ThrowsArgumentNullExceptionWhenAddingClaim()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("super-secret-key-that-is-at-least-32-characters-long");

            Assert.Throws<ArgumentNullException>(() => _service.GenerateToken(_validUserId, null));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_NullProviderInstance_ThrowsNullReferenceException()
        {
            TokenService nullService = null;

            Assert.Throws<NullReferenceException>(() => nullService.GenerateToken(_validUserId, _validEmail));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_GenerateToken_ConfigurationThrowsException_PropagatesException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Throws(new Exception("Config error"));

            var ex = Assert.Throws<Exception>(() => _service.GenerateToken(_validUserId, _validEmail));
            Assert.That(ex.Message, Is.EqualTo("Config error"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_GenerateToken_SecretKeyAt31Characters_ThrowsInvalidOperationException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns(new string('a', 31));

            var ex = Assert.Throws<InvalidOperationException>(() => _service.GenerateToken(_validUserId, _validEmail));
            Assert.That(ex.Message, Is.EqualTo("JWT Secret Key must be at least 32 characters long."));
        }

        #endregion
    }
}
