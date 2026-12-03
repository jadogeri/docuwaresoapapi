using System;
using System.Xml.Linq;

namespace OPAOWebService.Models.DataContracts
{
    /// <summary>
    /// Handles the formatting and generation of XML transaction structures for property data.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 20-MAR-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TransactionFormat.cs</para>
    /// </remarks>
    public class TransactionFormat
    {
        /// <summary>Gets or sets the transaction instance to format.</summary>
        public Transaction Transaction { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="TransactionFormat"/> class.
        /// </summary>
        /// <param name="transaction">The transaction to format into XML.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="transaction"/> is <c>null</c>.</exception>
        public TransactionFormat(Transaction transaction)
        {
            Transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
        }

        /// <summary>
        /// Converts the transaction data into a formatted XML string.
        /// </summary>
        /// <returns>A string representation of the XML transaction.</returns>
        public string ToXmlString()
        {
            return ToXElement().ToString();
        }

        /// <summary>
        /// Generates an <see cref="XElement"/> containing the full PRC transaction structure.
        /// </summary>
        /// <returns>An <see cref="XElement"/> representing the "PRC" root node and its children.</returns>
        public XElement ToXElement()
        {
            return Transaction.ToXElement();
        }
    }
}
