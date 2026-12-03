using NUnit.Framework;
using OPAOWebService.IasworldTransactionService;
using OPAOWebService.Tests.__Mocks__;
using System;
using System.Collections.Generic;
using System.Text;



namespace OPAOWebService.Test.Unit.Infrastructure.Proxy
{

    [TestFixture]
    public class TransactionServiceProxyTests
    {
        private MockTransactionServiceProxy _mock;

        [SetUp]
        public void Setup() => _mock = new MockTransactionServiceProxy();

        #region Happy Paths (8 Tests)
        [Test, Category("HappyPath")]
        public void Submit_NoErrors_IndicatesSuccess()
        {
            _mock.MockResponse.Errors = null; // No errors means success
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.IsNull(result.Errors);
        }

        [Test, Category("HappyPath")]
        public void Submit_ReturnsValidTransactionId()
        {
            _mock.MockResponse.TransactionId = 999;
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Commit);
            Assert.AreEqual(999, result.TransactionId);
        }

        [Test, Category("HappyPath")]
        public void Submit_ReturnsCorrectSubjectId()
        {
            _mock.MockResponse.SubjectId = "PARCEL123";
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.AreEqual("PARCEL123", result.SubjectId);
        }

        [Test, Category("HappyPath")]
        public void GetXml_ReturnsDefaultString() =>
            Assert.IsNotNull(_mock.GetTransactionXml(new TransactionGetRequest()));

        [Test, Category("HappyPath")]
        public void Abandon_ReturnsTrueOnSuccess() =>
            Assert.IsTrue(_mock.AbandonTransaction(123));

        [Test, Category("HappyPath")]
        public void Reassign_ReturnsTrueOnSuccess() =>
            Assert.IsTrue(_mock.ReassignTransaction(123, "UserA"));

        [Test, Category("HappyPath")]
        public void Submit_CanIncludeWarningsWithoutErrors()
        {
            _mock.MockResponse.Warnings = new[] { "Check value" };
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.AreEqual(1, result.Warnings.Length);
        }

        [Test, Category("HappyPath")]
        public void CallLog_RecordsSubmitAction()
        {
            _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.Contains("SubmitTransactionXml", _mock.CallLog);
        }
        #endregion

        #region Edge Cases (8 Tests)
        [Test, Category("EdgeCase")]
        public void Submit_EmptyErrorsArray_IsSuccess()
        {
            _mock.MockResponse.Errors = new string[0];
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.IsEmpty(result.Errors);
        }

        [Test, Category("EdgeCase")]
        public void Submit_MultipleWarnings_Handled()
        {
            _mock.MockResponse.Warnings = new[] { "W1", "W2" };
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.AreEqual(2, result.Warnings.Length);
        }

        [Test, Category("EdgeCase")]
        public void GetXml_ReturnsEmptyString_IfConfigured()
        {
            _mock.MockXmlResponse = "";
            Assert.AreEqual("", _mock.GetTransactionXml(null));
        }

        [Test, Category("EdgeCase")]
        public void Abandon_ReturnsFalseOnFail()
        {
            _mock.MockAbandonResult = false;
            Assert.IsFalse(_mock.AbandonTransaction(0));
        }

        [Test, Category("EdgeCase")]
        public void Reassign_HandlesNullUsername() =>
            Assert.IsTrue(_mock.ReassignTransaction(1, null));

        [Test, Category("EdgeCase")]
        public void SubjectId_CanBeNull()
        {
            _mock.MockResponse.SubjectId = null;
            Assert.IsNull(_mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save).SubjectId);
        }

        [Test, Category("EdgeCase")]
        public void TransactionId_CanBeZero()
        {
            _mock.MockResponse.TransactionId = 0;
            Assert.AreEqual(0, _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save).TransactionId);
        }

        [Test, Category("EdgeCase")]
        public void Submit_HandlesSaveModeEnum() =>
            Assert.DoesNotThrow(() => _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save));
        #endregion

        #region Exception Cases (8 Tests)
        [Test, Category("ExceptionCase")]
        public void Submit_WithErrors_IsDetectedAsFailure()
        {
            _mock.MockResponse.Errors = new[] { "Invalid XML", "Missing " };
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.IsTrue(result.Errors.Any());
        }

        [Test, Category("ExceptionCase")]
        public void GetXml_HandlesNullRequest_DoesNotThrow() =>
            Assert.DoesNotThrow(() => _mock.GetTransactionXml(null));

        [Test, Category("ExceptionCase")]
        public void Validate_ReturnsErrors_OnInvalidXml()
        {
            _mock.MockResponse.Errors = new[] { "Schema Validation Failed" };
            var result = _mock.ValidateTransactionXml("<bad/>");
            Assert.AreEqual("Schema Validation Failed", result.Errors[0]);
        }

        [Test, Category("ExceptionCase")]
        public void Submit_ReturnsNull_SimulatesServiceCrash()
        {
            _mock.MockResponse = null;
            Assert.IsNull(_mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save));
        }

        [Test, Category("ExceptionCase")]
        public void Abandon_ReturnsFalse_SimulatesLockedTransaction()
        {
            _mock.MockAbandonResult = false;
            Assert.IsFalse(_mock.AbandonTransaction(555));
        }

        [Test, Category("ExceptionCase")]
        public void Errors_ContainsSpecificErrorMessage()
        {
            _mock.MockResponse.Errors = new[] { "TIMEOUT" };
            var result = _mock.SubmitTransactionXml("<xml/>", TransactionSubmitMode.Save);
            Assert.Contains("TIMEOUT", result.Errors);
        }

        [Test, Category("ExceptionCase")]
        public void Warnings_IsNullByDefault()
        {
            // Re-init mock to ensure fresh state
            var freshMock = new MockTransactionServiceProxy();
            Assert.IsNull(freshMock.MockResponse.Warnings);
        }

        [Test, Category("ExceptionCase")]
        public void CallLog_OnlyContainsExpectedMethods()
        {
            _mock.ReassignTransaction(1, "A");
            Assert.AreEqual(1, _mock.CallLog.Count);
            Assert.AreEqual("ReassignTransaction", _mock.CallLog[0]);
        }
        #endregion
    }

}

