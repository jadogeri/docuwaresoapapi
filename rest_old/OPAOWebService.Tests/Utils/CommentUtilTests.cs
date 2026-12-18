using System;
using System.Collections.Generic;
using System.Xml.Linq;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Utils;

namespace OPAOWebService.Tests.Utils
{
    [TestFixture]
    public class CommentUtilTests
    {
        [Test]
        public void GetCommentNumbers_WithValidXmlElements_ReturnsParsedSequenceNumbers()
        {
            // Arrange
            var commentList0 = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "101")),
                new XElement("COMNT", new XElement("COMNTNO", "102"))
            };

            // Act
            var result = CommentUtil.GetCommentNumbers(commentList0);

            // Assert
            result.Should().HaveCount(2).And.ContainInOrder(101, 102);
        }

        [Test]
        public void GetCommentNumbers_WithNonComntElements_IgnoresThem()
        {
            // Arrange
            var commentList1 = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "101")),
                new XElement("INVALID_TAG", new XElement("COMNTNO", "102"))
            };

            // Act
            var result = CommentUtil.GetCommentNumbers(commentList1);

            // Assert
            result.Should().ContainSingle().Which.Should().Be(101);
        }

        [Test]
        public void GetCommentNumbers_WithMissingOrEmptyComntNo_SkipsElementWithoutCrashing()
        {
            // Arrange
            var commentList2 = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "")),
                new XElement("COMNT")
            };

            // Act
            var result = CommentUtil.GetCommentNumbers(commentList2);

            // Assert
            result.Should().BeEmpty();
        }

        [Test]
        public void GetCommentNumbers_WithMalformedIntegerString_ThrowsFormatException()
        {
            // Arrange
            var commentList3 = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "NotAnInteger"))
            };

            // Act & Assert
            Assert.Throws<FormatException>(() => CommentUtil.GetCommentNumbers(commentList3));
        }

        // ==========================================
        // NEW TESTS ADDED FOR 100% CODE COVERAGE
        // ==========================================

        [Test]
        public void GetCommentNumbers_WithNullCollection_ReturnsEmptyList()
        {
            // Act
            var result = CommentUtil.GetCommentNumbers(null);

            // Assert (Covers: if (commentList == null) return list;)
            result.Should().NotBeNull().And.BeEmpty();
        }

        [Test]
        public void GetCommentNumbers_WithDecimalString_TruncatesAndReturnsInteger()
        {
            // Arrange
            var commentList = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "123.75"))
            };

            // Act
            var result = CommentUtil.GetCommentNumbers(commentList);

            // Assert (Covers: else if (double.TryParse...) and truncation logic)
            result.Should().ContainSingle().Which.Should().Be(123);
        }

        [Test]
        public void GetCommentNumbers_WithDecimalOutsideIntRange_SkipsWithoutAddingToList()
        {
            // Arrange
            var commentList = new List<XElement>
            {
                // Truncated value 3000000000 is larger than int.MaxValue (2147483647)
                new XElement("COMNT", new XElement("COMNTNO", "3000000000.5"))
            };

            // Act
            var result = CommentUtil.GetCommentNumbers(commentList);

            // Assert (Covers: branch boundary check failure when truncated value overflows int)
            result.Should().BeEmpty();
        }

        [Test]
        public void GetCommentNumbers_WithXmlNamespace_MatchesLocalNameCorrectly()
        {
            // Arrange
            XNamespace ns = "http://iasworld.com";
            var commentList = new List<XElement>
            {
                new XElement(ns + "COMNT", new XElement("COMNTNO", "505"))
            };

            // Act
            var result = CommentUtil.GetCommentNumbers(commentList);

            // Assert (Covers: comment.Name.LocalName matching verification)
            result.Should().ContainSingle().Which.Should().Be(505);
        }
    }
}
