using System;
using System.Runtime.Serialization;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class TransactionNotFoundExceptionTests
    {
        [Test]
        public void Constructor_Default_InitializesCorrectly()
        {
            // Act
            var exception = new TransactionNotFoundException();

            // Assert
            exception.Should().NotBeNull();
            exception.Parid.Should().BeNull();
            exception.Taxyr.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessage_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Transaction record missing.";

            // Act
            var exception = new TransactionNotFoundException(expectedMessage);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.Parid.Should().BeNull();
            exception.Taxyr.Should().BeNull();
        }

        [Test]
        public void Constructor_WithDetailedParams_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "No tax transaction history found.";
            string expectedParcelId = "PRCL-77582";
            string expectedTaxYear = "2026";

            // Act
            var exception = new TransactionNotFoundException(expectedMessage, expectedParcelId, expectedTaxYear);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.Parid.Should().Be(expectedParcelId);
            exception.Taxyr.Should().Be(expectedTaxYear);
        }

        [Test]
        public void Constructor_WithMessageAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Query pipeline execution failed.";
            var innerException = new InvalidOperationException("Sequence contains no elements.");

            // Act
            var exception = new TransactionNotFoundException(expectedMessage, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Serialization_RoundTrip_PreservesCustomProperties()
        {
            // Arrange
            string expectedMessage = "Target fiscal ledger missing.";
            string expectedParcelId = "PRCL-99011";
            string expectedTaxYear = "2025";

            var originalException = new TransactionNotFoundException(expectedMessage, expectedParcelId, expectedTaxYear);

            var converter = new FormatterConverter();
            var info = new SerializationInfo(typeof(TransactionNotFoundException), converter);
            var context = new StreamingContext(StreamingContextStates.All);

            // Act - Populate the SerializationInfo via GetObjectData
            originalException.GetObjectData(info, context);

            // Act - Reconstruct using the protected serialization constructor via the test subclass wrapper
            var deserializedException = new TestTransactionNotFoundException(info, context);

            // Assert
            deserializedException.Message.Should().Be(originalException.Message);
            deserializedException.Parid.Should().Be(expectedParcelId);
            deserializedException.Taxyr.Should().Be(expectedTaxYear);
        }

        /// <summary>
        /// Subclass wrapper to safely expose the protected serialization constructor for testing purposes.
        /// </summary>
        private class TestTransactionNotFoundException : TransactionNotFoundException
        {
            public TestTransactionNotFoundException(SerializationInfo info, StreamingContext context)
                : base(info, context)
            {
            }
        }
    }
}
