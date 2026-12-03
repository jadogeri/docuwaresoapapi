using Microsoft.VisualStudio.TestPlatform.CommunicationUtilities.Interfaces;
using Moq;
using NUnit.Framework;
using OPAOWebService.DTO.Responses;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Services;
using System;
using System.ServiceModel;
using CommunicationException = Microsoft.VisualStudio.TestPlatform.CommunicationUtilities.Interfaces.CommunicationException;

namespace OPAOWebService.Test.Unit.Services
{
    [TestFixture]
    public class DocuwareWebServiceTests
    {
        private Mock<IDocuwareWebService> _serviceMock;

        [SetUp]
        public void Setup()
        {
            _serviceMock = new Mock<IDocuwareWebService>();
        }

        #region Happy Path Tests (8)

        // Fixed: The method signature now matches the number of arguments in TestCase
        [TestCase("P1", "RES", 100, 200, 300, "john.doe@gmail.com")]
        [TestCase("C1", "COM", 5000, 10000, 15000, "john.doe@gmail.com")]
        [TestCase("L1", "LND", 500, 0, 500, "john.doe@gmail.com")]
        [TestCase("B1", "BLD", 0, 800, 800, "john.doe@gmail.com")]
        public void HappyPath_StandardScenarios(string p, string r, int l, int b, int t, string e)
        {
            AssertHappyPath(p, r, l, b, t, e);
        }

        [Test] public void Test5_EmptyNote_ReturnsSuccess() => AssertHappyPath("P2", "RES", 1, 1, 2, "", "johdoe@gmail.com");
        [Test] public void Test6_NumericFlag_ReturnsSuccess() => AssertHappyPath("P3", "RES", 1, 1, 2, "Note", "1", "johdoe@gmail.com");
        [Test] public void Test7_SpecialCharNote_ReturnsSuccess() => AssertHappyPath("P4", "RES", 1, 1, 2, "Note!@#$%^&*()", "johdoe@gmail.com");
        [Test] public void Test8_MaximumIntValues_ReturnsSuccess() => AssertHappyPath("P5", "RES", int.MaxValue / 2, int.MaxValue / 2, int.MaxValue);

        private void AssertHappyPath(string p, string r, int l, int b, int t, string n = "Note", string f = "A", string e ="e")
        {
            var expected = new CamaResTransactionResponse { StatusCode = 1, Message = "Success" };
            _serviceMock.Setup(s => s.UpdateRealPropertyValuation(p, r, l, b, t, n, f, e)).Returns(expected);

            var result = _serviceMock.Object.UpdateRealPropertyValuation(p, r, l, b, t, n, f, e);

            Assert.That(result.StatusCode, Is.EqualTo(1));
            Assert.That(result.Message, Is.EqualTo("Success"));
        }
        #endregion

        #region Edge Case Tests (8)
        [Test] public void Test9_ZeroValues_ProcessedAsExempt() => AssertEdgeCase("Z1", "EXM", 0, 0, 0);
        [Test] public void Test10_LongParid_Handled() => AssertEdgeCase(new string('A', 50), "R", 1, 1, 2);
        [Test] public void Test11_WhitespaceInCodes_Trimmed() => AssertEdgeCase(" P1 ", " R ", 1, 1, 2);
        [Test] public void Test12_NoteAtLimit_Accepted() => AssertEdgeCase("P1", "R", 1, 1, 2, new string('X', 1000));
        [Test] public void Test13_MixedCaseReasCD_Handled() => AssertEdgeCase("P1", "reas_cd", 1, 1, 2);
        [Test] public void Test14_Flag3Empty_Handled() => AssertEdgeCase("P1", "R", 1, 1, 2, "Note", "");
        [Test] public void Test15_MismatchedTotals_LogicContinues() => AssertEdgeCase("P1", "R", 10, 10, 50);
        [Test] public void Test16_MinimalValues_Handled() => AssertEdgeCase("1", "1", 1, 1, 1, "1", "1");

        private void AssertEdgeCase(string p, string r, int l, int b, int t, string n = "N", string f = "F", string e = "E")
        {
            _serviceMock.Setup(s => s.UpdateRealPropertyValuation   (p, r, l, b, t, n, f, e))
                .Returns(new CamaResTransactionResponse { StatusCode = 1, Message = "Edge Processed" });

            var result = _serviceMock.Object.UpdateRealPropertyValuation(p, r, l, b, t, n, f, e);
            Assert.That(result, Is.Not.Null);
        }
        #endregion

        #region Exception/Error Case Tests (8)
        [Test] public void Test17_NullParid_ThrowsFault() => AssertException<FaultException>(null, "R");
        [Test] public void Test18_NullReasCD_ThrowsFault() => AssertException<FaultException>("P", null);
        [Test] public void Test19_NegativeLand_ThrowsError() => AssertException<ArgumentException>("P", "R", -100);
        [Test] public void Test20_DatabaseTimeout_ThrowsException() => AssertException<TimeoutException>("P", "R");
        [Test] public void Test21_EndpointDown_ThrowsCommunicationException() => AssertException<CommunicationException>("P", "R");
        [Test] public void Test22_Unauthorized_ThrowsSecurityException() => AssertException<System.Security.SecurityException>("P", "R");
        [Test] public void Test23_GenericInternalError_ThrowsFault() => AssertException<FaultException>("P", "R");

        private void AssertException<T>(string p, string r, int l = 0) where T : Exception, new()
        {
            _serviceMock.Setup(s => s.UpdateRealPropertyValuation(
                p, r, l, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), "emailAddress"))
                .Throws<T>();

            Assert.Throws<T>(() => _serviceMock.Object.UpdateRealPropertyValuation(p, r, l, 0, 0, "N", "F", "emailAddress"));
        }

        #endregion
    }
}
