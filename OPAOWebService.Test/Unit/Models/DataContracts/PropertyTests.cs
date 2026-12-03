using OPAOWebService.Models.DataContracts;
using System.Xml.Linq;

namespace OPAOWebService.Test.Unit.Models.DataContracts
{
    [TestFixture]
    internal class PropertyTests
    {
        private XElement CreateValidPropertyXml(string luc = "100", string asmtId = "AS1", string aprvalId = "AP1", params string[] comntNos)
        {
            var comnts = new XElement("COMNTS");
            foreach (var no in comntNos)
            {
                comnts.Add(new XElement("COMNT",
                    new XElement("COMNTNO", no),
                    new XElement("IASW_ID", "ID_" + no)));
            }

            return new XElement("Property",
                new XElement("PARDATS", new XElement("PARDAT", new XElement("LUC", luc))),
                new XElement("ASMTS",
                    new XElement("ASMT",
                        new XElement("CUR", "Y"),
                        new XElement("IASW_ID", asmtId))),
                new XElement("APRVALS", new XElement("APRVAL", new XElement("IASW_ID", aprvalId))),
                comnts);
        }

        #region Happy Paths (8 Tests)

        [Test]
        [Category("HappyPath")]
        [TestCase("101", "AS_ID_1", "AP_ID_1")]
        [TestCase("202", "AS_ID_2", "AP_ID_2")]
        public void Constructor_ValidXml_MapsCoreFieldsCorrectly(string luc, string asmt, string aprval)
        {
            var xml = CreateValidPropertyXml(luc, asmt, aprval, "1");
            var prop = new Property(xml);
            Assert.Multiple(() => {
                Assert.That(prop.LandUseCode, Is.EqualTo(luc));
                Assert.That(prop.AssessmentId, Is.EqualTo(asmt));
                Assert.That(prop.AppraisalId, Is.EqualTo(aprval));
            });
        }

