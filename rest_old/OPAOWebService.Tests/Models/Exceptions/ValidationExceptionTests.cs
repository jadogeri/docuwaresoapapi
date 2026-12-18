using System;
using System.Runtime.Serialization;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class ValidationExceptionTests
    {
        [Test]
        public void Constructor_Default_InitializesCorrectly()
        {
            // Act
            var exception = new ValidationException();

            // Assert
            exception.Should().NotBeNull();
            exception.FieldName.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessage_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Validation failed for the requested payload.";

            // Act
            var exception = new ValidationException(expectedMessage);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.FieldName.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessageAndFieldName_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Postal code format is invalid.";
            string expectedField = "PostalCode";

            // Act
            var exception = new ValidationException(expectedMessage, expectedField);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.FieldName.Should().Be(expectedField);
        }

        [Test]
        public void Constructor_WithMessageAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "An unexpected error occurred during rule valuation.";
            var innerException = new FormatException("Invalid numeric string representation.");

            // Act
            var exception = new ValidationException(expectedMessage, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Serialization_RoundTrip_PreservesCustomProperties()
        {
            // Arrange
            string expectedMessage = "Email address cannot be empty.";
            string expectedField = "EmailAddress";

            var originalException = new ValidationException(expectedMessage, expectedField);

            var converter = new FormatterConverter();
            var info = new SerializationInfo(typeof(ValidationException), converter);
            var context = new StreamingContext(StreamingContextStates.All);

            // Act - Populate the SerializationInfo via GetObjectData
            originalException.GetObjectData(info, context);

            // Act - Reconstruct using the protected serialization constructor via the test subclass wrapper
            var deserializedException = new TestValidationException(info, context);

            // Assert
            deserializedException.Message.Should().Be(originalException.Message);
            deserializedException.FieldName.Should().Be(expectedField);
        }

        /// <summary>
        /// Subclass wrapper to safely expose the protected serialization constructor for testing purposes.
        /// </summary>
        private class TestValidationException : ValidationException
        {
            public TestValidationException(SerializationInfo info, StreamingContext context)
                : base(info, context)
            {
            }
        }
    }
}
