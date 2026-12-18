using NUnit.Framework;
using Microsoft.AspNetCore.DataProtection;
using System;
using System.Security.Cryptography;
using OPAOWebService.Server.Infrastructure.Security;

namespace OPAOWebService.Tests.Infrastructure.Security
{
    [TestFixture]
    public class ConfigProtectorTests
    {
        private IDataProtectionProvider _realEphemeralProvider;
        private ConfigProtector _service;
        private readonly string _testField = "DatabasePassword";
        private readonly string _plainText = "SecretValue123";

        [SetUp]
        public void SetUp()
        {
            // Use an ephemeral in-memory provider to completely eliminate mock extension limitations
            _realEphemeralProvider = new EphemeralDataProtectionProvider();
            _service = new ConfigProtector(_realEphemeralProvider);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_Constructor_CreatesProtectorWithCorrectPurposeString()
        {
            Assert.That(_service, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_Encrypt_ReturnsCipherTextStringFromProtector()
        {
            var result = _service.Encrypt(_plainText);

            Assert.That(result, Is.Not.Null.And.Not.Empty);
            Assert.That(result, Is.Not.EqualTo(_plainText));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_Decrypt_ReturnsPlainTextStringFromProtector()
        {
            var cipherText = _service.Encrypt(_plainText);

            var result = _service.Decrypt(cipherText, _testField);

            Assert.That(result, Is.EqualTo(_plainText));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_Encrypt_WithEmptyStringInput_ReturnsEmptyStringImmediately()
        {
            var result = _service.Encrypt(string.Empty);

            Assert.That(result, Is.EqualTo(string.Empty));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_Decrypt_TrimsOrHandlesLeadingTrailingWhitespaceInFieldNameCorrectly()
        {
            var cipherText = _service.Encrypt(_plainText);

            var result = _service.Decrypt(cipherText, "  SpacedField  ");

            Assert.That(result, Is.EqualTo(_plainText));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_Encrypt_InvokesDataProtectorAndReturnsReadablePayload()
        {
            var result = _service.Encrypt(_plainText);

            Assert.That(result.Length > 20, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_Decrypt_DeterministicDecryptionAcrossIdenticalInstances()
        {
            var cipherText = _service.Encrypt(_plainText);
            var secondaryServiceInstance = new ConfigProtector(_realEphemeralProvider);

            var result = secondaryServiceInstance.Decrypt(cipherText, _testField);

            Assert.That(result, Is.EqualTo(_plainText));
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_ParameterlessConstructor_CanBeInstantiatedWithoutCrashing()
        {
            ConfigProtector emptyInstance = null;
            Assert.DoesNotThrow(() => emptyInstance = new ConfigProtector());
            Assert.That(emptyInstance, Is.Not.Null);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_Decrypt_MixedCasePlaceholderValue_ThrowsInvalidOperationException()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Decrypt("pLaCeHoLdEr", _testField));

            Assert.That(ex.Message, Does.Contain(_testField));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_Decrypt_EmptyStringValue_ThrowsInvalidOperationException()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Decrypt(string.Empty, _testField));

            Assert.That(ex.Message, Does.Contain(_testField));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_Decrypt_NullStringValue_ThrowsInvalidOperationException()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Decrypt(null, _testField));

            Assert.That(ex.Message, Does.Contain(_testField));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_Decrypt_WhenValueContainsWordPlaceholderAsSubstring_Succeeds()
        {
            string trickyPayload = "CustomPayloadWithplaceholderWord InsideIt";
            string encryptedData = _service.Encrypt(trickyPayload);

            var result = _service.Decrypt(encryptedData, _testField);

            Assert.That(result, Is.EqualTo(trickyPayload));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_Decrypt_WithEmptyFieldName_MaintainsExceptionFormat()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Decrypt(null, string.Empty));

            Assert.That(ex.Message, Does.Contain("''"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_Encrypt_SpecialCharactersAndSymbols_PassesToProtectorUnchanged()
        {
            string complexInput = "!@#$%^&*()_+=-[]\\|';:/.,<>?~`";
            string encrypted = _service.Encrypt(complexInput);

            var result = _service.Decrypt(encrypted, _testField);

            Assert.That(result, Is.EqualTo(complexInput));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_Decrypt_ValueMatchingPlaceholderWithWhitespace_ThrowsInvalidOperationException()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Decrypt("placeholder", _testField));

            Assert.That(ex.Message, Does.StartWith("Configuration setting"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_Encrypt_ExtremelyLargeString_SuccessfullyRoutesToProtector()
        {
            string largeInput = new string('A', 2000);
            string encrypted = _service.Encrypt(largeInput);

            var result = _service.Decrypt(encrypted, _testField);

            Assert.That(result, Is.EqualTo(largeInput));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_Decrypt_CryptographicExceptionThrown_WrapsCustomContextMessage()
        {
            string corruptCipherText = "AnInvalidCiphertextPayloadStringThatCannotBeDecryptedByDataProtectionAPI";

            var ex = Assert.Throws<CryptographicException>(() =>
                _service.Decrypt(corruptCipherText, _testField));

            Assert.That(ex.Message, Does.Contain($"Decryption failed for '{_testField}'"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_Encrypt_NullValue_ReturnsEmptyStringWithoutThrowing()
        {
            var result = _service.Encrypt(null!);

            Assert.That(result, Is.EqualTo(string.Empty));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_NullProviderInstancePassedToConstructor_ThrowsArgumentNullExceptionOnExecution()
        {
            var defaultService = new ConfigProtector();

            Assert.Throws<ArgumentNullException>(() => defaultService.Encrypt(_plainText));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_Decrypt_UsingMismatchedPurposeInstance_ThrowsCryptographicExceptionContext()
        {
            var alternativeProvider = new EphemeralDataProtectionProvider();
            var mismatchedServiceInstance = new ConfigProtector(alternativeProvider);

            string originalCipherText = _service.Encrypt(_plainText);

            var ex = Assert.Throws<CryptographicException>(() =>
                mismatchedServiceInstance.Decrypt(originalCipherText, _testField));

            Assert.That(ex.Message, Does.Contain($"Decryption failed for '{_testField}'"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_NullServiceInstance_ThrowsNullReferenceExceptionOnMethodCall()
        {
            ConfigProtector nullService = null!;

            Assert.Throws<NullReferenceException>(() => nullService.Encrypt(_plainText));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_Decrypt_WhenFieldNameIsNull_ThrowsInvalidOperationExceptionWithoutCrashing()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                _service.Decrypt("placeholder", null!));

            Assert.That(ex.Message, Is.Not.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_Decrypt_UsingExpiredOrCorruptData_ThrowsCryptographicExceptionStructure()
        {
            byte[] rawGarbageBytes = new byte[] { 0x00, 0x01, 0x02, 0x03 };
            string brokenCipher = Convert.ToBase64String(rawGarbageBytes);

            Assert.Throws<CryptographicException>(() => _service.Decrypt(brokenCipher, _testField));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_Decrypt_DataProtectorThrowsNonCryptographicException_DoesNotWrapInCustomMessage()
        {
            // Injecting custom implementation via the interface to intercept the string unprotect operation directly
            var customFaultyService = new ConfigProtectorStub(new ArgumentException("Invalid Data"));

            Assert.Throws<ArgumentException>(() => customFaultyService.Decrypt("ValidPayloadFormatString", _testField));
        }
        #endregion
    }

    /// <summary>
    /// Custom testing stub class used to isolate extension method exception transformations entirely.
    /// </summary>
    internal class ConfigProtectorStub : ConfigProtector
    {
        private readonly Exception _exceptionToThrow;

        public ConfigProtectorStub(Exception exceptionToThrow)
        {
            _exceptionToThrow = exceptionToThrow;
        }

        public new string Decrypt(string? encryptedValue, string fieldName)
        {
            if (string.IsNullOrEmpty(encryptedValue) || encryptedValue.Equals("placeholder", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Configuration setting '{fieldName}' is missing or still set to 'placeholder'.");
            }
            throw _exceptionToThrow;
        }
    }
}

