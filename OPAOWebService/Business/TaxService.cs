using Moq;
using NUnit.Framework;
using OPAOWebService.Business;
using OPAOWebService.Business.Interfaces;
using OPAOWebService.Data.Constants;
using OPAOWebService.Data.Repositories.Interfaces;
using OPAOWebService.DTO.Requests;
using OPAOWebService.Infrastructure.Proxy.Interfaces;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Models.Entities;
using OPAOWebService.Models.Exceptions;
using System;
using System.ComponentModel;
using System.Reflection;
using System.Xml.Linq;

namespace OPAOWebService.Tests.Business
{
    [TestFixture]
    public class TaxServiceTests
    {
        private Mock<ITaxRepository> _taxRepositoryMock;
        private Mock<ITransactionManager> _transactionManagerMock;

        [SetUp]
        public void SetUp()
        {
            _taxRepositoryMock = new Mock<ITaxRepository>(MockBehavior.Strict);
            _transactionManagerMock = new Mock<ITransactionManager>(MockBehavior.Strict);
        }

        private TaxService CreateSut()
        {
            return new TaxService(
                _taxRepositoryMock.Object,
                _transactionManagerMock.Object
            );
        }

        /// <summary>
        /// Instantiates the actual production default constructor, then uses Reflection
        /// to swap out private dependencies with in-memory mocks safely.
        /// </summary>
        private TaxService CreateInterceptedDefaultSut()
        {
            TaxService defaultSut = new TaxService();

            Type sutType = typeof(TaxService);
            BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.NonPublic;

            FieldInfo taxRepoField = sutType.GetField("taxRepository", bindingFlags);
            FieldInfo txManagerField = sutType.GetField("transactionManager", bindingFlags);

            taxRepoField.SetValue(defaultSut, _taxRepositoryMock.Object);
            txManagerField.SetValue(defaultSut, _transactionManagerMock.Object);

            return defaultSut;
        }

        private CamaResTransactionRequest CreateValidRequestPayload()
        {
            return new CamaResTransactionRequest
            {
                ParcelId = "5641-CHRISTIANLN",
                ReasonCode = "REV",
                Notes = "Valid assessment structural correction notes.",
                ManualCode = "M05",
                RevisedLand = 60000,
                RevisedBldg = 140000,
                RevisedTot = 200000,
                EmailAddress = "TAXPAYER@EXAMPLE.COM"
            };
        }

        private static (XElement InfoNode, XElement PropertyNode) CreateSampleXmlNodes(
            string landUseCode = "100",
            string email = "OLD@EXAMPLE.COM")
        {
            var infoNode = new XElement("INFO",
                new XElement("PARID", "5641-CHRISTIANLN"),
                new XElement("LOCKED", "N")
            );

            var propertyNode = new XElement("PROPERTY",
                new XElement("LUC", landUseCode),
                new XElement("APPR", new XAttribute("IASW_ID", "APPR-101")),
                new XElement("ASMT", new XAttribute("IASW_ID", "ASMT-202")),
                new XElement("NOTE",
                    new XAttribute("IASW_ID", "NOTE-303"),
                    new XElement("CMTNO", "1")
                ),
                new XElement("OWN",
                    new XAttribute("IASW_ID", "OWN-404"),
                    new XElement("EMAIL", email)
                )
            );

            return (infoNode, propertyNode);
        }

        #region Happy Path Tests

        [Test]
        [Category("HappyPath")]
        public void Test0_DefaultConstructor_CanBeInitializedAndExecutedSafely_WhenInterceptedInMemory()
        {
            // Act
            TaxService sut = CreateInterceptedDefaultSut();

            // Assert
            Assert.That(sut, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test1_UpdateRealPropertyValuation_ExecutesFullPipelineAndReturnsSuccess_WithStandardLandUseCode()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            var xmlNodes = CreateSampleXmlNodes(landUseCode: "100");
            const string validatedXml = "<TRANSACTION><PARID>5641-CHRISTIANLN</PARID></TRANSACTION>";

            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);
            _taxRepositoryMock.Setup(r => r.IsValidParcelId(request.ParcelId, 2028)).Returns(true);
            _transactionManagerMock.Setup(m => m.Fetch(request.ParcelId, 2028, TransactionNames.CAMA_RES)).Returns(xmlNodes);
            _transactionManagerMock.Setup(m => m.VerifyUnlocked(It.IsAny<Information>()));
            _transactionManagerMock.Setup(m => m.Validate(It.Is<Transaction>(t =>
                t.ParcelId == request.ParcelId &&
                t.TaxYear == 2028
            ))).Returns(validatedXml);
            _transactionManagerMock.Setup(m => m.Submit(It.IsAny<Transaction>(), validatedXml));

            var sut = CreateSut();

            // Act
            int result = sut.UpdateRealPropertyValuation(request);

            // Assert
            Assert.That(result, Is.EqualTo(TransactionStatusCodes.SUCCESS));
            _taxRepositoryMock.VerifyAll();
            _transactionManagerMock.VerifyAll();
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_UpdateRealPropertyValuation_SetsRevReasToCMX_WhenLandUseCodeIs488()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            var xmlNodes = CreateSampleXmlNodes(landUseCode: "488");
            const string validatedXml = "<TRANSACTION><REVREAS>CMX</REVREAS></TRANSACTION>";

            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);
            _taxRepositoryMock.Setup(r => r.IsValidParcelId(request.ParcelId, 2028)).Returns(true);
            _transactionManagerMock.Setup(m => m.Fetch(request.ParcelId, 2028, TransactionNames.CAMA_RES)).Returns(xmlNodes);
            _transactionManagerMock.Setup(m => m.VerifyUnlocked(It.IsAny<Information>()));
            _transactionManagerMock.Setup(m => m.Validate(It.Is<Transaction>(t =>
                t.ToXElement().ToString().Contains("CMX")
            ))).Returns(validatedXml);
            _transactionManagerMock.Setup(m => m.Submit(It.IsAny<Transaction>(), validatedXml));

