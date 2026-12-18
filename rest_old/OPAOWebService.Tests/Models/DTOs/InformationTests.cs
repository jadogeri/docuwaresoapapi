using System;
using System.Collections.Generic;
using NUnit.Framework;
using System.Xml.Linq;
using OPAOWebService.Server.Models.DTOs;

namespace OPAOWebService.Tests.Models.DTOs
{
    [TestFixture]
    internal class InformationTests
    {
        private XElement CreateValidXml(string parid = "P1", string trans = "10", string owner = "DOE", string msg = "Success", string taxyr = "2025") =>
            new XElement("Record",
                new XElement("PARID", parid),
                new XElement("DATE", "2025-01-01"),
                new XElement("TRANS_ID", trans),
                new XElement("OWNER", owner),
                new XElement("MSG", msg),
                new XElement("TAXYR", taxyr));

        #region Happy Paths 

        [Test]
        [Category("HappyPath")]
        [TestCase("0")]
        [TestCase("0")] // Testing consistency of zero
        [TestCase("0")]
        public void IsLocked_WhenTransIdIsZero_ReturnsFalse(string transId)
        {
            var information = new Information { TransactionId = transId };
            Assert.That(information.IsLocked(), Is.False);
        }

        [Test]
        [Category("HappyPath")]
        [TestCase("1")]
        [TestCase("999")]
        [TestCase("5000")]
        public void IsLocked_WhenTransIdIsNonZero_ReturnsTrue(string transId)
        {
            var information = new Information { TransactionId = transId };
            Assert.That(information.IsLocked(), Is.True);
        }

        [Test]
        [Category("HappyPath")]
        [TestCase("PAR1", "10", "OWNER1")]
        [TestCase("PAR2", "20", "OWNER2")]
        [TestCase("PAR3", "30", "OWNER3")]
        public void XmlConstructor_ValidXml_MapsAllProperties(string parid, string trans, string owner)
        {
            var xml = CreateValidXml(parid, trans, owner);
            var information = new Information(xml);
            Assert.Multiple(() =>
            {
                Assert.That(information.ParcelId, Is.EqualTo(parid));
                Assert.That(information.TransactionId, Is.EqualTo(trans));
                Assert.That(information.Owner, Is.EqualTo(owner));
            });
        }

        [Test]
        [Category("HappyPath")]
        [TestCase("P1", "T1", "2024")]
        [TestCase("P2", "T2", "2025")]
        [TestCase("P3", "T3", "2026")]
        public void ParameterizedConstructor_MapsAllArgsCorrectly(string p, string t, string yr)
        {
            var information = new Information(p, "2025-01-01", t, "Own", "Message", yr);
            Assert.That(information.ParcelId, Is.EqualTo(p));
            Assert.That(information.TransactionId, Is.EqualTo(t));
            Assert.That(information.TaxYear, Is.EqualTo(yr));
        }

        [Test]
        [Category("HappyPath")]
        [TestCase("2025-12-31")] // Future Date
        [TestCase("1900-01-01")] // Past Date
        [TestCase("01/01/2025")] // Slash format
        [TestCase("20250101")]   // Continuous format
        [TestCase("Today")]      // String description
        public void XmlConstructor_VariousDateFormats_MapsCorrectValue(string dateValue)
        {
            var xml = CreateValidXml();
            xml.Element("DATE").Value = dateValue;
            var information = new Information(xml);
            Assert.That(information.Date, Is.EqualTo(dateValue));
        }

        [Test]
        [Category("HappyPath")]
        [TestCase("9223372036854775807")] // Max Int64
        [TestCase("2147483647")]         // Max Int32
        [TestCase("0.1")]                // Decimal
        [TestCase("1,000")]              // With Comma
        [TestCase("10.00")]              // Fixed point
        public void IsLocked_WithLargeOrFormattedNumbers_ReturnsTrue(string transId)
        {
            var information = new Information { TransactionId = transId };
            Assert.That(information.IsLocked(), Is.True);
        }


        #endregion

        #region Edge Cases 

