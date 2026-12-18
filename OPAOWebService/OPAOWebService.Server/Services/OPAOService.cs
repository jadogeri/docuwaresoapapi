using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoreWCF;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Services.Interfaces;
using Serilog;
using ValidationException = OPAOWebService.Server.Models.Exceptions.ValidationException;
using ParcelLockedException = OPAOWebService.Server.Models.Exceptions.ParcelLockedException;

namespace OPAOWebService.Server.Services
{
    /// <summary>
    /// CoreWCF SOAP service implementation for DocuWare integration.
    /// Acts as the entry point for external assessment and personal property update requests.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> OPAOService.cs</para>
    /// </remarks>
    [ServiceBehavior(
        Name = ServiceNames.OPAOService,
        Namespace = ServiceNamespaces.Base)]
    public class OPAOService : ICamaResSoapService
    {
        private readonly ITaxService _taxService;

        /// <summary>
        /// Initializes a new instance of the <see cref="OPAOService"/> class.
        /// </summary>
        /// <param name="taxService">The tax service implementation.</param>
        public OPAOService(ITaxService taxService)
        {
            _taxService = taxService ?? throw new ArgumentNullException(nameof(taxService));
        }

        /// <inheritdoc />
        public Task<CamaResTransactionResponse> UpdateRealPropertyValuation(CamaResTransactionRequest request)
        {
            if (request == null)
            {
                return Task.FromResult(new CamaResTransactionResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = "Request payload cannot be null."
                });
            }

            return ExecuteWebMethodAsync(request.ParcelId, async () =>
            {
                string cleanedParcelId = ValidationHelper.ParseRequiredString(request.ParcelId, "ParcelId");
                string cleanedManualCode = ValidationHelper.ParseRequiredString(request.ManualCode, "ManualCode");
                string cleanedReasonCode = ValidationHelper.ParseRequiredString(request.ReasonCode, "ReasonCode");
                string cleanedNotes = ValidationHelper.ParseRequiredString(request.Notes, "Notes");
                string cleanedEmail = request.EmailAddress?.ToUpperInvariant().Trim() ?? string.Empty;

                Log.Information("Started property update for ParcelId: {ParcelId}", cleanedParcelId);

                var sanitizedRequest = new CamaResTransactionRequest
                {
                    ParcelId = cleanedParcelId,
                    ReasonCode = cleanedReasonCode,
                    RevisedLand = request.RevisedLand,
                    RevisedBldg = request.RevisedBldg,
                    RevisedTot = request.RevisedTot,
                    Notes = cleanedNotes,
                    ManualCode = cleanedManualCode,
                    EmailAddress = cleanedEmail
                };

                await _taxService.UpdateRealPropertyValuationAsync(sanitizedRequest);

                Log.Information("Successful property update for ParcelId: {ParcelId}", cleanedParcelId);
                return new CamaResTransactionResponse
                {
                    StatusCode = TransactionStatusCodes.SUCCESS,
                    Message = "Success"
                };
            });
        }

        /// <inheritdoc />
        public Dictionary<string, string> ShowEnvironmentDataFields()
        {
            return _taxService.ShowEnvironmentDataFields();
        }

        /// <summary>
        /// Executes an asynchronous SOAP operation within a centralized exception-handling and logging pipeline.
        /// </summary>
        /// <typeparam name="TResponse">The response contract type inheriting from <see cref="BaseTransactionResponse"/>.</typeparam>
        /// <param name="parcelId">The Parcel ID associated with the request for logging context.</param>
        /// <param name="operation">The asynchronous operation delegate to execute.</param>
        /// <returns>A populated <typeparamref name="TResponse"/> indicating success or error details.</returns>
        private static async Task<TResponse> ExecuteWebMethodAsync<TResponse>(
            string? parcelId,
            Func<Task<TResponse>> operation)
            where TResponse : BaseTransactionResponse, new()
        {
            string safeParcelId = string.IsNullOrWhiteSpace(parcelId) ? "UNKNOWN" : parcelId;

            try
            {
                return await operation();
            }
            catch (ParcelLockedException ex)
            {
                Log.Warning("Parcel Locked for {ParcelId}: {FileName}", safeParcelId, ex.FileName);
                string detail = ex.LockedInformation != null ? $" (Locked by: {ex.LockedInformation.Owner})" : string.Empty;
                return new TResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = $"{ex.Message}{detail}"
                };
            }
            catch (ValidationException ex)
            {
                Log.Warning("Validation Failed for {ParcelId}: {Message}", safeParcelId, ex.Message);
                return new TResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = ex.Message
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Unexpected error updating property valuation for {ParcelId}", safeParcelId);
                return new TResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = ex.Message
                };
            }
        }
    }
}
