using System;
using System.Web.Services;
using System.Xml.Serialization;
using OPAOWebService.Business;
using OPAOWebService.Business.Interfaces;
using OPAOWebService.Data.Constants;
using OPAOWebService.DTO.Requests;
using OPAOWebService.DTO.Responses;
using OPAOWebService.Infrastructure.Helpers;
using OPAOWebService.Models.Exceptions;
using OPAOWebService.Services;
using Serilog;

namespace OPAOWebService
{
    /// <summary>
    /// ASMX Web Service implementation for DocuWare integration.
    /// Acts as the entry point for external assessment and personal property update requests.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 2.2.0</para>
    /// <para><strong>File:</strong> DocuwareWebService.cs</para>
    /// </remarks>
    [WebService(
        Name = "OPAODocuwareIntegrationService",
        Namespace = "https://orleansassessors.com",
        Description = "Orleans Parish Assessor's Office web service for submitting property valuation updates from DocuWare to iasWorld.")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class DocuwareWebService : System.Web.Services.WebService, IDocuwareWebService
    {
        private readonly ITaxService taxService;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocuwareWebService"/> class for unit testing.
        /// </summary>
        /// <param name="taxService">The tax service implementation.</param>
        public DocuwareWebService(ITaxService taxService)
        {
            this.taxService = taxService;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DocuwareWebService"/> class for IIS/ASMX runtime.
        /// </summary>
        public DocuwareWebService() : this(new TaxService())
        {
        }

        /// <inheritdoc />
        [WebMethod(
            Description = "Submits revised Land, Building, and Total assessment values for a parcel to iasWorld.",
            BufferResponse = true)]
        public CamaResTransactionResponse UpdateRealPropertyValuation(
            string ParcelId,
            string ReasonCode,
            int RevisedLand,
            int RevisedBldg,
            int RevisedTot,
            string Notes,
            string ManualCode,
            [XmlElement(IsNullable = true)] string EmailAddress)
        {
            return ExecuteWebMethod<CamaResTransactionResponse>(ParcelId, () =>
            {
                string cleanedParcelId = ValidationHelper.ParseRequiredString(ParcelId, "ParcelId");
                string cleanedManualCode = ValidationHelper.ParseRequiredString(ManualCode, "ManualCode");
                string cleanedReasonCode = ValidationHelper.ParseRequiredString(ReasonCode, "ReasonCode");
                string cleanedNotes = ValidationHelper.ParseRequiredString(Notes, "Notes");
                string cleanedEmail = EmailAddress?.ToUpper().Trim();

                Log.Information("Started property update for ParcelId: {ParcelId}", ParcelId);

                var request = new CamaResTransactionRequest
                {
                    ParcelId = cleanedParcelId,
                    ReasonCode = cleanedReasonCode,
                    RevisedLand = RevisedLand,
                    RevisedBldg = RevisedBldg,
                    RevisedTot = RevisedTot,
                    Notes = cleanedNotes,
                    ManualCode = cleanedManualCode,
                    EmailAddress = cleanedEmail
                };

                taxService.UpdateRealPropertyValuation(request);

                Log.Information("Successful property update for ParcelId: {ParcelId}", ParcelId);
                return new CamaResTransactionResponse
                {
                    StatusCode = TransactionStatusCodes.SUCCESS,
                    Message = "Success"
                };
            });
        }

        /// <summary>
        /// Executes a web service operation within a centralized exception-handling and logging pipeline.
        /// </summary>
        /// <typeparam name="TResponse">The response contract type inheriting from <see cref="BaseTransactionResponse"/>.</typeparam>
        /// <param name="parcelId">The Parcel ID associated with the request for logging context.</param>
        /// <param name="operation">The operation delegate to execute.</param>
        /// <returns>A populated <typeparamref name="TResponse"/> indicating success or error details.</returns>
        private TResponse ExecuteWebMethod<TResponse>(string parcelId, Func<TResponse> operation)
            where TResponse : BaseTransactionResponse, new()
        {
            try
            {
                return operation();
            }
            catch (ParcelLockedException ex)
            {
                Log.Warning("Parcel Locked for {ParcelId}: {FileName}", parcelId, ex.FileName);
                string detail = ex.LockedInformation != null ? $" (Locked by: {ex.LockedInformation.Owner})" : "";
                return new TResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = $"{ex.Message}{detail}"
                };
            }
            catch (ValidationException ex)
            {
                Log.Warning("Validation Failed for {ParcelId}: {Message}", parcelId, ex.Message);
                return new TResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = ex.Message
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Unexpected error updating property valuation for {ParcelId}", parcelId);
                return new TResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = ex.Message
                };
            }
        }
    }
}
