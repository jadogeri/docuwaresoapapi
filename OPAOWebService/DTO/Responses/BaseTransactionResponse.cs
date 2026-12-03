using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web;

namespace OPAOWebService.DTO.Responses
{
    /// <summary>
    /// Data contract for the assessment update status service response.
    /// </summary>
    /// /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 02-DEC-2026</para>
    /// <para><strong>Version:</strong> 1.0</para>
    /// <para><strong>File:</strong> BaseTransactionResponse.cs</para>
    /// </remarks>
    [DataContract] // Tells the SOAP formatter to include this class in the schema
    public abstract class BaseTransactionResponse
    {
        /// <summary>
        /// Gets or sets the result status of the operation (0 for failure, 1 for success).
        /// </summary>
        [DataMember] // Explicitly exposes this property to the Workflow Designer
        public int StatusCode { get; set; }

        /// <summary>
        /// Gets or sets a descriptive message providing more detail about the status.
        /// </summary>
        [DataMember] // Explicitly exposes this property to the Workflow Designer
        public string Message { get; set; }
    }
}