using System.Runtime.Serialization;

namespace OPAOWebService.Server.DTO.Requests
{
    /// <summary>
    /// Request Object for Personal Property status request.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 07-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> PersonalPropertyStatusRequest.cs</para>
    /// </remarks>
    [DataContract] // Tells the SOAP formatter to include this class in the schema
    public class PersonalPropertyStatusRequest : BaseTransactionRequest
    {


    }
}
