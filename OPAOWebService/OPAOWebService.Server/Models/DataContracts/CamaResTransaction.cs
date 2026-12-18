using System.Xml.Linq;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Server.Models.DataContracts
{
    /// <summary>
    /// Represents a residential CAMA (<c>CAMA_RES</c>) XML transaction containing appraisal, assessment, note, and owner data.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 01-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> CamaResTransaction.cs</para>
    /// </remarks>
    public class CamaResTransaction : Transaction
    {
        /// <summary>Gets or sets the appraisal entity data.</summary>
        public Appraisal Appraisal { get; set; }

        /// <summary>Gets or sets the assessment entity data.</summary>
        public Assessment Assessment { get; set; }

        /// <summary>Gets or sets the note entity data.</summary>
        public Note Note { get; set; }

        /// <summary>Gets or sets the owner entity data.</summary>
        public Owner Owner { get; set; }

        /// <inheritdoc />
        protected override string TransName => TransactionNames.CAMA_RES;

        /// <summary>
        /// Initializes a new instance of the <see cref="CamaResTransaction"/> class.
        /// </summary>
        /// <param name="parcelId">The target Parcel ID.</param>
        /// <param name="taxYear">The applicable tax year.</param>
        /// <param name="appraisal">The appraisal entity data.</param>
        /// <param name="assessment">The assessment entity data.</param>
        /// <param name="note">The note entity data.</param>
        /// <param name="owner">The owner entity data.</param>
        public CamaResTransaction(
            string parcelId,
            int taxYear,
            Appraisal appraisal,
            Assessment assessment,
            Note note,
            Owner owner) : base(parcelId, taxYear)
        {
            Appraisal = appraisal;
            Assessment = assessment;
            Note = note;
            Owner = owner;
        }

        /// <inheritdoc />
        protected override XElement BuildPropertyElement()
        {
            return new XElement("PROPERTY",
                Appraisal?.ToXElement(),
                Assessment?.ToXElement(),
                Note?.ToXElement(),
                string.IsNullOrEmpty(Owner?.EmailAddress?.Trim()) ? null : Owner.ToXElement()
            );
        }
    }
}
