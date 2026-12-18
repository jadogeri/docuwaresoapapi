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
    public class PropertySpecificLineTests
    {
        #region Lines 39-43 Coverage Tests (Field Initialization & Null Coalescing)

        [Test]
        [Category("HappyPath")]
        public void Constructor_WithAllElementsPresent_SuccessfullyExtractsValues()
        {
            // Arrange - Covers the positive evaluation paths of lines 39-43
            var xml = new XElement("ChildNode",
                new XElement("PARDATS", new XElement("PARDAT", new XElement("LUC", "RES"))),
                new XElement("APRVALS", new XElement("APRVAL", new XElement("IASW_ID", "APR-100"))),
                new XElement("ASMTS",
                    new XElement("ASMT", new XElement("CUR", "N"), new XElement("IASW_ID", "ASMT-OLD")),
                    new XElement("ASMT", new XElement("CUR", "Y"), new XElement("IASW_ID", "ASMT-NEW"))
                )
            );

            // Act
            var property = new Property(xml);

            // Assert
            property.LandUseCode.Should().Be("RES");
            property.AppraisalId.Should().Be("APR-100");
            property.AssessmentId.Should().Be("ASMT-NEW");
        }

        [Test]
        [Category("EdgeCase")]
        public void Constructor_WithPartiallyMissingElements_EvaluatesNullSafeOperatorsSuccessfully()
        {
            // Arrange - Covers safe-navigation (?) branch options for lines 39-43
            var xml = new XElement("ChildNode",
                new XElement("PARDATS", new XElement("PARDAT")), // Missing LUC
                new XElement("APRVALS"),                         // Missing APRVAL entirely
                new XElement("ASMTS",
                    new XElement("ASMT", new XElement("CUR", "N"), new XElement("IASW_ID", "ASMT-OLD")) // No matching 'Y'
                )
            );

            // Act
            var property = new Property(xml);

            // Assert
            property.LandUseCode.Should().BeNull();
            property.AppraisalId.Should().BeNull();
            property.AssessmentId.Should().BeNull();
        }

        #endregion

        #region Line 92 Coverage Tests (GetCommentNumber Method Execution)

        [Test]
        [Category("HappyPath")]
        public void GetCommentNumber_Method_ExecutesStringConversionLineSuccessfully()
        {
            // Arrange - Build a property instance safely
            var minimalXml = new XElement("ChildNode");
            var property = new Property(minimalXml);

            // Inject mock values directly into the unassigned CommentList object array stream
            var commentList = new List<XElement>
            {
                new XElement("COMNT", new XElement("COMNTNO", "45"))
            };
            SetPrivateFieldOrProperty(property, "CommentList", commentList);

            // Act - Execute private GetCommentNumber method via reflection to cover line 92
            var result = InvokePrivateMethod<string>(property, "GetCommentNumber");

            // Assert
            result.Should().Be("45");
        }

        #endregion

        #region Reflection Infrastructure Helpers

        private static void SetPrivateFieldOrProperty(object instance, string name, object value)
        {
            var type = instance.GetType();

            // Try matching instance fields directly first
            var fieldInfo = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            if (fieldInfo != null)
            {
                fieldInfo.SetValue(instance, value);
                return;
            }

            // Fallback for compiler generated automatic properties backing fields
            var backingFieldInfo = type.GetField($"<{name}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
            if (backingFieldInfo != null)
            {
                backingFieldInfo.SetValue(instance, value);
                return;
            }

            // Fallback for explicitly non-public tracking properties
            var propInfo = type.GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance);
            propInfo?.SetValue(instance, value, null);
        }

        private static T InvokePrivateMethod<T>(object instance, string methodName)
        {
            var methodInfo = instance.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            if (methodInfo == null)
            {
                throw new ArgumentException($"Private method '{methodName}' was not found.");
            }
            return (T)methodInfo.Invoke(instance, null)!;
        }

        #endregion
    }
}
