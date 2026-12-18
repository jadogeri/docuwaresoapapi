using System.Runtime.Serialization;

namespace OPAOWebService.Server.DTO.Responses
{
    /// <summary>
    /// Data contract for the residential update status service response.
    /// </summary>
    /// /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 07-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> CamaResTransactionResponse.cs</para>
    /// </remarks>
    [DataContract] // Tells the SOAP formatter to include this class in the schema
    public class CamaResTransactionResponse : BaseTransactionResponse
    {

    }
}