using System.Xml.Linq;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Server.Models.DataContracts
{
    /// <summary>
    /// Represents a personal property (<c>PERSONAL_PROPERTY</c>) XML transaction containing asset data.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 01-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> PersonalPropertyTransaction.cs</para>
    /// </remarks>
    public class PersonalPropertyTransaction : Transaction
    {
        /// <summary>Gets or sets the asset entity data.</summary>
        public Asset Asset { get; set; }

        /// <inheritdoc />
        protected override string TransName => "PERSONAL_PROPERTY";

        /// <summary>
        /// Initializes a new instance of the <see cref="PersonalPropertyTransaction"/> class.
        /// </summary>
        /// <param name="parcelId">The target Parcel ID.</param>
        /// <param name="taxYear">The applicable tax year.</param>
        /// <param name="asset">The asset entity data.</param>
        public PersonalPropertyTransaction(string parcelId, int taxYear, Asset asset)
            : base(parcelId, taxYear)
        {
            Asset = asset;
        }

        /// <inheritdoc />
        protected override XElement BuildPropertyElement()
        {
            return new XElement("PROPERTY",
                Asset?.ToXElement()
            );
        }
    }
}
