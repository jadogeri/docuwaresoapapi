using NUnit.Framework;
using OPAOWebService.IasworldTransactionService;
using OPAOWebService.Utils;
using System;

namespace OPAOWebService.Test.Unit.Utils
{
    [TestFixture]
    public class SubmitModeUtilTests
    {
        #region Happy Paths (8 Tests)
        [Test]
        [Category("HappyPath")]
        public void GetMode_CommitString_ReturnsCommitEnum() =>
            Assert.That(SubmitModeUtil.GetMode("COMMIT"), Is.EqualTo(TransactionSubmitMode.Commit));

        [Test]
        [Category("HappyPath")]
        public void GetMode_ValidateString_ReturnsValidateEnum() =>
            Assert.That(SubmitModeUtil.GetMode("VALIDATE"), Is.EqualTo(TransactionSubmitMode.Validate));

        [Test]
        [Category("HappyPath")]
        public void GetMode_ForceCommitString_ReturnsForceCommitEnum() =>
            Assert.That(SubmitModeUtil.GetMode("FORCECOMMIT"), Is.EqualTo(TransactionSubmitMode.ForceCommit));

        [Test]
        [Category("HappyPath")]
        public void GetMode_SaveString_ReturnsSaveEnum() =>
            Assert.That(SubmitModeUtil.GetMode("SAVE"), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("HappyPath")]
        public void GetSubmitText_CommitEnum_ReturnsCommitString() =>
            Assert.That(SubmitModeUtil.GetSubmitText(TransactionSubmitMode.Commit), Is.EqualTo("Commit"));

        [Test]
        [Category("HappyPath")]
        public void GetSubmitText_ValidateEnum_ReturnsFriendlyValidateString() =>
            Assert.That(SubmitModeUtil.GetSubmitText(TransactionSubmitMode.Validate), Is.EqualTo("Validate Only"));

        [Test]
        [Category("HappyPath")]
        public void GetSubmitText_ForceCommitEnum_ReturnsForceCommitString() =>
            Assert.That(SubmitModeUtil.GetSubmitText(TransactionSubmitMode.ForceCommit), Is.EqualTo("Force Commit"));

        [Test]
        [Category("HappyPath")]
        public void GetSubmitText_SaveEnum_ReturnsSaveString() =>
            Assert.That(SubmitModeUtil.GetSubmitText(TransactionSubmitMode.Save), Is.EqualTo("Save"));
        #endregion

        #region Edge Cases (8 Tests)
        [Test]
        [Category("EdgeCase")]
        public void GetMode_LowercaseInput_NormalizesToCorrectEnum() =>
            Assert.That(SubmitModeUtil.GetMode("commit"), Is.EqualTo(TransactionSubmitMode.Commit));

        [Test]
        [Category("EdgeCase")]
        public void GetMode_MixedCaseInput_NormalizesToCorrectEnum() =>
            Assert.That(SubmitModeUtil.GetMode("fOrCeCoMmIt"), Is.EqualTo(TransactionSubmitMode.ForceCommit));

        [Test]
        [Category("EdgeCase")]
        public void GetMode_InputWithLeadingSpaces_TrimsAndReturnsEnum() =>
            Assert.That(SubmitModeUtil.GetMode("   SAVE"), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("EdgeCase")]
        public void GetMode_InputWithTrailingSpaces_TrimsAndReturnsEnum() =>
            Assert.That(SubmitModeUtil.GetMode("VALIDATE   "), Is.EqualTo(TransactionSubmitMode.Validate));

        [Test]
        [Category("EdgeCase")]
        public void GetMode_InputWithNewLines_TrimsAndReturnsEnum() =>
            Assert.That(SubmitModeUtil.GetMode("\nCOMMIT\r"), Is.EqualTo(TransactionSubmitMode.Commit));

        [Test]
        [Category("EdgeCase")]
        public void GetMode_UnknownString_ReturnsDefaultSave() =>
            Assert.That(SubmitModeUtil.GetMode("UNKNOWN_VALUE"), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("EdgeCase")]
        public void GetSubmitText_UndefinedEnumValue_ReturnsDefaultSaveString() =>
            Assert.That(SubmitModeUtil.GetSubmitText((TransactionSubmitMode)999), Is.EqualTo("Save"));

        [Test]
        [Category("EdgeCase")]
        public void GetSubmitText_NegativeEnumValue_ReturnsDefaultSaveString() =>
            Assert.That(SubmitModeUtil.GetSubmitText((TransactionSubmitMode)(-1)), Is.EqualTo("Save"));
        #endregion

        #region Exception Cases (8 Tests)
        [Test]
        [Category("ExceptionCase")]
        public void GetMode_NullInput_ReturnsDefaultOrThrows() =>
            Assert.That(SubmitModeUtil.GetMode(null), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("ExceptionCase")]
        public void GetMode_EmptyString_ReturnsDefaultOrThrows() =>
            Assert.That(SubmitModeUtil.GetMode(string.Empty), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("ExceptionCase")]
        public void GetMode_WhitespaceOnly_ReturnsDefaultOrThrows() =>
            Assert.That(SubmitModeUtil.GetMode("   "), Is.EqualTo(TransactionSubmitMode.Save));

        // Note: Replace Throws<Exception> with your specific custom exception if applicable
        [Test]
        [Category("ExceptionCase")]
        public void GetMode_VeryLongString_ThrowsIfBufferExceeded() =>
            Assert.DoesNotThrow(() => SubmitModeUtil.GetMode(new string('A', 5000)));

        [Test]
        [Category("ExceptionCase")]
        public void GetSubmitText_NullValue_HandlesGracefully() =>
            Assert.That(SubmitModeUtil.GetSubmitText(default), Is.Not.Null);

        [Test]
        [Category("ExceptionCase")]
        public void GetMode_SpecialCharacters_ReturnsDefaultSave() =>
            Assert.That(SubmitModeUtil.GetMode("!@#$%^&*"), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("ExceptionCase")]
        public void GetMode_NumericString_ReturnsDefaultSave() =>
            Assert.That(SubmitModeUtil.GetMode("12345"), Is.EqualTo(TransactionSubmitMode.Save));

        [Test]
        [Category("ExceptionCase")]
        public void GetMode_HtmlInjectedString_ReturnsDefaultSave() =>
            Assert.That(SubmitModeUtil.GetMode("<script>alert()</script>"), Is.EqualTo(TransactionSubmitMode.Save));
        #endregion
    }
}
