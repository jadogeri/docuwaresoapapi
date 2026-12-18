using NUnit.Framework;
using Moq;
using System;
using Microsoft.Extensions.Configuration;
using IasworldTransactionService;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;

namespace OPAOWebService.Tests.Factories
{
    [TestFixture]
    public class TransactionGetRequestFactoryTests
    {
        private Mock<IConfiguration> _mockConfig;
        private Mock<IConfigProtector> _mockProtector;
        private string _stubTransName;
        private string _stubJur;

        [SetUp]
        public void SetUp()
        {
            _mockConfig = new Mock<IConfiguration>();
            _mockProtector = new Mock<IConfigProtector>();

            _stubTransName = "GetPropertyTransaction";
            _stubJur = "9";

            _mockConfig.Setup(c => c["IAS_TRANS_NAME"]).Returns("EncryptedTransToken");
            _mockConfig.Setup(c => c["IAS_JUR"]).Returns("EncryptedJurToken");

            _mockProtector.Setup(p => p.Decrypt("EncryptedTransToken", "IAS_TRANS_NAME")).Returns(_stubTransName);
            _mockProtector.Setup(p => p.Decrypt("EncryptedJurToken", "IAS_JUR")).Returns(_stubJur);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_Create_ReturnsNonNullRequestObject()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P12345", 2026);

            Assert.That(result, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_Create_MapsParcelIdToSubjectId()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("PARCEL-789", 2026);

            Assert.That(result.SubjectId, Is.EqualTo("PARCEL-789"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_Create_MapsTaxYearCorrectly()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2024);

            Assert.That(result.TaxYear, Is.EqualTo(2024));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_Create_MapsDecryptedTransactionName()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.That(result.TransactionName, Is.EqualTo(_stubTransName));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_Create_MapsDecryptedJurisdiction()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.That(result.Jurisdiction, Is.EqualTo(_stubJur));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_Create_SetsIncludeDeactivatedRecordsToTrue()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.That(result.IncludeDeactivatedRecords, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_Create_SetsIncludeHistoryRecordsToFalse()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.That(result.IncludeHistoryRecords, Is.False);
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_Create_ImplementsITransactionGetRequestFactoryInterface()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            Assert.That(factory, Is.InstanceOf<ITransactionGetRequestFactory>());
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_Create_HandlesSpecialCharactersInParcelId()
        {
            string specialParcelId = "PARID-#@$123!!_";
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create(specialParcelId, 2026);

            Assert.That(result.SubjectId, Is.EqualTo(specialParcelId));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_Create_HandlesZeroTaxYear()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 0);

            Assert.That(result.TaxYear, Is.EqualTo(0));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_Create_HandlesNegativeTaxYear()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", -500);

            Assert.That(result.TaxYear, Is.EqualTo(-500));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_Create_HandlesMaxValueTaxYear()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", int.MaxValue);

            Assert.That(result.TaxYear, Is.EqualTo(int.MaxValue));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_Create_ExtractsConfigurationKeysSafely()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            factory.Create("P123", 2026);

            _mockConfig.Verify(c => c["IAS_TRANS_NAME"], Times.Once);
            _mockConfig.Verify(c => c["IAS_JUR"], Times.Once);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_Create_HandlesLongStringValuesFromProtector()
        {
            string ultraLongName = new string('A', 1000);
            _mockProtector.Setup(p => p.Decrypt("EncryptedTransToken", "IAS_TRANS_NAME")).Returns(ultraLongName);

            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.That(result.TransactionName.Length, Is.EqualTo(1000));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_Create_CanBeCalledMultipleTimesSequentially()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);

            var req1 = factory.Create("P1", 2026);
            var req2 = factory.Create("P2", 2027);

            Assert.That(req1, Is.Not.SameAs(req2));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_EmptyConstructor_InstantiatesSuccessfully()
        {
            var factory = new TransactionGetRequestFactory();
            Assert.That(factory, Is.Not.Null);
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        [TestCase("  ")]
        [TestCase("")]
        [TestCase("   ")]
        public void Test17_Create_ThrowsArgumentExceptionWhenParcelIdIsInvalid(string invalidParcelId)
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<ArgumentException>(() => factory.Create(invalidParcelId, 2026));
            Assert.That(ex.ParamName, Is.EqualTo("parcelId"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_Create_PropagatesConfigExceptionsDirectly()
        {
            _mockConfig.Setup(c => c["IAS_TRANS_NAME"]).Throws(new InvalidOperationException("Appsettings read crash"));

            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);

            Assert.Throws<InvalidOperationException>(() => factory.Create("P123", 2026));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_Create_PropagatesProtectorDecryptionExceptions()
        {
            _mockProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>()))
                           .Throws(new System.Security.Cryptography.CryptographicException("Invalid padding"));

            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);

            Assert.Throws<System.Security.Cryptography.CryptographicException>(() => factory.Create("P123", 2026));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_Create_NullFactoryInstanceThrowsNullReferenceException()
        {
            TransactionGetRequestFactory factory = null;
            Assert.Throws<NullReferenceException>(() => factory.Create("P123", 2026));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_Create_ThrowsNullReferenceExceptionIfDependenciesAreMissing()
        {
            // Instantiating via parameterless constructor forces dependencies to be null
            var factory = new TransactionGetRequestFactory();
            Assert.Throws<NullReferenceException>(() => factory.Create("P123", 2026));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_Create_HandlesNullValuesReturnedByConfigurationProvider()
        {
            _mockConfig.Setup(c => c["IAS_JUR"]).Returns((string)null);
            _mockProtector.Setup(p => p.Decrypt(null, "IAS_JUR")).Returns((string)null);

            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.That(result.Jurisdiction, Is.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_Create_DoesNotThrowWhenInspectingReturnedProperties()
        {
            var factory = new TransactionGetRequestFactory(_mockConfig.Object, _mockProtector.Object);
            var result = factory.Create("P123", 2026);

            Assert.Multiple(() =>
            {
                Assert.DoesNotThrow(() => _ = result.TransactionName);
                Assert.DoesNotThrow(() => _ = result.Jurisdiction);
            });
        }


        #endregion
    }
}
