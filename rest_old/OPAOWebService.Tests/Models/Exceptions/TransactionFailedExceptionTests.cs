using System;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class TransactionFailedExceptionTests
    {
        [Test]
        public void Constructor_WithMessageAndErrors_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Batch update failed.";
            string[] expectedErrors = { "Invalid tax code", "Exemption cap exceeded" };

            // Act
            var exception = new TransactionFailedException(expectedMessage, expectedErrors);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.Errors.Should().BeEquivalentTo(expectedErrors);
        }

        [Test]
        public void Constructor_WithNullErrorsArray_FallsBackToEmptyArray()
        {
            // Arrange
            string expectedMessage = "Unknown transaction failure.";

            // Act
            var exception = new TransactionFailedException(expectedMessage, null);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.Errors.Should().NotBeNull().And.BeEmpty();
        }

        [Test]
        public void Constructor_WithMessageErrorsAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Database transaction rolled back.";
            string[] expectedErrors = { "Deadlock detected" };
            var innerException = new InvalidOperationException("Connection closed by host.");

            // Act
            var exception = new TransactionFailedException(expectedMessage, expectedErrors, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.Errors.Should().BeEquivalentTo(expectedErrors);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Constructor_WithInnerExceptionAndNullErrors_FallsBackToEmptyArray()
        {
            // Arrange
            string expectedMessage = "Pipeline failed execution.";
            var innerException = new Exception("Root issue.");

            // Act
            var exception = new TransactionFailedException(expectedMessage, null, innerException);

            // Assert
            exception.Errors.Should().NotBeNull().And.BeEmpty();
        }

        [Test]
        public void FullDetails_WithPopulatedErrors_FormatsCorrectly()
        {
            // Arrange
            string message = "Payment rejected";
            string[] errors = { "Card expired", "Insufficient funds" };
            var exception = new TransactionFailedException(message, errors);
            string expectedDetails = "Payment rejected | Errors: Card expired, Insufficient funds";

            // Act
            string actualDetails = exception.FullDetails;

            // Assert
            actualDetails.Should().Be(expectedDetails);
        }

        [Test]
        public void FullDetails_WithEmptyErrors_FormatsWithEmptyString()
        {
            // Arrange
            string message = "System crash";
            var exception = new TransactionFailedException(message, Array.Empty<string>());
            string expectedDetails = "System crash | Errors: ";

            // Act
            string actualDetails = exception.FullDetails;

            // Assert
            actualDetails.Should().Be(expectedDetails);
        }
    }
}
