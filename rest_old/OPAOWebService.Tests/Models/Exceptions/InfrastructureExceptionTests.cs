using System;
using System.Runtime.Serialization;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class InfrastructureExceptionTests
    {
        [Test]
        public void Constructor_Default_InitializesCorrectly()
        {
            // Act
            var exception = new InfrastructureException();

            // Assert
            exception.Should().NotBeNull();
            exception.ServiceName.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessage_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Infrastructure layer failure.";

            // Act
            var exception = new InfrastructureException(expectedMessage);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.ServiceName.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessageServiceNameAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Failed to establish channel connection.";
            string expectedService = "IasWorld WCF Client";
            var innerException = new TimeoutException("The gateway communication timed out.");

            // Act
            var exception = new InfrastructureException(expectedMessage, expectedService, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.ServiceName.Should().Be(expectedService);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Constructor_WithMessageAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Network socket dropped.";
            var innerException = new System.Net.Sockets.SocketException();

            // Act
            var exception = new InfrastructureException(expectedMessage, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.InnerException.Should().BeSameAs(innerException);
            exception.ServiceName.Should().BeNull();
        }

        [Test]
        public void Serialization_RoundTrip_PreservesCustomProperties()
        {
            // Arrange
            string expectedMessage = "Endpoint host lookup failure.";
            string expectedService = "TaxLedgerAPI";
            var innerException = new InvalidOperationException("Host unreachable.");

            var originalException = new InfrastructureException(expectedMessage, expectedService, innerException);

            var converter = new FormatterConverter();
            var info = new SerializationInfo(typeof(InfrastructureException), converter);
            var context = new StreamingContext(StreamingContextStates.All);

            // Act - Populate the SerializationInfo via GetObjectData
            originalException.GetObjectData(info, context);

            // Act - Reconstruct using the protected serialization constructor via the test subclass wrapper
            var deserializedException = new TestInfrastructureException(info, context);

            // Assert
            deserializedException.Message.Should().Be(originalException.Message);
            deserializedException.ServiceName.Should().Be(expectedService);
        }

        /// <summary>
        /// Subclass wrapper to safely expose the protected serialization constructor for testing purposes.
        /// </summary>
        private class TestInfrastructureException : InfrastructureException
        {
            public TestInfrastructureException(SerializationInfo info, StreamingContext context)
                : base(info, context)
            {
            }
        }
    }
}
