using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml.Linq;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.DTOs;

namespace OPAOWebService.Tests.Models.DTOs
{
    [TestFixture]
    public class PropertyPrivateMethodsTests
    {
        private Property _propertyInstance;
        private List<XElement> _sampleCommentList;

        [SetUp]
        public void SetUp()
        {
            // Initialize an empty Property instance using a minimal valid XML node
            var minimalXml = new XElement("ChildNode",
                new XElement("PARDATS", new XElement("PARDAT", new XElement("LUC", "101")))
            );
            _propertyInstance = new Property(minimalXml);

            // Prepare a sample internal CommentList
            _sampleCommentList = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "10"), new XElement("IASW_ID", "ID-10")),
                new XElement("COMNT", new XElement("COMNTNO", "30"), new XElement("IASW_ID", "ID-30")),
                new XElement("COMNT", new XElement("COMNTNO", "20"), new XElement("IASW_ID", "ID-20"))
            };
        }

        [Test]
        public void MaxCommentNumber_WithValidInternalList_ReturnsHighestInteger()
        {
            // Arrange - Force inject values into the hidden non-public 'CommentList' field via reflection
            SetHiddenField(_propertyInstance, "CommentList", _sampleCommentList);

            // Act - Invoke the private method via reflection
            var result = InvokePrivateMethod<int>(_propertyInstance, "MaxCommentNumber");

            // Assert
            result.Should().Be(30);
        }

        [Test]
        public void GetCommentNumber_WithValidInternalList_ReturnsHighestValueAsString()
        {
            // Arrange
            SetHiddenField(_propertyInstance, "CommentList", _sampleCommentList);

            // Act
            var result = InvokePrivateMethod<string>(_propertyInstance, "GetCommentNumber");

            // Assert
            result.Should().Be("30");
        }

        [Test]
        public void GetNoteId_WhenNoteIdIsEmpty_CalculatesAndReturnsIaswIdOfMaxComment()
        {
            // Arrange
            _propertyInstance.NoteId = null; // Clear out constructor side effects
            SetHiddenField(_propertyInstance, "CommentList", _sampleCommentList);

            // Act
            var result = InvokePrivateMethod<string>(_propertyInstance, "GetNoteId");

            // Assert
            result.Should().Be("ID-30");
            _propertyInstance.NoteId.Should().Be("ID-30"); // Verify value cached internally
        }

        [Test]
        public void GetNoteId_WhenNoteIdIsAlreadyPopulated_BypassesXmlLoopAndReturnsExistingValue()
        {
            // Arrange
            _propertyInstance.NoteId = "PRE-EXISTING-ID";

            // Provide a list that would explode if evaluated to verify it gets skipped completely
            var brokenList = new List<XElement> { new XElement("INVALID") };
            SetHiddenField(_propertyInstance, "CommentList", brokenList);

            // Act
            var result = InvokePrivateMethod<string>(_propertyInstance, "GetNoteId");

            // Assert
            result.Should().Be("PRE-EXISTING-ID");
        }

        #region Reflection Helpers

        private static void SetHiddenField(object instance, string fieldName, object value)
        {
            var fieldInfo = instance.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            if (fieldInfo == null)
            {
                // Fall back to automatic property backing field tracking if necessary
                fieldInfo = instance.GetType().GetField($"<{fieldName}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
            }
            fieldInfo?.SetValue(instance, value);
        }

        private static T InvokePrivateMethod<T>(object instance, string methodName)
        {
            var methodInfo = instance.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            if (methodInfo == null)
            {
                throw new ArgumentException($"Private method '{methodName}' not found on type {instance.GetType().Name}");
            }
            return (T)methodInfo.Invoke(instance, null)!;
        }

        #endregion
    }
}
