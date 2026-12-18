using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Utils;

namespace OPAOWebService.Tests.Utils
{
    [TestFixture]
    public class SubmitModeUtilTests
    {
        [TestCase("COMMIT", IasworldTransactionService.TransactionSubmitMode.Commit)]
        [TestCase("validate", IasworldTransactionService.TransactionSubmitMode.Validate)]
        [TestCase("  FORCECOMMIT  ", IasworldTransactionService.TransactionSubmitMode.ForceCommit)]
        [TestCase("SAVE", IasworldTransactionService.TransactionSubmitMode.Save)]
        public void GetMode_WithRecognizedStringInputs_ReturnsExpectedEnum(string inputMode, IasworldTransactionService.TransactionSubmitMode expectedEnum)
        {
            // Act
            var result = SubmitModeUtil.GetMode(inputMode);

            // Assert
            result.Should().Be(expectedEnum);
        }

        [TestCase("none")]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("UNKNOWN_MODE")]
        public void GetMode_WithNullEmptyOrInvalidStrings_DefaultsToSaveEnum(string inputMode)
        {
            // Act
            var result = SubmitModeUtil.GetMode(inputMode);

            // Assert
            result.Should().Be(IasworldTransactionService.TransactionSubmitMode.Save);
        }

        [TestCase(IasworldTransactionService.TransactionSubmitMode.Commit, "Commit")]
        [TestCase(IasworldTransactionService.TransactionSubmitMode.Validate, "Validate Only")]
        [TestCase(IasworldTransactionService.TransactionSubmitMode.ForceCommit, "Force Commit")]
        [TestCase(IasworldTransactionService.TransactionSubmitMode.Save, "Save")]
        public void GetSubmitText_WithValidEnumValues_ReturnsFriendlyFormattedString(IasworldTransactionService.TransactionSubmitMode inputEnum, string expectedText)
        {
            // Act
            var result = SubmitModeUtil.GetSubmitText(inputEnum);

            // Assert
            result.Should().Be(expectedText);
        }

        [Test]
        public void GetSubmitText_WithUndefinedEnumCast_DefaultsToSaveText()
        {
            // Arrange
            var invalidEnum = (IasworldTransactionService.TransactionSubmitMode)999;

            // Act
            var result = SubmitModeUtil.GetSubmitText(invalidEnum);

            // Assert
            result.Should().Be("Save");
        }
    }
}
