using OPAOWebService.DTO.Requests;

namespace OPAOWebService.Business.Interfaces
{
    /// <summary>
    /// Defines business logic operations for processing tax-related property data.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.1.0</para>
    /// <para><strong>File:</strong> ITaxService.cs</para>
    /// </remarks>
    public interface ITaxService
    {
        /// <summary>
        /// Updates the revised Land, Building, and Total assessment values for a property parcel in CAMA.
        /// </summary>
        /// <param name="request">The residential valuation update details.</param>
        /// <returns>An integer status code (e.g., 1 for success, 0 for failure).</returns>
        int UpdateRealPropertyValuation(CamaResTransactionRequest request);
    }
}
