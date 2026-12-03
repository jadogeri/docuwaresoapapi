using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web;

namespace OPAOWebService.DTO.Requests
{
    /// <summary>
    /// Base class for generating status request.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 01-DEC-2026</para>
    /// <para><strong>Version:</strong> 1.0</para>
    /// <para><strong>File:</strong> BaseTransactionRequest.cs</para>
    /// </remarks>
    [DataContract] // Tells the SOAP formatter to include this class in the schema
    public abstract class BaseTransactionRequest
    {
        /// <summary>
        /// Gets or sets the unique identifier for the property parcel.
        /// </summary>
        [DataMember] // Explicitly exposes this property to the Workflow Designer
        public string ParcelId { get; set; }

        /// <summary>
        /// Gets or sets additional comments or justifications for the update.
        /// </summary>
        [DataMember]
        public string Notes { get; set; }

    }
}
