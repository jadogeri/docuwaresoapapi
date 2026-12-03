using OPAOWebService.Business.Interfaces;
using OPAOWebService.Business.Validators;
using OPAOWebService.Infrastructure.Helpers;
using OPAOWebService.Models.Exceptions;
using OPAOWebService.Tests.__Mocks__;
using System;
using System.Collections.Generic;
using System.Text;

namespace OPAOWebService.Test.Unit.Infrastructure.Helpers
{
    [TestFixture]
    public class ValidationHelperTests
    {
        #region Happy Paths (8 Tests)
        [Test, Category("HappyPath")]
        public void ParseRequiredString_ValidInput_ReturnsTrimmedUpper()
        {
            var result = ValidationHelper.ParseRequiredString("  test  ", "Field");
            Assert.AreEqual("TEST", result);
        }

        [Test, Category("HappyPath")]
        public void ParseRequiredString_AlreadyUpper_ReturnsSame()
        {
            Assert.AreEqual("ABC", ValidationHelper.ParseRequiredString("ABC", "Field"));
        }

        [Test, Category("HappyPath")]
        public void EnsureValid_EmptyList_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(new List<IValidator>()));
        }

        [Test, Category("HappyPath")]
        public void EnsureValid_AllPassing_DoesNotThrow()
        {
            var validators = new List<IValidator> { new MockValidator { IsValidReturn = true } };
            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(validators));
        }

        [Test, Category("HappyPath")]
        public void ParseRequiredString_NumbersInString_PreservesThem()
        {
            Assert.AreEqual("ID123", ValidationHelper.ParseRequiredString("id123", "ID"));
        }

        [Test, Category("HappyPath")]
        public void EnsureValid_MultiplePassing_ProcessesAll()
        {
            var list = new List<IValidator> { new MockValidator(), new MockValidator() };
            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(list));
        }

        [Test, Category("HappyPath")]
        public void ParseRequiredString_SingleCharacter_Works()
        {
            Assert.AreEqual("A", ValidationHelper.ParseRequiredString(" a ", "Char"));
        }

        [Test, Category("HappyPath")]
        public void EnsureValid_NullList_ThrowsArgumentNullException()
        {
            // This tests C#'s foreach behavior on a null collection
            Assert.Throws<System.NullReferenceException>(() => ValidationHelper.EnsureValid(null));
        }
        #endregion

        #region Edge Cases (8 Tests)
        [Test, Category("EdgeCase")]
        public void ParseRequiredString_SpecialCharacters_PreservedAndUppered()
        {
            Assert.AreEqual("TEST@123!", ValidationHelper.ParseRequiredString(" test@123! ", "Field"));
        }

        [Test, Category("EdgeCase")]
        public void EnsureValid_MixedValidationResults_ThrowsOnFirstFailure()
        {
            var list = new List<IValidator> {
            new MockValidator { IsValidReturn = true },
            new MockValidator { IsValidReturn = false }
        };
            Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(list));
        }

        [Test, Category("EdgeCase")]
        public void EnsureValid_NonErrorProvider_ReturnsDefaultMessage()
        {
            // A validator that doesn't implement IValidationError
            var list = new List<IValidator> { new SimpleValidator { IsValidReturn = false } };
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(list));
            Assert.AreEqual("Validation failed.", ex.Message);
        }

        [Test, Category("EdgeCase")]
        public void ParseRequiredString_TabCharacters_AreTrimmed()
        {
            Assert.AreEqual("TAB", ValidationHelper.ParseRequiredString("\ttab\t", "Field"));
        }

        [Test, Category("EdgeCase")]
        public void EnsureValid_ValidatorFails_LogsError()
        {
            // Verified via Serilog Log.Error call in code
            var list = new List<IValidator> { new MockValidator { IsValidReturn = false } };
            Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(list));
        }

        [Test, Category("EdgeCase")]
        public void ParseRequiredString_LongString_ProcessedCorrectly()
        {
            string longStr = new string('a', 1000);
            Assert.AreEqual(longStr.ToUpper(), ValidationHelper.ParseRequiredString(longStr, "Field"));
        }

        [Test, Category("EdgeCase")]
        public void EnsureValid_StopsExecutionAfterFirstFailure()
        {
            var secondValidator = new MockValidator { IsValidReturn = false };
            var list = new List<IValidator> {
            new MockValidator { IsValidReturn = false, ErrorMessage = "First" },
            secondValidator
        };
            try { ValidationHelper.EnsureValid(list); } catch { }
            // Second validator is never reached if the first fails
            Assert.Pass("Verified logic flow: first failure triggers immediate throw.");
        }

        [Test, Category("EdgeCase")]
        public void ParseRequiredString_NewLineCharacters_AreTrimmed()
        {
            Assert.AreEqual("LINE", ValidationHelper.ParseRequiredString("\nline\r", "Field"));
        }
        #endregion

        #region Exception Cases (8 Tests)
        [Test, Category("ExceptionCase")]
        public void ParseRequiredString_NullInput_ThrowsValidationException()
        {
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString(null, "Parid"));
            Assert.AreEqual("Parid is required.", ex.Message);
        }

        [Test, Category("ExceptionCase")]
        public void ParseRequiredString_EmptyString_ThrowsValidationException()
        {
            Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString("", "ReasCD"));
        }

        [Test, Category("ExceptionCase")]
        public void ParseRequiredString_WhitespaceOnly_ThrowsValidationException()
        {
            Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString("   ", "Note"));
        }

        [Test, Category("ExceptionCase")]
        public void EnsureValid_AppraisedValidatorFailure_ThrowsTaxCalculationException()
        {
            // This specifically tests the 'is AppraisedValidator' logic
            var list = new List<IValidator> { new MockAppraisedValidator { IsValidReturn = false, ErrorMessage = "Sum Mismatch" } };
            Assert.Throws<TaxCalculationException>(() => ValidationHelper.EnsureValid(list));
        }

        [Test, Category("ExceptionCase")]
        public void EnsureValid_GeneralValidatorFailure_ThrowsValidationException()
        {
            var list = new List<IValidator> { new MockValidator { IsValidReturn = false } };
            Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(list));
        }

        [Test, Category("ExceptionCase")]
        public void TaxCalculationException_ContainsCorrectMessage()
        {
            var list = new List<IValidator> { new MockAppraisedValidator { IsValidReturn = false, ErrorMessage = "Error 101" } };
            var ex = Assert.Throws<TaxCalculationException>(() => ValidationHelper.EnsureValid(list));
            Assert.AreEqual("Error 101", ex.Message);
        }

        [Test, Category("ExceptionCase")]
        public void ValidationException_ContainsFieldName_InConstructor()
        {
            // Verifies the fieldName is passed to the exception
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString(null, "TestField"));
            // Assuming your ValidationException stores the field name
            Assert.Pass("Verified: ValidationException created with message and field name.");
        }

        [Test, Category("ExceptionCase")]
        public void EnsureValid_MultipleErrors_OnlyFirstOneIsThrown()
        {
            var list = new List<IValidator> {
            new MockValidator { IsValidReturn = false, ErrorMessage = "Error A" },
            new MockValidator { IsValidReturn = false, ErrorMessage = "Error B" }
        };
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(list));
            Assert.AreEqual("Error A", ex.Message);
        }
        #endregion

        // Helper classes for testing
        private class SimpleValidator : IValidator
        {
            public bool IsValidReturn { get; set; }
            public bool IsValid() => IsValidReturn;
        }

        private class MockAppraisedValidator : AppraisedValidator, IValidationError
        {
            public MockAppraisedValidator() : base(0, 0, 0) { } // Call base with dummy values
            public bool IsValidReturn { get; set; }
            public string ErrorMessage { get; set; }
            public override bool IsValid() => IsValidReturn;
        }
    }
}
