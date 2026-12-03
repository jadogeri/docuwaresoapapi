using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web;

namespace OPAOWebService.DTO.Responses
{
    /// <summary>
    /// Data contract for the residential update status service response.
    /// </summary>
    /// /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 02-DEC-2026</para>
    /// <para><strong>Version:</strong> 1.0</para>
    /// <para><strong>File:</strong> CamaResTransactionResponse.cs</para>
    /// </remarks>
    [DataContract] // Tells the SOAP formatter to include this class in the schema
    public class CamaResTransactionResponse : BaseTransactionResponse
    {

    }
}