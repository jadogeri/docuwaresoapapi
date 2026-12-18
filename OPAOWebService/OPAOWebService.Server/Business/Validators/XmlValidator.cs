using OPAOWebService.Server.Business.Validators.Interfaces;
using System;
using System.Xml.Linq;

namespace OPAOWebService.Server.Business.Validators
{
    /// <summary>
    /// Validates whether a provided string is a correctly formatted XML document.
    /// Implements IValidationError to track specific failure messages.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> XmlValidator.cs</para>
    /// </remarks>
    public class XmlValidator : BaseValidator, IValidationError
    {
        private string? _xmlString;

        /// <summary>
        /// Initializes a new instance of the <see cref="XmlValidator"/> class.
        /// </summary>
        public XmlValidator() { }

        /// <inheritdoc />
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// Injects the XML string to be validated.
        /// </summary>
        /// <param name="xml">The raw XML string to validate.</param>
        public void SetXmlString(string? xml)
        {
            this._xmlString = xml;
        }

        /// <summary>
        /// Attempts to parse the string using LINQ to XML.
        /// Returns true if valid, false if the string is null, empty, or malformed.
        /// </summary>
        /// <returns><see langword="true"/> if the XML is well-formed; otherwise, <see langword="false"/>.</returns>
        public override bool IsValid()
        {
            if (_xmlString is null)
            {
                ErrorMessage = "Error: XML string is null.";
                return false;
            }

            try
            {
                XElement.Parse(_xmlString);
                ErrorMessage = string.Empty;
                return true;
            }
            catch (System.Xml.XmlException)
            {
                ErrorMessage = $"Error: Server null response {Environment.NewLine}" +
                               $"Description: Transaction xml response from iasworld returned null as Response {Environment.NewLine}";
                return false;
            }
        }
    }
}