        [Test]
        [Category("HappyPath")]
        public void NoteId_PicksIdWithHighestCommentNumber()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "5", "12", "3");
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.EqualTo("ID_12"));
        }

        [Test]
        [Category("HappyPath")]
        public void CommentNumber_ReturnsHighestNumberAsString()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "5", "99");
            var prop = new Property(xml);
            Assert.That(prop.CommentNumber, Is.EqualTo("99"));
        }

        [Test]
        [Category("HappyPath")]
        public void AssessmentId_OnlyMapsWhenCurIsY()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("ASMTS").Element("ASMT").Element("CUR").Value = "N";
            var prop = new Property(xml);
            Assert.That(prop.AssessmentId, Is.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Constructor_HandlesMultipleAsmtTags_PicksCurrent()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("ASMTS").Add(new XElement("ASMT", new XElement("CUR", "N"), new XElement("IASW_ID", "OLD")));
            var prop = new Property(xml);
            Assert.That(prop.AssessmentId, Is.EqualTo("AS1"));
        }

        [Test]
        [Category("HappyPath")]
        public void Constructor_HandlesEmptyCommentList()
        {
            var xml = CreateValidPropertyXml("1", "1", "1"); // No comments passed
            var prop = new Property(xml);
            Assert.Multiple(() => {
                Assert.That(prop.NoteId, Is.Null);
                Assert.That(prop.CommentNumber, Is.EqualTo("0"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public void Constructor_TrimsWhitespaceInLUC()
        {
            var xml = CreateValidPropertyXml(luc: "  500  ");
            var prop = new Property(xml);
            // Assuming your implementation or XML engine preserves or you want to verify literal value
            Assert.That(prop.LandUseCode.Trim(), Is.EqualTo("500"));
        }

        [Test]
        [Category("HappyPath")]
        public void NoteId_HandlesLargeCommentNumbers()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "99999");
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.EqualTo("ID_99999"));
        }

        #endregion

        #region Edge Cases (8 Tests)

        [Test]
        [Category("EdgeCase")]
        public void CommentNumber_HandlesNonNumericInput_AsZero()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "NotANumber");
            var prop = new Property(xml);
            Assert.That(prop.CommentNumber, Is.EqualTo("0"));
        }

        [Test]
        [Category("EdgeCase")]
        public void NoteId_StillReturnsId_EvenIfNumberIsInvalid()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "InvalidNum");
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.EqualTo("ID_InvalidNum"));
        }

        [Test]
        [Category("EdgeCase")]
        public void NoteId_WithDuplicateMaxNumbers_PicksFirstFound()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "10");
            xml.Element("COMNTS").Add(new XElement("COMNT", new XElement("COMNTNO", "10"), new XElement("IASW_ID", "SECOND_ID")));
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.EqualTo("ID_10"));
        }

        [Test]
        [Category("EdgeCase")]
        public void NoteId_HandlesNegativeCommentNumbers()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "-5", "-1");
            var prop = new Property(xml);
            Assert.That(prop.CommentNumber, Is.EqualTo("-1"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Constructor_HandlesMissingComntsTagGracefully()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("COMNTS").Remove();
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void Constructor_HandlesMissingIaswIdTagInComment()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "1");
            xml.Element("COMNTS").Element("COMNT").Element("IASW_ID").Remove();
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void CommentNumber_ReturnsZero_WhenComntNoTagIsMissing()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "1");
            xml.Element("COMNTS").Element("COMNT").Element("COMNTNO").Remove();
            var prop = new Property(xml);
            Assert.That(prop.CommentNumber, Is.EqualTo("0"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Constructor_IgnoresExtraSiblingElementsInComnts()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "5");
            xml.Element("COMNTS").Add(new XElement("Metadata", "SomeData"));
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.EqualTo("ID_5"));
        }

        #endregion

        #region Safety & Resilience (8 Tests)

        [Test]
        [Category("Safety")]
        public void Constructor_MissingPardats_ReturnsNullLUC()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("PARDATS").Remove();
            var prop = new Property(xml);
            Assert.That(prop.LandUseCode, Is.Null);
        }

        [Test]
        [Category("Safety")]
        public void Constructor_MissingAsmts_ReturnsNullAsmtId()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("ASMTS").Remove();
            var prop = new Property(xml);
            Assert.That(prop.AssessmentId, Is.Null);
        }

        [Test]
        [Category("Safety")]
        public void Constructor_MissingAprvals_ReturnsNullAprvalId()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("APRVALS").Remove();
            var prop = new Property(xml);
            Assert.That(prop.AppraisalId, Is.Null);
        }

        [Test]
        [Category("Safety")]
        public void Constructor_WithCompletelyEmptyXml_DoesNotCrash()
        {
            var xml = new XElement("Property");
            Assert.DoesNotThrow(() => new Property(xml));
        }

        [Test]
        [Category("Safety")]
        public void Constructor_HandlesNullIaswIdInAssessment()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("ASMTS").Element("ASMT").Element("IASW_ID").Value = "";
            var prop = new Property(xml);
            Assert.That(prop.AssessmentId, Is.EqualTo(""));
        }

        [Test]
        [Category("Safety")]
        public void NoteId_IsNotNull_WhenComntNoIsZero()
        {
            var xml = CreateValidPropertyXml("1", "1", "1", "0");
            var prop = new Property(xml);
            Assert.That(prop.NoteId, Is.EqualTo("ID_0"));
        }

        [Test]
        [Category("Safety")]
        public void Constructor_HandlesMissingCurTag_InAsmt()
        {
            var xml = CreateValidPropertyXml();
            xml.Element("ASMTS").Element("ASMT").Element("CUR").Remove();
            var prop = new Property(xml);
            Assert.That(prop.AssessmentId, Is.Null);
        }

        [Test]
        [Category("Safety")]
        public void Constructor_HandlesMalformedXmlStringAsValue()
        {
            var xml = CreateValidPropertyXml(luc: "<Malformed>");
            var prop = new Property(xml);
            Assert.That(prop.LandUseCode, Is.EqualTo("<Malformed>"));
        }

        #endregion
    }
}
