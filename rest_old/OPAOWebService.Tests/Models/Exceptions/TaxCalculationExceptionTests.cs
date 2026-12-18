using System;
using System.Runtime.Serialization;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Models.Exceptions
{
    [TestFixture]
    public class TaxCalculationExceptionTests
    {
        [Test]
        public void Constructor_Default_InitializesCorrectly()
        {
            // Act
            var exception = new TaxCalculationException();

            // Assert
            exception.Should().NotBeNull();
            exception.RuleName.Should().BeNull();
            exception.CalculatedValue.Should().Be(0m);
        }

        [Test]
        public void Constructor_WithMessage_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Tax calculation failed.";

            // Act
            var exception = new TaxCalculationException(expectedMessage);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.RuleName.Should().BeNull();
            exception.CalculatedValue.Should().Be(0m);
        }

        [Test]
        public void Constructor_WithDetailedParams_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Negative tax value computed.";
            string expectedRule = "NoNegativeTaxRule";
            decimal expectedValue = -150.45m;

            // Act
            var exception = new TaxCalculationException(expectedMessage, expectedRule, expectedValue);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.RuleName.Should().Be(expectedRule);
            exception.CalculatedValue.Should().Be(expectedValue);
        }

        [Test]
        public void Constructor_WithMessageAndInnerException_InitializesCorrectly()
        {
            // Arrange
            string expectedMessage = "Math evaluation error.";
            var innerException = new DivideByZeroException();

            // Act
            var exception = new TaxCalculationException(expectedMessage, innerException);

            // Assert
            exception.Message.Should().Be(expectedMessage);
            exception.InnerException.Should().BeSameAs(innerException);
        }

        [Test]
        public void Serialization_RoundTrip_PreservesCustomProperties()
        {
            // Arrange
            string expectedMessage = "Exemption exceeds maximum limit.";
            string expectedRule = "MaxExemptionCap";
            decimal expectedValue = 5000.00m;

            var originalException = new TaxCalculationException(expectedMessage, expectedRule, expectedValue);

            var converter = new FormatterConverter();
            var info = new SerializationInfo(typeof(TaxCalculationException), converter);
            var context = new StreamingContext(StreamingContextStates.All);

            // Act - Populate the SerializationInfo via GetObjectData
            originalException.GetObjectData(info, context);

            // Act - Reconstruct using the protected serialization constructor via the test subclass wrapper
            var deserializedException = new TestTaxCalculationException(info, context);

            // Assert
            deserializedException.Message.Should().Be(originalException.Message);
            deserializedException.RuleName.Should().Be(expectedRule);
            deserializedException.CalculatedValue.Should().Be(expectedValue);
        }

        /// <summary>
        /// Subclass wrapper to safely expose the protected serialization constructor for testing purposes.
        /// </summary>
        private class TestTaxCalculationException : TaxCalculationException
        {
            public TestTaxCalculationException(SerializationInfo info, StreamingContext context)
                : base(info, context)
            {
            }
        }
    }
}