        [Test]
        [Category("EdgeCase")]
        [TestCase("TX_100")]
        [TestCase("-1")]
        [TestCase(" ")] // Space is not "0", so should be true
        public void IsLocked_WhenTransIdIsAlphaNumericOrNegative_ReturnsTrue(string transId)
        {
            var information = new Information { TransactionId = transId };
            Assert.That(information.IsLocked(), Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        [TestCase("  JOE  ")]
        [TestCase("\tTAB\t")]
        [TestCase("\nLINE\n")]
        public void XmlConstructor_WithWhitespace_PreservesFormatting(string inputName)
        {
            var xml = CreateValidXml();
            xml.Element("OWNER").Value = inputName;
            var information = new Information(xml);
            Assert.That(information.Owner, Is.EqualTo(inputName));
        }

        [Test]
        [Category("EdgeCase")]
        [TestCase("00")]
        [TestCase("0.0")]
        [TestCase("zero")]
        public void IsLocked_WhenTransIdIsNotExactlySingleZero_ReturnsTrue(string transId)
        {
            var information = new Information { TransactionId = transId };
            Assert.That(information.IsLocked(), Is.True);
        }

        [Test]
        [Category("EdgeCase")]
        [TestCase(1000)]
        [TestCase(10000)]
        [TestCase(100000)]
        public void XmlConstructor_LargeData_HandlesLongStrings(int size)
        {
            string longStr = new string('A', size);
            var xml = CreateValidXml();
            xml.Element("MSG").Value = longStr;
            var information = new Information(xml);
            Assert.That(information.Message.Length, Is.EqualTo(size));
        }


        [Test]
        [Category("EdgeCase")]
        [TestCase("O'Brien")]        // Single Quote
        [TestCase("Smith-Jones")]    // Hyphen
        [TestCase("García")]         // Accents/Unicode
        [TestCase("株式会社")]        // CJK Characters
        [TestCase("👤 User")]        // Emojis
        public void XmlConstructor_ComplexOwnerNames_PreservesCharacters(string ownerName)
        {
            var xml = CreateValidXml();
            xml.Element("OWNER").Value = ownerName;
            var information = new Information(xml);
            Assert.That(information.Owner, Is.EqualTo(ownerName));
        }

        [Test]
        [Category("EdgeCase")]
        [TestCase("<XML>Inside</XML>")] // Nested tags as string
        [TestCase("Line1\r\nLine2")]   // Newlines
        [TestCase("Double \"\" Quote")] // Double quotes
        [TestCase("C:\\Path\\File")]    // Backslashes
        [TestCase("   ")]               // Only spaces
        public void XmlConstructor_SpecialStringCharacters_MapsRawText(string message)
        {
            var xml = CreateValidXml();
            xml.Element("MSG").Value = message;
            var information = new Information(xml);
            Assert.That(information.Message, Is.EqualTo(message));
        }


        #endregion

        #region Exception Cases 

        [Test]
        [Category("ResilienceCase")]
        [TestCase("TRANS_ID")]
        [TestCase("OWNER")]
        [TestCase("TAXYR")]
        public void XmlConstructor_MissingRequiredElements_DoesNotThrow(string elementToRemove)
        {
            var xml = CreateValidXml();
            xml.Element(elementToRemove)?.Remove();

            // We expect the constructor to succeed even if elements are missing
            var information = new Information(xml);

            Assert.That(information, Is.Not.Null, "Information object should still be created.");
        }

        [Test]
        [Category("ResilienceCase")]
        [TestCase("trans_id")] // Lowercase
        [TestCase("TransactionId")]  // Pascal
        [TestCase("TRANSID")]  // Missing underscore
        public void XmlConstructor_WrongCasingOrFormat_SetsDefaultValues(string wrongTag)
        {
            var xml = new XElement("Record", new XElement(wrongTag, "10"));
            var information = new Information(xml);

            // If tags are wrong/missing, properties should just be null or 0

            Assert.That(information.TransactionId, Is.Null, "TransId should be zero if tag name is wrong.");

        }

        [Test]
        [Category("ResilienceCase")]
        public void XmlConstructor_NullInput_ThrowsArgumentNullException()
        {
            // Act & Assert
            // We wrap the constructor call in a lambda () => ...
            Assert.Throws<ArgumentNullException>(() => new Information(null));
        }

        [Test]
        [Category("ResilienceCase")]
        [TestCase("DATE")]
        [TestCase("MSG")]
        [TestCase("TRANS_ID")]
        public void XmlConstructor_EmptyXElement_PropertiesAreEmpty(string requiredElement)
        {
            var xml = new XElement("Record");
            var information = new Information(xml);

            // Accessing properties shouldn't throw NullRef anymore
            Assert.DoesNotThrow(() => { var val = information.Message; });
            Assert.That(information.Message, Is.Null);
        }

        [Test]
        [Category("ResilienceCase")]
        [TestCase("Record")]
        [TestCase("Data")]
        [TestCase("Records")]
        public void XmlConstructor_InvalidRootOrStructure_DoesNotCrash(string rootName)
        {
            var xml = new XElement(rootName);

            // The service should stay alive even if the XML structure is unexpected
            Assert.DoesNotThrow(() => new Information(xml));
        }


        #endregion
    }
}
