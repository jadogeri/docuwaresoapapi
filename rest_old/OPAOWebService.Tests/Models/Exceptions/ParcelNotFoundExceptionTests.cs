using System;
using System.Runtime.Serialization;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;
using OPAOWebService.Server.Models.DTOs;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class ParcelLockedExceptionTests
    {
        [Test]
        public void Constructor_Default_InitializesCorrectly()
        {
            // Act
            var exception = new ParcelLockedException();

            // Assert
            exception.Should().NotBeNull();
            exception.LockedInformation.Should().BeNull();
            exception.FileName.Should().BeNull();
        }

        [Test]
        public void Constructor_WithMessage_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Parcel is locked.";

            // Act
            var exception = new ParcelLockedException(expectedMessage);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.LockedInformation.Should().BeNull();
            exception.FileName.Should().BeNull();
        }

        [Test]
        public void Constructor_WithInformationAndFileName_InitializesCorrectly()
        {
            // Arrange
            var info = new Information { Message = "Locked by User Admin" };
            string expectedFile = "Parcel_123.xml";

            // Act
            var exception = new ParcelLockedException(info, expectedFile);

            // Assert
            exception.Message.Should().Be("Locked by User Admin");
            exception.LockedInformation.Should().BeSameAs(info);
            exception.FileName.Should().Be(expectedFile);
        }

        [Test]
        public void Constructor_WithNullInformation_UsesDefaultFallbackMessage()
        {
            // Arrange
            string expectedFile = "Parcel_999.xml";

            // Act
            var exception = new ParcelLockedException(null, expectedFile);

            // Assert
            exception.Message.Should().Be("Record is locked.");
            exception.LockedInformation.Should().BeNull();
            exception.FileName.Should().Be(expectedFile);
        }

        [Test]
        public void Constructor_WithInformationHavingNullMessage_UsesDefaultFallbackMessage()
        {
            // Arrange
            var info = new Information { Message = null };
            string expectedFile = "Parcel_456.xml";

            // Act
            var exception = new ParcelLockedException(info, expectedFile);

            // Assert
            exception.Message.Should().Be("Record is locked.");
            exception.LockedInformation.Should().BeSameAs(info);
        }

        [Test]
        public void Constructor_WithMessageAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Wrapper message.";
            var innerException = new TimeoutException("Database timeout.");

            // Act
            var exception = new ParcelLockedException(expectedMessage, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Serialization_RoundTrip_PreservesCustomProperties()
        {
            // Arrange
            var info = new Information { Message = "Locked by Thread 4" };
            string expectedFile = "LockData.bin";

            var originalException = new ParcelLockedException(info, expectedFile);

            var converter = new FormatterConverter();
            var serializationInfo = new SerializationInfo(typeof(ParcelLockedException), converter);
            var context = new StreamingContext(StreamingContextStates.All);

            // Act - Populate serialization stream
            originalException.GetObjectData(serializationInfo, context);

            // Act - Reconstruct using the protected serialization constructor
            var deserializedException = new TestParcelLockedException(serializationInfo, context);

            // Assert
            deserializedException.Message.Should().Be(originalException.Message);
            deserializedException.FileName.Should().Be(expectedFile);
            deserializedException.LockedInformation.Should().NotBeNull();
            deserializedException.LockedInformation.Message.Should().Be("Locked by Thread 4");
        }

        /// <summary>
        /// Subclass wrapper to safely expose the protected serialization constructor for testing purposes.
        /// </summary>
        private class TestParcelLockedException : ParcelLockedException
        {
            public TestParcelLockedException(SerializationInfo information, StreamingContext context)
                : base(information, context)
            {
            }
        }
    }
}
