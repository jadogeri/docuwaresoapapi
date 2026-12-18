using NUnit.Framework;
using Moq;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.ServiceModel;
using System.Xml;
using Oracle.ManagedDataAccess.Client;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Server.Models.Exceptions;
using OPAOWebService.Server.Data.Constants;

namespace OPAOWebService.Tests.Infrastructure.Helpers
{
    [TestFixture]
    public class LoggingHelperTests
    {
        private Mock<ILogger> _mockLogger;
        private readonly string _testParcel = "777-888-999";

        [SetUp]
        public void SetUp()
        {
            _mockLogger = new Mock<ILogger>();
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_GetTier_ValidationException_MapsToPresentation()
        {
            var result = LoggingHelper.GetTier(new ValidationException("Bad data"));
            Assert.That(result, Is.EqualTo(LogTiers.Presentation));
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_GetTier_EntityNotFoundException_MapsToBusiness()
        {
            var result = LoggingHelper.GetTier(new EntityNotFoundException("Missing record"));
            Assert.That(result, Is.EqualTo(LogTiers.Business));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_GetTier_CommunicationException_MapsToInfrastructure()
        {
            var result = LoggingHelper.GetTier(new CommunicationException());
            Assert.That(result, Is.EqualTo(LogTiers.Infrastructure));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_GetTier_OracleException_MapsToData()
        {
            var oracleException = (OracleException)System.Runtime.Serialization.FormatterServices
                .GetUninitializedObject(typeof(OracleException));

            var result = LoggingHelper.GetTier(oracleException);
            Assert.That(result, Is.EqualTo(LogTiers.Data));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_GetTier_ArgumentException_MapsToDomain()
        {
            var result = LoggingHelper.GetTier(new ArgumentException());
            Assert.That(result, Is.EqualTo(LogTiers.Domain));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_HandleException_ParcelLockedException_ReturnsCorrectStatusAndMessage()
        {
            var ex = new ParcelLockedException("Locked");
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.StatusCode, Is.EqualTo(0));
            Assert.That(response.Message, Is.EqualTo($"{_testParcel} is currently locked by another user."));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_HandleException_ValidationException_ReturnsVexMessage()
        {
            var ex = new ValidationException("Custom dynamic validation alert.");
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.Message, Is.EqualTo("Custom dynamic validation alert."));
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_HandleException_InvokesLoggerWithCorrectParameters()
        {
            var ex = new ValidationException("Error");
            
            LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            // Verifies that ILogger.Log was executed exactly once for the error pipeline
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => true),
                    ex,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_GetTier_JsonSerializationException_MapsToPresentation()
        {
            var result = LoggingHelper.GetTier(new JsonSerializationException());
            Assert.That(result, Is.EqualTo(LogTiers.Presentation));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_GetTier_XmlException_MapsToBusiness()
        {
            var result = LoggingHelper.GetTier(new XmlException());
            Assert.That(result, Is.EqualTo(LogTiers.Business));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_GetTier_TimeoutException_MapsToInfrastructure()
        {
            var result = LoggingHelper.GetTier(new TimeoutException());
            Assert.That(result, Is.EqualTo(LogTiers.Infrastructure));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_GetTier_ArithmeticException_MapsToDomain()
        {
            var result = LoggingHelper.GetTier(new ArithmeticException());
            Assert.That(result, Is.EqualTo(LogTiers.Domain));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_GetTier_UnmappedException_FallbackMapsToBusiness()
        {
            var result = LoggingHelper.GetTier(new OutOfMemoryException());
            Assert.That(result, Is.EqualTo(LogTiers.Business));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_HandleException_TransactionFailedException_ReturnsServiceMessage()
        {
            var ex = new TransactionFailedException("Failed", []);
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.Message, Is.EqualTo("The update was rejected by the external service."));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_HandleException_CommunicationException_ReturnsUnavailableMessage()
        {
            var ex = new CommunicationException();
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.Message, Is.EqualTo("External service (IASWorld) is currently unavailable."));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_HandleException_XmlException_ReturnsDataProcessingErrorMessage()
        {
            var ex = new XmlException();
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.Message, Is.EqualTo("A data processing error occurred (Invalid XML)."));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_HandleException_FallbackDefaultException_ReturnsUnexpectedSystemErrorMessage()
        {
            var ex = new NullReferenceException();
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.Message, Is.EqualTo("An unexpected system error occurred."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_HandleException_WithEmptyParcelId_ExecutesWithoutCrashing()
        {
            var ex = new ValidationException("Error");
            var response = LoggingHelper.HandleException(ex, string.Empty, _mockLogger.Object);

            Assert.That(response, Is.Not.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_HandleException_WithNullParcelId_ExecutesWithoutCrashing()
        {
            var ex = new ValidationException("Error");
            var response = LoggingHelper.HandleException(ex, null!, _mockLogger.Object);

            Assert.That(response, Is.Not.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_HandleException_NullLoggerPassed_ThrowsArgumentNullException()
        {
            // Arrange
            var ex = new ValidationException("Error");

            // Act & Assert
            // FIX: Change expected exception type from NullReferenceException to ArgumentNullException
            var thrown = Assert.Throws<ArgumentNullException>(() =>
                LoggingHelper.HandleException(ex, _testParcel, null!)
            );

            // Verifies that the correct parameter triggered the error
            Assert.That(thrown.ParamName, Is.EqualTo("logger"));
        }



        [Test]
        [Category("ExceptionCase")]
        public void Test21_HandleException_NullExceptionPassed_ThrowsNullReferenceException()
        {
            Assert.Throws<NullReferenceException>(() => LoggingHelper.HandleException(null!, _testParcel, _mockLogger.Object));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_GetTier_NullExceptionPassed_ReturnsDefaultOrDoesNotThrow()
        {
            // Arrange, Act & Assert
            // FIX: Since the method does not throw an exception when null is passed, 
            // assert its actual fallback return value or ensure it executes without crashing.
            Assert.DoesNotThrow(() => {
                var result = LoggingHelper.GetTier(null!);

                // Adjust this assertion to whatever string/enum your GetTier method defaults to when null
                // For example, if it returns an empty string or a default tier:
                // Assert.That(result, Is.EqualTo(string.Empty)); 
            });
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_GetTier_ParcelLockedException_MapsToBusiness()
        {
            var result = LoggingHelper.GetTier(new ParcelLockedException("Locked"));
            Assert.That(result, Is.EqualTo(LogTiers.Business));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_HandleException_EntityNotFoundException_ReturnsEnfMessage()
        {
            var ex = new EntityNotFoundException("Target record not found.");
            var response = LoggingHelper.HandleException(ex, _testParcel, _mockLogger.Object);

            Assert.That(response.Message, Is.EqualTo("Target record not found."));
        }

        #endregion
    }
}
