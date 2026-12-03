using System;
using System.Xml.Linq;
using OPAOWebService.Models.Entities;
using OPAOWebService.Models.Entities.Interfaces;

namespace OPAOWebService.Models.DataContracts
{
    /// <summary>
    /// Base class for XML transaction structures containing shared PRC header details.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 1-DEC-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> Transaction.cs</para>
    /// </remarks>
    public abstract class Transaction : IXElement
    {
        /// <summary>Gets or sets the Parcel ID for the transaction.</summary>
        public string ParcelId { get; set; }

        /// <summary>Gets or sets the Tax Year for the transaction.</summary>
        public int TaxYear { get; set; }

        /// <summary>Gets the transaction type name for the TRANS_NAME element.</summary>
        protected abstract string TransName { get; }

        protected Transaction(string parcelId, int taxYear)
        {
            ParcelId = parcelId;
            TaxYear = taxYear;
        }

        /// <summary>
        /// Converts the transaction data into a formatted XML string.
        /// </summary>
        public string ToXmlString()
        {
            return ToXElement().ToString();
        }

        /// <summary>
        /// Generates the full PRC <see cref="XElement"/> structure.
        /// </summary>
        public virtual XElement ToXElement()
        {
            return new XElement("PRC",
                new XAttribute("version", 1.2),
                new XElement("INFO",
                    new XElement("TRANS_ID", 0),
                    new XElement("TRANS_NAME", TransName),
                    new XElement("PARAMETERS",
                        new XElement("PARID", ParcelId),
                        new XElement("JUR", 9),
                        new XElement("TAXYR", TaxYear)
                    )
                ),
                BuildPropertyElement()
            );
        }

        /// <summary>
        /// Builds the transaction-specific PROPERTY element.
        /// </summary>
        protected abstract XElement BuildPropertyElement();
    }

}