            var sut = CreateSut();

            // Act
            int result = sut.UpdateRealPropertyValuation(request);

            // Assert
            Assert.That(result, Is.EqualTo(TransactionStatusCodes.SUCCESS));
            _transactionManagerMock.VerifyAll();
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_UpdateRealPropertyValuation_Succeeds_WhenEmailAddressIsNullOrInvalid()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            request.EmailAddress = "not-a-valid-email";
            var xmlNodes = CreateSampleXmlNodes(landUseCode: "100");
            const string validatedXml = "<TRANSACTION />";

            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);
            _taxRepositoryMock.Setup(r => r.IsValidParcelId(request.ParcelId, 2028)).Returns(true);
            _transactionManagerMock.Setup(m => m.Fetch(request.ParcelId, 2028, TransactionNames.CAMA_RES)).Returns(xmlNodes);
            _transactionManagerMock.Setup(m => m.VerifyUnlocked(It.IsAny<Information>()));
            _transactionManagerMock.Setup(m => m.Validate(It.IsAny<Transaction>())).Returns(validatedXml);
            _transactionManagerMock.Setup(m => m.Submit(It.IsAny<Transaction>(), validatedXml));

            var sut = CreateSut();

            // Act
            int result = sut.UpdateRealPropertyValuation(request);

            // Assert
            Assert.That(result, Is.EqualTo(TransactionStatusCodes.SUCCESS));
            _transactionManagerMock.VerifyAll();
        }

        #endregion

        #region Validation & Exception Tests

        [Test]
        [Category("Validation")]
        public void Test4_UpdateRealPropertyValuation_ThrowsValidationException_WhenTaxYearIsInvalid()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(1900);

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<ValidationException>(() => sut.UpdateRealPropertyValuation(request));
            _taxRepositoryMock.Verify(r => r.IsValidParcelId(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            _transactionManagerMock.VerifyNoOtherCalls();
        }

        [Test]
        [Category("Validation")]
        public void Test5_UpdateRealPropertyValuation_ThrowsValidationException_WhenAppraisedTotalDoesNotEqualLandPlusBuilding()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            request.RevisedLand = 50000;
            request.RevisedBldg = 100000;
            request.RevisedTot = 999999; // Mismatch

            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<ValidationException>(() => sut.UpdateRealPropertyValuation(request));
            _transactionManagerMock.VerifyNoOtherCalls();
        }

        [Test]
        [Category("Exceptions")]
        public void Test6_UpdateRealPropertyValuation_ThrowsEntityNotFoundException_WhenParcelIdDoesNotExist()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);
            _taxRepositoryMock.Setup(r => r.IsValidParcelId(request.ParcelId, 2028)).Returns(false);

            var sut = CreateSut();

            // Act & Assert
            var ex = Assert.Throws<EntityNotFoundException>(() => sut.UpdateRealPropertyValuation(request));
            Assert.That(ex.EntityKey, Is.EqualTo(request.ParcelId));

            _transactionManagerMock.VerifyNoOtherCalls();
        }

        [Test]
        [Category("Exceptions")]
        public void Test7_UpdateRealPropertyValuation_PropagatesParcelLockedException_AndSkipsValidateAndSubmit()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            var xmlNodes = CreateSampleXmlNodes();
            var lockedInfo = new Information(xmlNodes.InfoNode);

            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);
            _taxRepositoryMock.Setup(r => r.IsValidParcelId(request.ParcelId, 2028)).Returns(true);
            _transactionManagerMock.Setup(m => m.Fetch(request.ParcelId, 2028, TransactionNames.CAMA_RES)).Returns(xmlNodes);
            _transactionManagerMock
                .Setup(m => m.VerifyUnlocked(It.IsAny<Information>()))
                .Throws(new ParcelLockedException(lockedInfo, nameof(TaxService)));

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<ParcelLockedException>(() => sut.UpdateRealPropertyValuation(request));
            _transactionManagerMock.Verify(m => m.Validate(It.IsAny<Transaction>()), Times.Never);
            _transactionManagerMock.Verify(m => m.Submit(It.IsAny<Transaction>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        [Category("Exceptions")]
        public void Test8_UpdateRealPropertyValuation_PropagatesTransactionFailedException_AndSkipsSubmitWhenValidateFails()
        {
            // Arrange
            var request = CreateValidRequestPayload();
            var xmlNodes = CreateSampleXmlNodes();

            _taxRepositoryMock.Setup(r => r.GetCurrentTaxYear()).Returns(2028);
            _taxRepositoryMock.Setup(r => r.IsValidParcelId(request.ParcelId, 2028)).Returns(true);
            _transactionManagerMock.Setup(m => m.Fetch(request.ParcelId, 2028, TransactionNames.CAMA_RES)).Returns(xmlNodes);
            _transactionManagerMock.Setup(m => m.VerifyUnlocked(It.IsAny<Information>()));
            _transactionManagerMock
                .Setup(m => m.Validate(It.IsAny<Transaction>()))
                .Throws(new TransactionFailedException("Validation failed", new[] { "Invalid field value" }));

            var sut = CreateSut();

            // Act & Assert
            Assert.Throws<TransactionFailedException>(() => sut.UpdateRealPropertyValuation(request));
            _transactionManagerMock.Verify(m => m.Submit(It.IsAny<Transaction>(), It.IsAny<string>()), Times.Never);
        }

        #endregion
    }
}
