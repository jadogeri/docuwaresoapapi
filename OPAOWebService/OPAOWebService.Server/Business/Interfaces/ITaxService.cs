using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Business.Interfaces
{
    /// <summary>
    /// Defines business logic operations for property tax valuation updates and environment diagnostics.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ITaxService.cs</para>
    /// </remarks>
    public interface ITaxService
    {
        /// <summary>
        /// Validates and submits a residential CAMA (<c>CAMA_RES</c>) property valuation update to iasWorld.
        /// </summary>
        /// <param name="request">The residential transaction request containing parcel and valuation details.</param>
        /// <returns>A <see cref="CamaResTransactionResponse"/> indicating the status and result message of the operation.</returns>
        Task<CamaResTransactionResponse> UpdateRealPropertyValuationAsync(CamaResTransactionRequest request);

        /// <summary>
        /// Retrieves the active environment configuration fields for diagnostics with sensitive values masked.
        /// </summary>
        /// <returns>A dictionary containing configured environment keys and their masked or plain values.</returns>
        Dictionary<string, string> ShowEnvironmentDataFields();
    }
}
