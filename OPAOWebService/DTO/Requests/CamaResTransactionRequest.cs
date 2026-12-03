using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web;

namespace OPAOWebService.DTO.Requests
{
    /// <summary>
    /// Request Object for Cama Residential status request.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 01-DEC-2026</para>
    /// <para><strong>Version:</strong> 1.0</para>
    /// <para><strong>File:</strong> CamaResTransactionRequest.cs</para>
    /// </remarks>
    [DataContract] // Tells the SOAP formatter to include this class in the schema
    public class CamaResTransactionRequest : BaseTransactionRequest
    {
        /// <summary>
        /// Gets or sets the code indicating the reason for the assessment update.
        /// </summary>
        [DataMember]
        public string ReasonCode { get; set; }

        /// <summary>
        /// Gets or sets the updated assessment value for the land.
        /// </summary>
        [DataMember]
        public int RevisedLand { get; set; }

        /// <summary>
        /// Gets or sets the updated assessment value for the building/improvements.
        /// </summary>
        [DataMember]
        public int RevisedBldg { get; set; }

        /// <summary>
        /// Gets or sets the total updated assessment value (Land + Building).
        /// </summary>
        [DataMember]
        public int RevisedTot { get; set; }

        /// <summary>
        /// Gets or sets the specific manual override or process code.
        /// </summary>
        [DataMember]
        public string ManualCode { get; set; }
        /// <summary>
        /// Gets or sets the specific email address of the owner.
        /// </summary>
        [DataMember]
        public string EmailAddress { get; set; }
    }
}
