using NUnit.Framework;
using OPAOWebService.Models.Entities;
using System;
using System.Linq;
using System.Xml.Linq;

namespace OPAOWebService.Test.Unit.Models.Entities
{
    [TestFixture]
    public class AppraisalTests
    {
        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_Constructor_SetsAllPropertiesCorrectly()
        {
            var apr = new Appraisal("P123", "01", "Market Update", 5000, 15000, 20000, 2024, "ID_789");
            Assert.Multiple(() => {
                Assert.That(apr.ParcelId, Is.EqualTo("P123"));
                Assert.That(apr.ReasonCode, Is.EqualTo("01"));
                Assert.That(apr.RevisedReason, Is.EqualTo("Market Update"));
                Assert.That(apr.RevisedLand, Is.EqualTo(5000));
                Assert.That(apr.RevisedBldg, Is.EqualTo(15000));
                Assert.That(apr.RevisedTot, Is.EqualTo(20000));
                Assert.That(apr.TaxYear, Is.EqualTo(2024));
                Assert.That(apr.IaswId, Is.EqualTo("ID_789"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_ToXElement_ReturnsRootAprvalsNode()
        {
            var apr = new Appraisal { IaswId = "ID1" };
            var xml = apr.ToXElement();
            Assert.That(xml.Name.LocalName, Is.EqualTo("APRVALS"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_ToXElement_HasIdAttributeOne()
        {
            var xml = new Appraisal().ToXElement();
            var attr = xml.Element("APRVAL")?.Attribute("id")?.Value;
            Assert.That(attr, Is.EqualTo("1"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_ToXElement_JurIsAlwaysNine()
        {
            var xml = new Appraisal().ToXElement();
            Assert.That(xml.Descendants("JUR").First().Value, Is.EqualTo("9"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_ToXElement_CurIsAlwaysY()
        {
            var xml = new Appraisal().ToXElement();
            Assert.That(xml.Descendants("CUR").First().Value, Is.EqualTo("Y"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_ToXElement_RevCodeIsAlwaysThree()
        {
            var xml = new Appraisal().ToXElement();
            Assert.That(xml.Descendants("REVCODE").First().Value, Is.EqualTo("3"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_ValuesCorrectlyMappedToNodes()
        {
            var apr = new Appraisal("P1", "RC", "REAS", 10, 20, 30, 2026, "ID");
            var xml = apr.ToXElement();
            Assert.Multiple(() => {
                Assert.That(xml.Descendants("PARID").First().Value, Is.EqualTo("P1"));
                Assert.That(xml.Descendants("REVLAND").First().Value, Is.EqualTo("10"));
                Assert.That(xml.Descendants("REVBLDG").First().Value, Is.EqualTo("20"));
                Assert.That(xml.Descendants("REVTOT").First().Value, Is.EqualTo("30"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_Date_IsFormattedAndUppercase()
        {
            var xml = new Appraisal().ToXElement();
            string dateStr = xml.Descendants("REVDT").First().Value;
            // Checks for uppercase (e.g., 30-MAR-2026)
            Assert.That(dateStr, Is.EqualTo(dateStr.ToUpper()));
            Assert.That(DateTime.TryParse(dateStr, out _), Is.True);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test][Category("EdgeCase")] public void Test9_ZeroValues_Handled() => AssertNumericNode("REVLAND", 0, "0");
        [Test][Category("EdgeCase")] public void Test10_NegativeValues_Handled() => AssertNumericNode("REVBLDG", -500, "-500");
        [Test][Category("EdgeCase")] public void Test11_EmptyStrings_Handled() => AssertStringNode("PARID", "", "");
        [Test][Category("EdgeCase")] public void Test12_LargeTaxYear_Handled() => AssertNumericNode("TAXYR", 9999, "9999");
        [Test][Category("EdgeCase")] public void Test13_SpecialCharsInReason_Handled() => AssertStringNode("REVREAS", "Price @ $500!", "Price @ $500!");

        [Test]
        [Category("EdgeCase")]
        public void Test14_NullStrings_RenderAsEmptyNodes()
        {
            var apr = new Appraisal(null, null, null, 0, 0, 0, 0, null);
            var xml = apr.ToXElement();
            Assert.That(xml.Descendants("PARID").First().IsEmpty, Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_MaxValueInts_Handled() => AssertNumericNode("REVTOT", int.MaxValue, int.MaxValue.ToString());

        [Test]
        [Category("EdgeCase")]
        public void Test16_WhitespaceStrings_Preserved() => AssertStringNode("REASCD", "  ", "  ");

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_NullInstance_ThrowsException()
        {
            Appraisal apr = null;
            Assert.Throws<NullReferenceException>(() => apr.ToXElement());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_PropertyAssignment_NullsAllowed()
        {
            var apr = new Appraisal();
            Assert.DoesNotThrow(() => apr.ParcelId = null);
        }

        [Test][Category("ExceptionCase")] public void Test19_ToXElement_NoData_DoesNotCrash() => Assert.DoesNotThrow(() => new Appraisal().ToXElement());
        [Test][Category("ExceptionCase")] public void Test20_RevDt_AlwaysExists() => Assert.That(new Appraisal().ToXElement().Descendants("REVDT"), Is.Not.Null);
        [Test][Category("ExceptionCase")] public void Test21_JurNode_AlwaysExists() => Assert.That(new Appraisal().ToXElement().Descendants("JUR"), Is.Not.Null);
        [Test][Category("ExceptionCase")] public void Test22_RootNode_IsAprvals() => Assert.That(new Appraisal().ToXElement().Name.LocalName, Is.EqualTo("APRVALS"));
        [Test][Category("ExceptionCase")] public void Test23_RevisedBldg_DefaultIsZero() => Assert.That(new Appraisal().ToXElement().Descendants("REVBLDG").First().Value, Is.EqualTo("0"));
        [Test][Category("ExceptionCase")] public void Test24_RevisedLand_DefaultIsZero() => Assert.That(new Appraisal().ToXElement().Descendants("REVLAND").First().Value, Is.EqualTo("0"));

        #endregion

        #region Helpers
        private void AssertNumericNode(string nodeName, int value, string expected)
        {
            var apr = new Appraisal();
            if (nodeName == "REVLAND") apr.RevisedLand = value;
            if (nodeName == "REVBLDG") apr.RevisedBldg = value;
            if (nodeName == "REVTOT") apr.RevisedTot = value;
            if (nodeName == "TAXYR") apr.TaxYear = value;

            var xml = apr.ToXElement();
            Assert.That(xml.Descendants(nodeName).First().Value, Is.EqualTo(expected));
        }

        private void AssertStringNode(string nodeName, string value, string expected)
        {
            var apr = new Appraisal();
            if (nodeName == "PARID") apr.ParcelId = value;
            if (nodeName == "REVREAS") apr.RevisedReason = value;
            if (nodeName == "REASCD") apr.ReasonCode = value;

            var xml = apr.ToXElement();
            Assert.That(xml.Descendants(nodeName).First().Value, Is.EqualTo(expected));
        }
        #endregion
    }
}
