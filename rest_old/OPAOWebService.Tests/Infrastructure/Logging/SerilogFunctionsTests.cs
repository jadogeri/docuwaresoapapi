using System;
using NUnit.Framework;
using FluentAssertions;
using Serilog.Events;
using OPAOWebService.Server.Infrastructure.Logging;

namespace OPAOWebService.Tests.Infrastructure.Logging
{
    [TestFixture]
    public class SerilogFunctionsTests
    {
        #region Happy Path Tests (4)

        [Test]
        [Category("HappyPath")]
        public void ToUnixMs_ValidDateTimeOffset_ReturnsScalarValueWithTicks()
        {
            // Arrange
            var dateTimeOffset = new DateTimeOffset(2026, 4, 30, 12, 0, 0, TimeSpan.Zero);
            var inputValue = new ScalarValue(dateTimeOffset);

            // Act
            var result = SerilogFunctions.ToUnixMs(inputValue);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeOfType<ScalarValue>();
            ((ScalarValue)result!).Value.Should().Be(dateTimeOffset.Ticks);
        }

        [Test]
        [Category("HappyPath")]
        public void ToUnixMs_UnixEpochDateTimeOffset_ReturnsScalarValueWithEpochTicks()
        {
            // Arrange
            var epoch = DateTimeOffset.UnixEpoch;
            var inputValue = new ScalarValue(epoch);

            // Act
            var result = SerilogFunctions.ToUnixMs(inputValue);

            // Assert
            result.Should().NotBeNull();
            ((ScalarValue)result!).Value.Should().Be(epoch.Ticks);
        }

        [Test]
        [Category("HappyPath")]
        public void ToUnixMs_MinValueDateTimeOffset_ReturnsScalarValueWithZeroTicks()
        {
            // Arrange
            var minDate = DateTimeOffset.MinValue;
            var inputValue = new ScalarValue(minDate);

            // Act
            var result = SerilogFunctions.ToUnixMs(inputValue);

            // Assert
            result.Should().NotBeNull();
            ((ScalarValue)result!).Value.Should().Be(0L);
        }

        #endregion

        #region Edge Case Tests (4)

        [Test]
        [Category("EdgeCase")]
        public void ToUnixMs_NullInputPassed_ReturnsNull()
        {
            // Act
            var result = SerilogFunctions.ToUnixMs(null);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        [Category("EdgeCase")]
        public void ToUnixMs_ScalarValueContainingString_ReturnsNull()
        {
            // Arrange
            var inputValue = new ScalarValue("NotADateTimeOffset");

            // Act
            var result = SerilogFunctions.ToUnixMs(inputValue);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        [Category("EdgeCase")]
        public void ToUnixMs_ScalarValueContainingInteger_ReturnsNull()
        {
            // Arrange
            var inputValue = new ScalarValue(123456789);

            // Act
            var result = SerilogFunctions.ToUnixMs(inputValue);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        [Category("EdgeCase")]
        public void ToUnixMs_ScalarValueContainingNull_ReturnsNull()
        {
            // Arrange
            var inputValue = new ScalarValue(null);

            // Act
            var result = SerilogFunctions.ToUnixMs(inputValue);

            // Assert
            result.Should().BeNull();
        }

        #endregion

        #region Exception Case Tests (4)

        [Test]
        [Category("ExceptionCase")]
        public void ToUnixMs_StructureValuePassed_ReturnsNullWithoutThrowing()
        {
            // Arrange
            // Passing a structured properties object instead of a ScalarValue structure
            var inputValue = new StructureValue(new[] { new LogEventProperty("Test", new ScalarValue(1)) });

            // Act & Assert
            Assert.DoesNotThrow(() =>
            {
                var result = SerilogFunctions.ToUnixMs(inputValue);
                result.Should().BeNull();
            });
        }

        [Test]
        [Category("ExceptionCase")]
        public void ToUnixMs_DictionaryValuePassed_ReturnsNullWithoutThrowing()
        {
            // Arrange
            var inputValue = new DictionaryValue(new Dictionary<ScalarValue, LogEventPropertyValue>());

            // Act & Assert
            Assert.DoesNotThrow(() =>
            {
                var result = SerilogFunctions.ToUnixMs(inputValue);
                result.Should().BeNull();
            });
        }

        [Test]
        [Category("ExceptionCase")]
        public void ToUnixMs_SequenceValuePassed_ReturnsNullWithoutThrowing()
        {
            // Arrange
            var inputValue = new SequenceValue(new[] { new ScalarValue(1) });

            // Act & Assert
            Assert.DoesNotThrow(() =>
            {
                var result = SerilogFunctions.ToUnixMs(inputValue);
                result.Should().BeNull();
            });
        }

        #endregion
    }
}
