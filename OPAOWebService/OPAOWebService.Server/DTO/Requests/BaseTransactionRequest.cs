using System.Runtime.Serialization;
using OPAOWebService.Server.Data.Constants;

namespace OPAOWebService.Server.DTO.Requests
{
    /// <summary>
    /// Base class for generating status request.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> BaseTransactionRequest.cs</para>
    /// </remarks>
    [DataContract(Namespace = ServiceNamespaces.Base)] // Tells the SOAP formatter to include this class in the schema
    public abstract class BaseTransactionRequest
    {
        /// <summary>
        /// Gets or sets the unique identifier for the property parcel.
        /// </summary>
        [DataMember(Order = 1)] // Explicitly exposes this property to the Workflow Designer
        public string ParcelId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets additional comments or justifications for the update.
        /// </summary>
        [DataMember(Order = 99)]
        public string Notes { get; set; } = string.Empty;
    }
}
