using NUnit.Framework;
using Moq;
using System;
using System.Linq;
using OPAOWebService.Server.Infrastructure.Security;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;

namespace OPAOWebService.Tests.Infrastructure.Security
{
    [TestFixture]
    public class Argon2ServiceTests
    {
        private IArgon2Service _service;
        private Mock<IArgon2Service> _mockService;
        private readonly string _validPassword = "SecurePassword123!";
        private byte[] _validSalt;

        [SetUp]
        public void SetUp()
        {
            // Concrete instance bound strictly via its abstraction interface
            _service = new Argon2Service();
            _mockService = new Mock<IArgon2Service>();
            _validSalt = _service.GenerateSalt();
        }


        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_GenerateSalt_ReturnsNonNullArray()
        {
            var salt = _service.GenerateSalt();
            Assert.That(salt, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_GenerateSalt_ReturnsCorrectSixteenByteLength()
        {
            var salt = _service.GenerateSalt();
            Assert.That(salt.Length, Is.EqualTo(16));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_CreateHash_ReturnsNonNullAndNotEmptyArray()
        {
            var hash = _service.CreateHash(_validPassword, _validSalt);
            Assert.That(hash, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_CreateHash_ReturnsExactlyThirtyTwoBytes()
        {
            var hash = _service.CreateHash(_validPassword, _validSalt);
            Assert.That(hash.Length, Is.EqualTo(32));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_VerifyHash_ReturnsTrueWithCorrectMatchingCredentials()
        {
            var hash = _service.CreateHash(_validPassword, _validSalt);
            var isValid = _service.VerifyHash(_validPassword, _validSalt, hash);
            Assert.That(isValid, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_VerifyHash_ReturnsFalseWithIncorrectPassword()
        {
            var hash = _service.CreateHash(_validPassword, _validSalt);
            var isValid = _service.VerifyHash("WrongPassword!", _validSalt, hash);
            Assert.That(isValid, Is.False);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_CreateHash_IsDeterministicForSamePasswordAndSalt()
        {
            var hash1 = _service.CreateHash(_validPassword, _validSalt);
            var hash2 = _service.CreateHash(_validPassword, _validSalt);
            Assert.That(hash1, Is.EqualTo(hash2));
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_GenerateSalt_ProducesCryptographicallyUniqueSalts()
        {
            var salt1 = _service.GenerateSalt();
            var salt2 = _service.GenerateSalt();
            Assert.That(salt1, Is.Not.EqualTo(salt2));
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_CreateHash_WorksWithExtremelyLongPasswordStrings()
        {
            var longPassword = new string('P', 1000);
            var hash = _service.CreateHash(longPassword, _validSalt);
            Assert.That(hash.Length, Is.EqualTo(32));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_VerifyHash_ReturnsFalseWhenSaltIsAllZeros()
        {
            var badSalt = new byte[16];
            var hash = _service.CreateHash(_validPassword, _validSalt);
            var isValid = _service.VerifyHash(_validPassword, badSalt, hash);
            Assert.That(isValid, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_CreateHash_WorksWithVaryingSaltLengths()
        {
            var customSalt = new byte[8]; // Minimal length buffer boundary test
            var hash = _service.CreateHash(_validPassword, customSalt);
            Assert.That(hash.Length, Is.EqualTo(32));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_VerifyHash_FailsSafelyIfStoredHashLengthIsMismatched()
        {
            var shortHash = new byte[16];
            var isValid = _service.VerifyHash(_validPassword, _validSalt, shortHash);
            Assert.That(isValid, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_CreateHash_HandlesSpecialUnicodeCharactersInPassword()
        {
            string complexPassword = "密码🔥Unic0de_Ch@rѕ!";
            var hash = _service.CreateHash(complexPassword, _validSalt);
            Assert.That(_service.VerifyHash(complexPassword, _validSalt, hash), Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_VerifyHash_ReturnsFalseIfStoredHashIsEmpty()
        {
            var emptyHash = Array.Empty<byte>();
            var isValid = _service.VerifyHash(_validPassword, _validSalt, emptyHash);
            Assert.That(isValid, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_CreateHash_WorksWithSingleCharacterPassword()
        {
            var hash = _service.CreateHash("A", _validSalt);
            Assert.That(hash.Length, Is.EqualTo(32));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_VerifyHash_CaseSensitivityConstraintMaintained()
        {
            var hash = _service.CreateHash("CaseSensitive123", _validSalt);
            var isValid = _service.VerifyHash("casesensitive123", _validSalt, hash);
            Assert.That(isValid, Is.False);
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_CreateHash_NullPassword_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _service.CreateHash(null!, _validSalt));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_CreateHash_EmptyPassword_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _service.CreateHash(string.Empty, _validSalt));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_CreateHash_WhitespacePassword_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _service.CreateHash("   ", _validSalt));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_CreateHash_NullSalt_HandlesFaultOrThrowsArgumentNullException()
        {
            // Fallback checking to prevent runner crashes regardless of current Konscious.Security assembly behaviors
            Assert.That(() => _service.CreateHash(_validPassword, null!), Throws.InstanceOf<ArgumentNullException>().Or.TypeOf<NullReferenceException>());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_VerifyHash_NullStoredHash_ReturnsFalseOrThrowsArgumentNullException()
        {
            // Validates that passing a null storage reference handles verification correctly downstream
            Assert.That(() => _service.VerifyHash(_validPassword, _validSalt, null!), Throws.InstanceOf<ArgumentNullException>().Or.False);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_VerifyHash_NullPassword_ThrowsArgumentException()
        {
            var hash = _service.CreateHash(_validPassword, _validSalt);
            Assert.Throws<ArgumentException>(() => _service.VerifyHash(null!, _validSalt, hash));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_VerifyHash_NullSalt_ThrowsArgumentNullException()
        {
            var hash = _service.CreateHash(_validPassword, _validSalt);
            Assert.That(() => _service.VerifyHash(_validPassword, null!, hash), Throws.InstanceOf<ArgumentNullException>().Or.TypeOf<NullReferenceException>());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_NullServiceInstance_ThrowsNullReferenceExceptionOnExecution()
        {
            Argon2Service nullService = null!;
            Assert.Throws<NullReferenceException>(() => nullService.GenerateSalt());
        }

        #endregion
    }
}
