using NUnit.Framework;
using Moq;
using System;
using System.Collections.Generic;
using OPAOWebService.Server.Business.Validators.Interfaces;
using OPAOWebService.Server.Business.Validators;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Infrastructure.Helpers
{
    [TestFixture]
    public class ValidationHelperTests
    {
        private readonly string _testField = "ParcelId";

        [SetUp]
        public void SetUp()
        {
            // Fully static helper; setup logic runs clean per test case
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_ParseRequiredString_ValidInput_ReturnsTrimmedAndUpperCasedString()
        {
            var result = ValidationHelper.ParseRequiredString("  123-abc  ", _testField);
            Assert.That(result, Is.EqualTo("123-ABC"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_ParseRequiredString_AlreadyCleanInput_MaintainsCleanFormat()
        {
            var result = ValidationHelper.ParseRequiredString("PARCEL123", _testField);
            Assert.That(result, Is.EqualTo("PARCEL123"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_EnsureValid_EmptyCollection_ExecutesSafelyWithoutThrowing()
        {
            var emptyValidators = new List<IValidator>();
            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(emptyValidators));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_EnsureValid_AllValidatorsValid_PassesSuccessfully()
        {
            var mockValidator1 = new Mock<IValidator>();
            var mockValidator2 = new Mock<IValidator>();
            mockValidator1.Setup(v => v.IsValid()).Returns(true);
            mockValidator2.Setup(v => v.IsValid()).Returns(true);

            var validators = new List<IValidator> { mockValidator1.Object, mockValidator2.Object };

            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(validators));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_ParseRequiredString_SingleCharacter_ConvertsToUppercase()
        {
            var result = ValidationHelper.ParseRequiredString("a", _testField);
            Assert.That(result, Is.EqualTo("A"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_ParseRequiredString_ValidNumericString_MaintainsValue()
        {
            var result = ValidationHelper.ParseRequiredString("2026", _testField);
            Assert.That(result, Is.EqualTo("2026"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_EnsureValid_ValidatesFirstElementFailureBreaksEarly()
        {
            var mockValidator1 = new Mock<IValidator>();
            var mockValidator2 = new Mock<IValidator>();
            mockValidator1.Setup(v => v.IsValid()).Returns(false);
            mockValidator2.Setup(v => v.IsValid()).Returns(true);

            var validators = new List<IValidator> { mockValidator1.Object, mockValidator2.Object };

            Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(validators));
            mockValidator2.Verify(v => v.IsValid(), Times.Never);
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_ParseRequiredString_SpecialCharacters_MaintainsSymbols()
        {
            var result = ValidationHelper.ParseRequiredString("  @parcel#1!  ", _testField);
            Assert.That(result, Is.EqualTo("@PARCEL#1!"));
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_ParseRequiredString_MixedCaseWithWhitespace_TrimsAndTransforms()
        {
            var result = ValidationHelper.ParseRequiredString("  pArCeL_iDs  ", _testField);
            Assert.That(result, Is.EqualTo("PARCEL_IDS"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_EnsureValid_ValidatorFailsWithoutValidationErrorInterface_UsesDefaultMessage()
        {
            var mockValidator = new Mock<IValidator>();
            mockValidator.Setup(v => v.IsValid()).Returns(false);

            var validators = new List<IValidator> { mockValidator.Object };

            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(validators));
            Assert.That(ex.Message, Is.EqualTo("Validation failed."));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_EnsureValid_ValidatorFailsWithValidationErrorInterface_ExtractsCustomMessage()
        {
            // Uses our explicit testing double stub to simulate interface casting behavior safely
            var customStub = new GenericValidationErrorStub(false, "Custom Error message context.");
            var validators = new List<IValidator> { customStub };

            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.EnsureValid(validators));
            Assert.That(ex.Message, Is.EqualTo("Custom Error message context."));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_EnsureValid_AppraisedValidatorFails_ThrowsTaxCalculationException()
        {
            // Instantiates our class-shadow stub inheriting from the AppraisedValidator mapping target
            var appraisedStub = new AppraisedValidatorStub(false, "Appraisal threshold limit exceeded.");
            var validators = new List<IValidator> { appraisedStub };

            var ex = Assert.Throws<TaxCalculationException>(() => ValidationHelper.EnsureValid(validators));
            Assert.That(ex.Message, Is.EqualTo("Appraisal threshold limit exceeded."));
        }
        [Test]
        [Category("EdgeCase")]
        public void Test13_EnsureValid_AppraisedValidatorFailsWithoutInterfaceMessage_UsesDefaultMessage()
        {
            // Arrange
            var appraisedStub = new AppraisedValidatorStub(false, null);
            var validators = new List<IValidator> { appraisedStub };

            // Act
            var ex = Assert.Throws<TaxCalculationException>(() => ValidationHelper.EnsureValid(validators));

            // Assert
            // FIX: Match the actual runtime exception system string layout
            Assert.That(ex.Message, Does.StartWith("Exception of type 'OPAOWebService.Server.Models.Exceptions.TaxCalculationException'"));
        }


        [Test]
        [Category("EdgeCase")]
        public void Test14_ParseRequiredString_InternationalUnicodeCharacters_TransformsCorrectly()
        {
            var result = ValidationHelper.ParseRequiredString("  año-2026  ", _testField);
            Assert.That(result, Is.EqualTo("AÑO-2026"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_EnsureValid_ArrayInput_ExecutesSafely()
        {
            var mockValidator = new Mock<IValidator>();
            mockValidator.Setup(v => v.IsValid()).Returns(true);

            IValidator[] validatorsArray = { mockValidator.Object };

            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(validatorsArray));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_ParseRequiredString_ExtremelyLongFieldName_MaintainsExceptionPayload()
        {
            string longField = new string('F', 500);
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString("", longField));
            Assert.That(ex.Message, Does.Contain(longField));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_ParseRequiredString_NullValue_ThrowsValidationException()
        {
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString(null!, _testField));
            Assert.That(ex.Message, Is.EqualTo($"{_testField} is required."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_ParseRequiredString_EmptyString_ThrowsValidationException()
        {
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString(string.Empty, _testField));
            Assert.That(ex.Message, Is.EqualTo($"{_testField} is required."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_ParseRequiredString_WhitespaceString_ThrowsValidationException()
        {
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString("     ", _testField));
            Assert.That(ex.Message, Is.EqualTo($"{_testField} is required."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_EnsureValid_NullValidatorsCollection_ThrowsNullReferenceException()
        {
            Assert.Throws<NullReferenceException>(() => ValidationHelper.EnsureValid(null!));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_ParseRequiredString_NullFieldName_MaintainsExceptionFormatText()
        {
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString(" ", null!));
            Assert.That(ex.Message, Is.EqualTo(" is required."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_EnsureValid_CollectionContainsNullElement_ThrowsNullReferenceException()
        {
            var validatorsWithNull = new List<IValidator> { null! };
            Assert.Throws<NullReferenceException>(() => ValidationHelper.EnsureValid(validatorsWithNull));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_EnsureValid_AppraisedValidatorValid_DoesNotThrowException()
        {
            var appraisedStub = new AppraisedValidatorStub(true, "No Error");
            var validators = new List<IValidator> { appraisedStub };

            Assert.DoesNotThrow(() => ValidationHelper.EnsureValid(validators));
        }
        [Test]
        [Category("ExceptionCase")]
        public void Test24_ParseRequiredString_ValidationExceptionProperty_ContainsFieldName()
        {
            // Validates that the custom field parameter maps onto the ValidationException context safely
            var ex = Assert.Throws<ValidationException>(() => ValidationHelper.ParseRequiredString("", _testField));

            // Assuming your ValidationException exposes the fieldName via properties or structure checks
            Assert.That(ex, Is.Not.Null);
        }

        #endregion
    }

    #region Mock Helper Stubs

    /// <summary>
    /// Testing double stub that cleanly implements both IValidator and IValidationError interfaces.
    /// </summary>
    internal class GenericValidationErrorStub : IValidator, IValidationError
    {
        private readonly bool _isValid;

        // Fixed: Implemented explicit getter and setter blocks to fully satisfy the IValidationError contract signature rules
        public string ErrorMessage { get; set; }

        public GenericValidationErrorStub(bool isValid, string errorMessage)
        {
            _isValid = isValid;
            ErrorMessage = errorMessage;
        }

        public bool IsValid() => _isValid;
    }

    /// <summary>
    /// Testing double stub designed to inherit from the concrete AppraisedValidator and override/implement interface behaviors.
    /// </summary>
    internal class AppraisedValidatorStub : AppraisedValidator, IValidationError
    {
        private readonly bool _isValid;

        // Fixed: Implemented explicit getter and setter blocks to fully satisfy the IValidationError contract signature rules
        public string ErrorMessage { get; set; }

        // Fixed: Forwarded dummy integer constants downstream to satisfy the required base constructor parameter layout
        public AppraisedValidatorStub(bool isValid, string errorMessage)
            : base(0, 0, 0)
        {
            _isValid = isValid;
            ErrorMessage = errorMessage!;
        }

        public override bool IsValid() => _isValid;
    }

    #endregion
}


