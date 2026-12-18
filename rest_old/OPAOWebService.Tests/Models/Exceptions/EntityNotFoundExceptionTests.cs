using System;
using System.Runtime.Serialization;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class EntityNotFoundExceptionTests
    {
        [Test]
        public void Constructor_Default_InitializesCorrectly()
        {
            // Act
            var exception = new EntityNotFoundException();

            // Assert
            exception.Should().NotBeNull();
            exception.EntityName.Should().BeNull();
            exception.EntityKey.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessage_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Entity not found.";

            // Act
            var exception = new EntityNotFoundException(expectedMessage);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.EntityName.Should().BeNull();
            exception.EntityKey.Should().BeNull();
        }

        [Test]
        public void Constructor_WithDetailedParams_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "User record is missing.";
            string expectedEntity = "User";
            int expectedKey = 42;

            // Act
            var exception = new EntityNotFoundException(expectedMessage, expectedEntity, expectedKey);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.EntityName.Should().Be(expectedEntity);
            exception.EntityKey.Should().Be(expectedKey);
        }

        [Test]
        public void Constructor_WithMessageAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Wrapper exception message.";
            var innerException = new InvalidOperationException("Root cause.");

            // Act
            var exception = new EntityNotFoundException(expectedMessage, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Serialization_RoundTrip_PreservesCustomProperties()
        {
            // Arrange
            string expectedMessage = "Serialization test message.";
            string expectedEntity = "Order";
            string expectedKey = "ORD-999";

            var originalException = new EntityNotFoundException(expectedMessage, expectedEntity, expectedKey);

            var converter = new FormatterConverter();
            var info = new SerializationInfo(typeof(EntityNotFoundException), converter);
            var context = new StreamingContext(StreamingContextStates.All);

            // Act - Populate the SerializationInfo via GetObjectData
            originalException.GetObjectData(info, context);

            // Act - Reconstruct using the protected serialization constructor via a test-specific subclass wrapper
            var deserializedException = new TestEntityNotFoundException(info, context);

            // Assert
            deserializedException.Message.Should().Be(originalException.Message);
            deserializedException.EntityName.Should().Be(expectedEntity);
            deserializedException.EntityKey.Should().Be(expectedKey);
        }

        /// <summary>
        /// Subclass wrapper to safely expose the protected serialization constructor for testing purposes.
        /// </summary>
        private class TestEntityNotFoundException : EntityNotFoundException
        {
            public TestEntityNotFoundException(SerializationInfo info, StreamingContext context)
                : base(info, context)
            {
            }
        }
    }
}
