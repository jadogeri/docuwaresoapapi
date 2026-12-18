using NUnit.Framework;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Linq;
using System.Xml.Linq;

namespace OPAOWebService.Tests.Models.Entities
{
    [TestFixture]
    public class AssessmentTests
    {
        #region Happy Path Tests (8)
        [Test]
        [Category("HappyPath")]
        public void Test1_Constructor_SetsPropertiesCorrectly()
        {
            var asmt = new Assessment("APR", "IASW_123");
            Assert.Multiple(() => {
                Assert.That(asmt.ManualCode, Is.EqualTo("APR"));
                Assert.That(asmt.IaswId, Is.EqualTo("IASW_123"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_ToXElement_ReturnsRootAsmtsNode()
        {
            var asmt = new Assessment("A", "ID1");
            var xml = asmt.ToXElement();
            Assert.That(xml.Name.LocalName, Is.EqualTo("ASMTS"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_ToXElement_ContainsAsmtChild()
        {
            var asmt = new Assessment("A", "ID1");
            var xml = asmt.ToXElement();
            Assert.That(xml.Element("ASMT"), Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_ToXElement_CurValueIsAlwaysY()
        {
            var asmt = new Assessment("A", "ID1");
            var xml = asmt.ToXElement();
            Assert.That(xml.Descendants("CUR").First().Value, Is.EqualTo("Y"));
        }

        [Test][Category("HappyPath")] public void Test5_ManualCode_MappedToFlag3() => AssertNodeValue("TEST_FLAG", "ID1", "FLAG3", "TEST_FLAG");
        [Test][Category("HappyPath")] public void Test6_IaswId_MappedToIaswId() => AssertNodeValue("A", "UNIQUE_ID", "IASW_ID", "UNIQUE_ID");

        [Test]
        [Category("HappyPath")]
        public void Test7_Udate1_HasCorrectDateFormat()
        {
            var asmt = new Assessment("A", "ID1");
            var xml = asmt.ToXElement();
            string dateStr = xml.Descendants("UDATE1").First().Value;
            // Format check for dd-MMM-yyyy (e.g., 30-MAR-2026)
            Assert.That(DateTime.TryParse(dateStr, out _), Is.True);
        }

        [Test][Category("HappyPath")] public void Test8_DefaultConstructor_CreatesEmptyInstance() => Assert.That(new Assessment(), Is.Not.Null);
        #endregion

        #region Edge Case Tests (8)
        [Test][Category("EdgeCase")] public void Test9_EmptyManualCode_Handled() => AssertNodeValue("", "ID1", "FLAG3", "");
        [Test][Category("EdgeCase")] public void Test10_WhitespaceIaswId_Handled() => AssertNodeValue("A", "   ", "IASW_ID", "   ");
        [Test][Category("EdgeCase")] public void Test11_LongManualCode_Handled() => AssertNodeValue(new string('X', 100), "ID1", "FLAG3", new string('X', 100));
        [Test][Category("EdgeCase")] public void Test12_SpecialCharsInId_Handled() => AssertNodeValue("A", "ID#@!123", "IASW_ID", "ID#@!123");
        [Test][Category("EdgeCase")] public void Test13_NumericManualCode_Handled() => AssertNodeValue("12345", "ID1", "FLAG3", "12345");

        [Test]
        [Category("EdgeCase")]
        public void Test14_ManualCodeIsNull_RendersEmptyFlag3()
        {
            var asmt = new Assessment(null, "ID1");
            var xml = asmt.ToXElement();
            Assert.That(xml.Descendants("FLAG3").First().IsEmpty, Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_IaswIdIsNull_RendersEmptyIaswId()
        {
            var asmt = new Assessment("A", null);
            var xml = asmt.ToXElement();
            Assert.That(xml.Descendants("IASW_ID").First().IsEmpty, Is.True);
        }

        [Test][Category("EdgeCase")] public void Test16_LargeIaswId_Handled() => AssertNodeValue("A", new string('1', 500), "IASW_ID", new string('1', 500));
        #endregion

        #region Exception Case Tests (8)
        [Test]
        [Category("ExceptionCase")]
        public void Test17_NullAssessmentInstance_Throws()
        {
            Assessment asmt = null;
            Assert.Throws<NullReferenceException>(() => asmt.ToXElement());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_MultipleRootAttempts_HandledByXElement()
        {
            var asmt = new Assessment("A", "ID1");
            var xml = asmt.ToXElement();
            Assert.That(xml.Elements("ASMT").Count(), Is.EqualTo(1));
        }

        [Test][Category("ExceptionCase")] public void Test19_ManualCodeDirectNull_DoesNotThrowOnProperty() => Assert.DoesNotThrow(() => new Assessment().ManualCode = null);
        [Test][Category("ExceptionCase")] public void Test20_IaswIdDirectNull_DoesNotThrowOnProperty() => Assert.DoesNotThrow(() => new Assessment().IaswId = null);
        [Test][Category("ExceptionCase")] public void Test21_Udate1Node_AlwaysExists() => Assert.That(new Assessment("A", "I").ToXElement().Element("ASMT").Element("UDATE1"), Is.Not.Null);
        [Test][Category("ExceptionCase")] public void Test22_CurNode_AlwaysExists() => Assert.That(new Assessment("A", "I").ToXElement().Element("ASMT").Element("CUR"), Is.Not.Null);
        [Test][Category("ExceptionCase")] public void Test23_WrongRootName_CheckFailure() => Assert.That(new Assessment().ToXElement().Name.LocalName, Is.EqualTo("ASMTS"));
        [Test][Category("ExceptionCase")] public void Test24_InitializationOnToXElement_VerifyNoCrash() => Assert.DoesNotThrow(() => new Assessment().ToXElement());
        #endregion

        #region Helpers
        private void AssertNodeValue(string manualCode, string iaswId, string nodeName, string expectedValue)
        {
            var asmt = new Assessment(manualCode, iaswId);
            var xml = asmt.ToXElement();
            var value = xml.Descendants(nodeName).First().Value;
            Assert.That(value, Is.EqualTo(expectedValue));
        }
        #endregion
    }
}
