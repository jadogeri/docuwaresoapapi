using OPAOWebService.Server.Data.Constants;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.DTO.Requests
{
    /// <summary>
    /// Request Object for Cama Residential status request.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> CamaResTransactionRequest.cs</para>
    /// </remarks>
    [DataContract(Namespace = ServiceNamespaces.Requests)] // Tells the SOAP formatter to include this class in the schema
    public class CamaResTransactionRequest : BaseTransactionRequest
    {
        /// <summary>
        /// Gets or sets the code indicating the reason for the assessment update.
        /// </summary>
        [DataMember(Order = 2)]
        public string ReasonCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the updated assessment value for the land.
        /// </summary>
        [DataMember(Order = 3)]
        public int RevisedLand { get; set; }

        /// <summary>
        /// Gets or sets the updated assessment value for the building/improvements.
        /// </summary>
        [DataMember(Order = 4)]
        public int RevisedBldg { get; set; }

        /// <summary>
        /// Gets or sets the total updated assessment value (Land + Building).
        /// </summary>
        [DataMember(Order = 5)]
        public int RevisedTot { get; set; }

        /// <summary>
        /// Gets or sets the specific manual override or process code.
        /// </summary>
        [DataMember(Order = 6)]
        public string ManualCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the specific email address of the owner.
        /// </summary>
        [DataMember(Order = 7)]
        public string EmailAddress { get; set; } = string.Empty;
    }
}
