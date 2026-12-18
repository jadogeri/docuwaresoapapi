using System;
using System.Collections.Generic;
using System.Xml.Linq;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Infrastructure.Extensions;

namespace OPAOWebService.Tests.Infrastructure.Extensions
{
    [TestFixture]
    public class XmlExtensionsTests
    {
        #region Happy Path Tests (4)

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_ValidComments_ReturnsParsedIntegers()
        {
            // Arrange
            var comments = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "5")),
                new XElement("COMNT", new XElement("COMNTNO", "12")),
                new XElement("COMNT", new XElement("COMNTNO", "42"))
            };

            // Act
            var result = comments.GetCommentNumbers();

            // Assert
            result.Should().BeEquivalentTo(new List<int> { 5, 12, 42 }, options => options.WithStrictOrdering());
        }

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_EmptyCollection_ReturnsEmptyList()
        {
            // Arrange
            var comments = new List<XElement>();

            // Act
            var result = comments.GetCommentNumbers();

            // Assert
            result.Should().BeEmpty();
        }

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumbers_MixedValidAndZeroValues_ParsesZeroCorrectly()
        {
            // Arrange
            var comments = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "0")),
                new XElement("COMNT", new XElement("COMNTNO", "99"))
            };

            // Act
            var result = comments.GetCommentNumbers();

            // Assert
            result.Should().BeEquivalentTo(new List<int> { 0, 99 });
        }

        #endregion

        #region Edge Case Tests (4)

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_FiltersOutElementsWithWrongName()
        {
            // Arrange
            var comments = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "1")),
                new XElement("WRONGNAME", new XElement("COMNTNO", "2")), // Should be ignored
                new XElement("COMNT", new XElement("COMNTNO", "3"))
            };

            // Act
            var result = comments.GetCommentNumbers();

            // Assert
            result.Should().BeEquivalentTo(new List<int> { 1, 3 });
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_SkipsCommentsMissingComntNoElement()
        {
            // Arrange
            var comments = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "10")),
                new XElement("COMNT"), // Missing <COMNTNO> completely
                new XElement("COMNT", new XElement("COMNTNO", "20"))
            };

            // Act
            var result = comments.GetCommentNumbers();

            // Assert
            result.Should().BeEquivalentTo(new List<int> { 10, 20 });
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCommentNumbers_WhitespaceComntNo_ThrowsFormatException()
        {
            // Arrange
            var comments = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "   "))
            };

            // Act & Assert
            // Because production uses IsNullOrEmpty, "   " slips through to int.Parse
            Assert.Throws<FormatException>(() => comments.GetCommentNumbers());
        }


        #endregion

        #region Exception Case Tests (3)

        [Test]
        [Category("ExceptionCase")]
        public void GetCommentNumbers_NullCollectionPassed_ThrowsArgumentNullException()
        {
            // Arrange
            IEnumerable<XElement> nullList = null!;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => nullList.GetCommentNumbers());
        }

        [Test]
        [Category("ExceptionCase")]
        public void GetCommentNumbers_MalformedIntegerString_ThrowsFormatException()
        {
            // Arrange
            var comments = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "NotAnInteger"))
            };

            // Act & Assert
            // Because the extension method forces immediate evaluation with ToList(), 
            // the FormatException from int.Parse is thrown during execution.
            Assert.Throws<FormatException>(() => comments.GetCommentNumbers());
        }

        #endregion
    }
}
