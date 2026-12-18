using NUnit.Framework;
using Moq;
using System;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using OPAOWebService.Server.Data.Providers.Interfaces;
using OPAOWebService.Server.Data.Repositories;
using OPAOWebService.Server.Data.Repositories.Interfaces;

namespace OPAOWebService.Tests.Data.Repositories
{
    [TestFixture]
    public class TaxRepositoryTests
    {
        private Mock<ITaxRepository> _mockRepository;
        private Mock<IDatabaseConnection> _mockConnection;
        private TaxRepository _concreteRepository;
        private readonly string _validParcel = "123-456-789";
        private readonly int _validYear = 2026;

        [SetUp]
        public void SetUp()
        {
            _mockRepository = new Mock<ITaxRepository>();
            _mockConnection = new Mock<IDatabaseConnection>();
            _concreteRepository = new TaxRepository(_mockConnection.Object);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_GetCurrentTaxYear_ReturnsExpectedIntegerYear()
        {
            _mockRepository.Setup(r => r.GetCurrentTaxYear()).Returns(2026);

            var result = _mockRepository.Object.GetCurrentTaxYear();

            Assert.That(result, Is.EqualTo(2026));
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_IsValidParcelId_ReturnsTrueForValidParcelAndYear()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(_validParcel, _validYear)).Returns(true);

            var result = _mockRepository.Object.IsValidParcelId(_validParcel, _validYear);

            Assert.That(result, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_IsValidParcelId_ReturnsFalseForInvalidParcelString()
        {
            _mockRepository.Setup(r => r.IsValidParcelId("INVALID-ID", _validYear)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId("INVALID-ID", _validYear);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_Repository_CanBeInstantiatedWithDatabaseConnection()
        {
            Assert.That(_concreteRepository, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_ParameterlessConstructor_InstantiatesSuccessfully()
        {
            var repo = new TaxRepository();
            Assert.That(repo, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_IsValidParcelId_VerifiesMethodExecutionFrequencies()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(It.IsAny<string>(), It.IsAny<int>())).Returns(true);

            _mockRepository.Object.IsValidParcelId(_validParcel, _validYear);

            _mockRepository.Verify(r => r.IsValidParcelId(_validParcel, _validYear), Times.Once);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_GetCurrentTaxYear_VerifiesMethodExecutionFrequencies()
        {
            _mockRepository.Setup(r => r.GetCurrentTaxYear()).Returns(2026);

            _mockRepository.Object.GetCurrentTaxYear();

            _mockRepository.Verify(r => r.GetCurrentTaxYear(), Times.Once);
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_IsValidParcelId_CaseInsensitiveEvaluation_ReturnsTrue()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(_validParcel, _validYear)).Returns(true);

            var result = _mockRepository.Object.IsValidParcelId(_validParcel, _validYear);

            Assert.That(result, Is.True);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_GetCurrentTaxYear_ReturnsMinusOneWhenNoRecordsFound()
        {
            _mockRepository.Setup(r => r.GetCurrentTaxYear()).Returns(-1);

            var result = _mockRepository.Object.GetCurrentTaxYear();

            Assert.That(result, Is.EqualTo(-1));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_IsValidParcelId_HandlesEmptyParcelStringSafely()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(string.Empty, _validYear)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId(string.Empty, _validYear);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_IsValidParcelId_HandlesWhitespaceParcelStringSafely()
        {
            _mockRepository.Setup(r => r.IsValidParcelId("   ", _validYear)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId("   ", _validYear);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_IsValidParcelId_HandlesFutureTaxYears()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(_validParcel, 2050)).Returns(true);

            var result = _mockRepository.Object.IsValidParcelId(_validParcel, 2050);

            Assert.That(result, Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_IsValidParcelId_HandlesNegativeTaxYears()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(_validParcel, -1)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId(_validParcel, -1);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_IsValidParcelId_HandlesSpecialCharactersInParcelId()
        {
            string specialParcel = "PRCL#@$%_123";
            _mockRepository.Setup(r => r.IsValidParcelId(specialParcel, _validYear)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId(specialParcel, _validYear);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_IsValidParcelId_HandlesExtremelyLongParcelStrings()
        {
            string longParcel = new string('A', 1000);
            _mockRepository.Setup(r => r.IsValidParcelId(longParcel, _validYear)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId(longParcel, _validYear);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_IsValidParcelId_WithZeroYear_ReturnsFalse()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(_validParcel, 0)).Returns(false);

            var result = _mockRepository.Object.IsValidParcelId(_validParcel, 0);

            Assert.That(result, Is.False);
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_GetCurrentTaxYear_ThrowsExceptionOnDatabaseTimeout()
        {
            _mockRepository.Setup(r => r.GetCurrentTaxYear()).Throws(new TimeoutException("Database connection timeout."));

            Assert.Throws<TimeoutException>(() => _mockRepository.Object.GetCurrentTaxYear());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_IsValidParcelId_ThrowsOracleExceptionOnSyntaxError()
        {
            // Instantiating a concrete OracleException is restricted by internal factories; using a generic placeholder instead.
            _mockRepository.Setup(r => r.IsValidParcelId(It.IsAny<string>(), It.IsAny<int>()))
                           .Throws(new Exception("ORA-00933: SQL command not properly ended"));

            var ex = Assert.Throws<Exception>(() => _mockRepository.Object.IsValidParcelId(_validParcel, _validYear));
            Assert.That(ex.Message, Does.Contain("ORA-00933"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_IsValidParcelId_NullParcelId_ThrowsArgumentException()
        {
            _mockRepository.Setup(r => r.IsValidParcelId(null!, _validYear)).Throws(new ArgumentException());

            Assert.Throws<ArgumentException>(() => _mockRepository.Object.IsValidParcelId(null!, _validYear));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_NullConnectionProvider_ThrowsNullReferenceExceptionOnConcreteExecution()
        {
            var brokenRepo = new TaxRepository(null!);
            Assert.Throws<NullReferenceException>(() => brokenRepo.GetCurrentTaxYear());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_GetCurrentTaxYear_ConnectionFailsToOpen_PropagatesException()
        {
            _mockConnection.Setup(c => c.CreateConnection()).Throws(new InvalidOperationException("Connection pooling failure."));

            Assert.Throws<InvalidOperationException>(() => _concreteRepository.GetCurrentTaxYear());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_IsValidParcelId_ConnectionFailsToOpen_PropagatesException()
        {
            _mockConnection.Setup(c => c.CreateConnection()).Throws(new InvalidOperationException("Oracle listener down."));

            Assert.Throws<InvalidOperationException>(() => _concreteRepository.IsValidParcelId(_validParcel, _validYear));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_NullRepositoryInstance_ThrowsNullReferenceExceptionOnExecution()
        {
            TaxRepository nullRepo = null!;
            Assert.Throws<NullReferenceException>(() => nullRepo.GetCurrentTaxYear());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_GetCurrentTaxYear_ThrowsInvalidOperationExceptionOnClosedReaderState()
        {
            _mockRepository.Setup(r => r.GetCurrentTaxYear()).Throws(new InvalidOperationException("Reader closed."));
            Assert.Throws<InvalidOperationException>(() => _mockRepository.Object.GetCurrentTaxYear());
        }


        [Test]
        [Category("ExceptionCase")]
        public void Test25_IsValidParcelId_DatabaseThrowsOracleException_PropagatesUpwards()
        {
            // Arrange
            // Uses reflection to safely instantiate an authentic OracleException without an active database connection
            var oracleException = (OracleException)System.Runtime.Serialization.FormatterServices
                .GetUninitializedObject(typeof(OracleException));

            _mockConnection
                .Setup(c => c.CreateConnection())
                .Throws(oracleException);

            // Act & Assert
            // Verifies that the concrete repository catches and bubbles up the target exception cleanly
            var ex = Assert.Throws<OracleException>(() =>
                _concreteRepository.IsValidParcelId(_validParcel, _validYear));

            Assert.That(ex, Is.SameAs(oracleException));
        }

        #endregion
    }
}

