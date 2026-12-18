
using NUnit.Framework;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Linq;
using System.Xml.Linq;

namespace OPAOWebService.Tests.Models.Entities
{
    [TestFixture]
    public class NoteTests
    {
        #region Happy Path Tests (8)

        [Test, Category("HappyPath")]
        public void Test1_BasicInitialization_SetsPropertiesCorrectly()
        {
            var note = new Note("p123", "this is a comment", "10", "ID001");
            Assert.Multiple(() => {
                Assert.That(note.ParcelId, Is.EqualTo("P123")); // Forced Uppercase
                Assert.That(note.Comment, Is.EqualTo("THIS IS A COMMENT")); // Forced Uppercase
                Assert.That(note.CommentNo, Is.EqualTo("10"));
            });
        }

        [Test, Category("HappyPath")]
        public void Test2_ToXElement_ReturnsRootComntsNode()
        {
            var note = new Note("P1", "TEST", "1", "ID1");
            var xml = note.ToXElement();
            Assert.That(xml.Name.LocalName, Is.EqualTo("COMNTS"));
        }

        [Test]
        public void Test3_SingleChunk_GeneratesOneComntNode()
        {
            var note = new Note("P1", "Short comment", "100", "ID1");
            var xml = note.ToXElement();
            Assert.That(xml.Elements("COMNT").Count(), Is.EqualTo(1));
        }

        [Test, Category("HappyPath")]
        public void Test4_CommentNo_IncrementsCorrectly()
        {
            var note = new Note("P1", new string('A', 81), "100", "ID1"); // Forces 2 chunks
            var xml = note.ToXElement();
            var secondNodeNo = xml.Elements("COMNT").Last().Element("COMNTNO")?.Value;
            Assert.That(secondNodeNo, Is.EqualTo("102"));
        }

        [Test, Category("HappyPath")] public void Test5_UppercaseConversion_WorksOnCtor() => AssertNoteProperties("abc", "ABC", "lower", "LOWER");
        [Test, Category("HappyPath")] public void Test6_JurValue_IsAlwaysNine() => AssertXmlNodeValue("P1", "C", "1", "9", "JUR");
        [Test, Category("HappyPath")] public void Test7_WhoValue_IsAlwaysDocuware() => AssertXmlNodeValue("P1", "C", "1", "DOCUWARE", "WHO");
        [Test, Category("HappyPath")] public void Test8_CodeValue_IsAlwaysDW() => AssertXmlNodeValue("P1", "C", "1", "DW", "CODE");

        #endregion

        #region Edge Case Tests (8)

        [Test, Category("EdgeCase")]
        public void Test9_Exact80Chars_GeneratesSingleNode()
        {
            var note = new Note("P1", new string('A', 80), "10", "ID1");
            Assert.That(note.ToXElement().Elements("COMNT").Count(), Is.EqualTo(1));
        }

        [Test, Category("EdgeCase")]
        public void Test10_Exactly160Chars_GeneratesTwoNodes()
        {
            var note = new Note("P1", new string('A', 160), "10", "ID1");
            Assert.That(note.ToXElement().Elements("COMNT").Count(), Is.EqualTo(2));
        }

        [Test, Category("EdgeCase")]
        public void Test11_EmptyComment_GeneratesZeroNodes()
        {
            var note = new Note("P1", "", "10", "ID1");
            Assert.That(note.ToXElement().Elements("COMNT").Count(), Is.EqualTo(0));
        }

        [Test, Category("EdgeCase")]
        public void Test12_VeryLongComment_ChunksCorrectly()
        {
            var note = new Note("P1", new string('A', 800), "1", "ID1"); // 10 chunks
            Assert.That(note.ToXElement().Elements("COMNT").Count(), Is.EqualTo(10));
        }

        [Test, Category("EdgeCase")] public void Test13_SpecialCharsInComment_Preserved() => AssertXmlNodeValue("P1", "TEST!@#", "1", "TEST!@#", "COMNT");
        [Test, Category("EdgeCase")] public void Test14_NumericParcelId_Handled() => AssertNoteProperties("12345", "12345", "C", "C");
        [Test, Category("EdgeCase")] public void Test15_MaximumSequenceNumber_Handled() => AssertXmlNodeValue("P1", "C", "999999", "1000000", "COMNTNO");
        [Test, Category("EdgeCase")] public void Test16_LargeIaswId_Handled() => AssertXmlNodeValue("P1", "C", "1", "VERY_LONG_ID_123456789", "IASW_ID");

        #endregion

        #region Exception/Error Case Tests (8)

        [Test, Category("ExceptionCase")]
        public void Test17_NullParcelId_ThrowsException()
        {
            Assert.Throws<NullReferenceException>(() => new Note(null, "Comment", "1", "ID"));
        }

        [Test, Category("ExceptionCase")]

        public void Test18_NullComment_ThrowsException()
        {
            Assert.Throws<NullReferenceException>(() => new Note("P1", null, "1", "ID"));
        }

        [Test, Category("ExceptionCase")]

        public void Test19_NonNumericCommentNo_ThrowsOnToXElement()
        {
            var note = new Note("P1", "Comment", "ABC", "ID");
            Assert.Throws<FormatException>(() => note.ToXElement());
        }

        [Test, Category("ExceptionCase")]

        public void Test20_LargeNegativeCommentNo_HandledByParse()
        {
            var note = new Note("P1", "C", "-50", "ID");
            var xml = note.ToXElement();
            Assert.That(xml.Elements("COMNT").First().Element("COMNTNO")?.Value, Is.EqualTo("-49"));
        }

        [Test, Category("ExceptionCase")]
        public void Test21_OverflowCommentNo_ThrowsOnToXElement() => AssertNoteThrows<OverflowException>("P1", "C", "9999999999999999", "ID");
        [Test, Category("ExceptionCase")]
        public void Test22_EmptyIaswId_AllowedButCheckNode() => AssertXmlNodeValue("P1", "C", "1", "", "IASW_ID");
        [Test, Category("ExceptionCase")]
        public void Test23_WhitespaceCommentNo_Throws() => AssertNoteThrows<FormatException>("P1", "C", "  ", "ID");
        [Test, Category("ExceptionCase")]
        public void Test24_NullCommentNo_ThrowsOnToXElement()
        {
            var note = new Note();
            note.CommentNo = null;
            Assert.Throws<ArgumentNullException>(() => note.ToXElement());
        }

        #endregion

        #region Helpers

        private void AssertNoteProperties(string pIn, string pOut, string cIn, string cOut)
        {
            var note = new Note(pIn, cIn, "1", "ID");
            Assert.That(note.ParcelId, Is.EqualTo(pOut));
            Assert.That(note.Comment, Is.EqualTo(cOut));
        }

        private void AssertXmlNodeValue(string p, string c, string cNo, string expected, string nodeName)
        {
            var note = new Note(p, c, cNo, "ID1");
            if (nodeName == "IASW_ID") note.IaswId = expected; // Override for specific test

            var xml = note.ToXElement();
            var value = xml.Element("COMNT")?.Element(nodeName)?.Value;
            Assert.That(value, Is.EqualTo(expected));
        }

        private void AssertNoteThrows<T>(string p, string c, string cNo, string id) where T : Exception
        {
            var note = new Note(p, c, cNo, id);
            Assert.Throws<T>(() => note.ToXElement());
        }

        #endregion
    }
}
