using OPAOWebService.Server.Data.Constants;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.DTO.Responses
{
    /// <summary>
    /// Data contract for the assessment update status service response.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> BaseTransactionResponse.cs</para>
    /// </remarks>
    [DataContract(Namespace = ServiceNamespaces.Responses)] // Tells the SOAP formatter to include this class in the schema
    public abstract class BaseTransactionResponse
    {
        /// <summary>
        /// Gets or sets the result status of the operation (0 for failure, 1 for success).
        /// </summary>
        [DataMember(Order = 1)] // Explicitly exposes this property to the Workflow Designer
        public int StatusCode { get; set; }

        /// <summary>
        /// Gets or sets a descriptive message providing more detail about the status.
        /// </summary>
        [DataMember(Order = 2)] // Explicitly exposes this property to the Workflow Designer
        public string Message { get; set; } = string.Empty;
    }
}
