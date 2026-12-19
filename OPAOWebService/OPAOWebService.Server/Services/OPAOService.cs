using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Claims;
using System.Threading.Tasks;
using CoreWCF;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Infrastructure.Logging;
using OPAOWebService.Server.Models.Entities;
using OPAOWebService.Server.Services.Interfaces;
using ValidationException = OPAOWebService.Server.Models.Exceptions.ValidationException;
using ParcelLockedException = OPAOWebService.Server.Models.Exceptions.ParcelLockedException;

namespace OPAOWebService.Server.Services
{
    /// <summary>
    /// CoreWCF SOAP service implementation for DocuWare integration.
    /// Shares IAuthService with REST controllers and enforces idempotency + audit trail logging.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 18-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> OPAOService.cs</para>
    /// </remarks>
    [ServiceBehavior(
        Name = ServiceNames.OPAOService,
        Namespace = ServiceNamespaces.Base)]
    public class OPAOService : ICamaResSoapService
    {
        private readonly ITaxService _taxService;
        private readonly IAuthService _authService;
        private readonly IAuditService _auditService;
        private readonly IIdempotencyService _idempotencyService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<OPAOService> _logger;

        public OPAOService(
            ITaxService taxService,
            IAuthService authService,
            IAuditService auditService,
            IIdempotencyService idempotencyService,
            IHttpContextAccessor httpContextAccessor,
            ILogger<OPAOService> logger)
        {
            _taxService = taxService ?? throw new ArgumentNullException(nameof(taxService));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
            _idempotencyService = idempotencyService ?? throw new ArgumentNullException(nameof(idempotencyService));
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<SoapAuthenticateResponse> Authenticate(SoapAuthenticateRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return new SoapAuthenticateResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = "Email and Password are required."
                };
            }

            var (authResult, error) = await _authService.AuthenticateAsync(new AuthenticateRequest
            {
                Email = request.Email,
                Password = request.Password
            });

            if (authResult == null)
            {
                _logger.LogAuthFailed(request.Email, "SOAP");
                return new SoapAuthenticateResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = error ?? "Invalid email or password."
                };
            }

            _logger.LogAuthSucceeded(authResult.Email, authResult.Role, "SOAP");
            return new SoapAuthenticateResponse
            {
                StatusCode = TransactionStatusCodes.SUCCESS,
                Message = "Authenticated successfully.",
                Token = authResult.Token,
                TokenType = authResult.TokenType,
                ExpiresIn = authResult.ExpiresIn,
                Role = authResult.Role
            };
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

            string actor = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value ?? "soap-client";

            return ExecuteWebMethodAsync(request.ParcelId, actor, request, async () =>
            {
                string cleanedParcelId = ValidationHelper.ParseRequiredString(request.ParcelId, "ParcelId");
                string cleanedManualCode = ValidationHelper.ParseRequiredString(request.ManualCode, "ManualCode");
                string cleanedReasonCode = ValidationHelper.ParseRequiredString(request.ReasonCode, "ReasonCode");
                string cleanedNotes = ValidationHelper.ParseRequiredString(request.Notes, "Notes");
                string cleanedEmail = request.EmailAddress?.ToUpperInvariant().Trim() ?? string.Empty;

                string idempotencyKey = $"CAMA_RES:{cleanedParcelId}:{DateTime.UtcNow.Year}:{request.RevisedLand}:{request.RevisedBldg}:{request.RevisedTot}";
                if (!_idempotencyService.TryAcquire(idempotencyKey, out var duplicateMsg))
                {
                    _logger.LogDuplicateTransactionBlocked(idempotencyKey);
                    return new CamaResTransactionResponse
                    {
                        StatusCode = TransactionStatusCodes.FAILURE,
                        Message = duplicateMsg ?? "Duplicate transaction detected."
                    };
                }

                try
                {
                    _logger.LogValuationStarted(cleanedParcelId, actor);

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

                    var result = await _taxService.UpdateRealPropertyValuationAsync(sanitizedRequest);

                    _idempotencyService.Complete(idempotencyKey, result.Message ?? "Success");
                    _logger.LogValuationCompleted(cleanedParcelId, "SUCCESS");

                    await _auditService.EnqueueAuditAsync(new AuditLogEntry
                    {
                        Actor = actor,
                        Action = "SOAP_UPDATE_REAL_PROPERTY",
                        ParcelId = cleanedParcelId,
                        TaxYear = DateTime.UtcNow.Year,
                        RevisedLand = request.RevisedLand,
                        RevisedBldg = request.RevisedBldg,
                        RevisedTot = request.RevisedTot,
                        Status = "SUCCESS",
                        Message = result.Message ?? "Success",
                        TraceId = Activity.Current?.Id
                    });

                    return new CamaResTransactionResponse
                    {
                        StatusCode = TransactionStatusCodes.SUCCESS,
                        Message = result.Message ?? "Success"
                    };
                }
                catch
                {
                    _idempotencyService.Release(idempotencyKey);
                    throw;
                }
            });
        }

        /// <inheritdoc />
        public Dictionary<string, string> ShowEnvironmentDataFields()
        {
            return _taxService.ShowEnvironmentDataFields();
        }

        private async Task<TResponse> ExecuteWebMethodAsync<TResponse>(
            string? parcelId,
            string actor,
            CamaResTransactionRequest request,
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
                string detail = ex.LockedInformation != null ? $" (Locked by: {ex.LockedInformation.Owner})" : string.Empty;
                string message = $"{ex.Message}{detail}";
                await RecordFailureAuditAsync(actor, safeParcelId, request, message);
                return new TResponse { StatusCode = TransactionStatusCodes.FAILURE, Message = message };
            }
            catch (ValidationException ex)
            {
                await RecordFailureAuditAsync(actor, safeParcelId, request, ex.Message);
                return new TResponse { StatusCode = TransactionStatusCodes.FAILURE, Message = ex.Message };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating property valuation for {ParcelId}", safeParcelId);
                await RecordFailureAuditAsync(actor, safeParcelId, request, ex.Message);
                return new TResponse { StatusCode = TransactionStatusCodes.FAILURE, Message = ex.Message };
            }
        }

        private Task RecordFailureAuditAsync(string actor, string parcelId, CamaResTransactionRequest request, string message)
        {
            return _auditService.EnqueueAuditAsync(new AuditLogEntry
            {
                Actor = actor,
                Action = "SOAP_UPDATE_REAL_PROPERTY",
                ParcelId = parcelId,
                TaxYear = DateTime.UtcNow.Year,
                RevisedLand = request.RevisedLand,
                RevisedBldg = request.RevisedBldg,
                RevisedTot = request.RevisedTot,
                Status = "FAILURE",
                Message = message,
                TraceId = Activity.Current?.Id
            });
        }
    }
}
