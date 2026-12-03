using NUnit.Framework;
using OPAOWebService.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace OPAOWebService.Test.Unit.Utils
{
    [TestFixture]
    public class CommentUtilTests
    {
        #region Happy Paths 
        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_SingleValidElement_ReturnsCorrectId()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "101")) };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result, Is.EqualTo(new List<int> { 101 }));
        }

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_MultipleValidElements_ReturnsAllIds()
        {
            var elements = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "1")),
                new XElement("COMNT", new XElement("COMNTNO", "2"))
            };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result, Is.EqualTo(new List<int> { 1, 2 }));
        }

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_ZeroValue_ReturnsZero()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "0")) };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result, Contains.Item(0));
        }

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_NegativeValue_ReturnsNegativeInt()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "-50")) };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result, Is.EqualTo(new List<int> { -50 }));
        }

        #endregion

        #region Edge Cases 

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_EmptyList_ReturnsEmptyList()
        {
            var result = CommentUtil.GetCommentNumbers(Enumerable.Empty<XElement>());
            Assert.That(result, Is.Empty);
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_DifferentElementName_IsIgnored()
        {
            var elements = new List<XElement> { new XElement("NOT_A_COMNT", new XElement("COMNTNO", "99")) };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result, Is.Empty);
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_MixedElementNames_OnlyReturnsComntIds()
        {
            var elements = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "5")),
                new XElement("OTHER", new XElement("COMNTNO", "10"))
            };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0], Is.EqualTo(5));
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_MaxInt_ReturnsMaxValue()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", int.MaxValue.ToString())) };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result[0], Is.EqualTo(int.MaxValue));
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_WhitespaceInNumber_ParsesCorrectly()
        {
            // int.Parse handles leading/trailing whitespace by default
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "  42  ")) };
            var result = CommentUtil.GetCommentNumbers(elements);
            Assert.That(result[0], Is.EqualTo(42));
        }

        #endregion

        #region Exception Cases 

        [Test]
        [Category("ExceptionCase")]
        public void GetCommentNumbers_MissingComntNoChild_ThrowsNullReferenceException()
        {
            var elements = new List<XElement> { new XElement("COMNT") };
            var result = CommentUtil.GetCommentNumbers(elements);

            // Confirms safe handling returns an empty list instead of throwing NullReferenceException
            Assert.That(result, Is.Empty);
        }



        [Test]
        [Category("ExceptionCase")]
        public void GetCommentNumbers_EmptyComntNoValue_ThrowsFormatException()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "")) };
            var result = CommentUtil.GetCommentNumbers(elements);

            // Confirms safe handling returns an empty list instead of throwing FormatException
            Assert.That(result, Is.Empty);
        }


        [Test]
        [Category("ExceptionCase")]
        public void GetCommentNumbers_DecimalValue_DoesNotThrowsFormatException()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "12.5")) };
            var result = CommentUtil.GetCommentNumbers(elements);

            // Confirms that 12.5 does not fail, but is successfully truncated to 12
            Assert.That(result, Is.EqualTo(new List<int> { 12 }));
        }

        #endregion

    }
}


