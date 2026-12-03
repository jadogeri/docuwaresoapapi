using System.ServiceModel;
using OPAOWebService.DTO.Responses;
using OPAOWebService.Models.DataContracts;

namespace OPAOWebService.Services
{
    /// <summary>
    /// Service contract for Docuware integration and Tax status processing.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 20-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> IDocuwareWebService.cs</para>
    /// </remarks>
    [ServiceContract]
    public interface IDocuwareWebService
    {
        /// <summary>
        /// Processes the tax status for a given parcel and returns the operational result.
        /// </summary>
        /// <param name="ParcelId">The unique identifier of the parcel.</param>
        /// <param name="ReasonCode">The reason code for the change (e.g., reassessment code).</param>
        /// <param name="RevisedLand">The revised land value assessment.</param>
        /// <param name="RevisedBldg">The revised building/improvement value assessment.</param>
        /// <param name="RevisedTot">The total revised valuation (Land + Building).</param>
        /// <param name="Notes">Additional remarks or notes regarding the tax status change.</param>
        /// <param name="ManualCode">A specific status flag or category identifier.</param>
        /// <param name="EmailAddress">The email address of the owner.</param>
        /// <returns>An <see cref="CamaResStatusResponse"/> object containing the result code and message.</returns>
        [OperationContract]
        CamaResTransactionResponse UpdateRealPropertyValuation(
            string ParcelId,
            string ReasonCode,
            int RevisedLand,
            int RevisedBldg,
            int RevisedTot,
            string Notes,
            string ManualCode,
            string EmailAddress
         );
    }
}
