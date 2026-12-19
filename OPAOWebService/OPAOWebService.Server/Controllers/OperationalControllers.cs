using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    [Authorize(Policy = RolesAndPolicies.AuthenticatedUserPolicy)]
    public class LogController : ControllerBase
    {
        private readonly ILogService _logService;

        public LogController(ILogService logService)
        {
            _logService = logService;
        }

        [HttpGet("LogEntries")]
        public async Task<ActionResult<List<LogEntryDto>>> GetLogs()
        {
            var logs = await _logService.GetApiLogsAsync();
            return Ok(logs);
        }
    }

    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    [Authorize(Policy = RolesAndPolicies.AuthenticatedUserPolicy)]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        [HttpGet]
        public async Task<ActionResult<List<AuditLogEntry>>> GetRecent([FromQuery] int limit = 200)
        {
            limit = Math.Clamp(limit, 1, 1000);
            var entries = await _auditService.GetRecentAuditLogsAsync(limit);
            return Ok(entries);
        }
    }

    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    [Authorize(Policy = RolesAndPolicies.AssessorOrAbovePolicy)]
    public class TaxController : ControllerBase
    {
        private readonly ITaxService _taxService;
        private readonly IAuditService _auditService;
        private readonly IIdempotencyService _idempotencyService;

        public TaxController(
            ITaxService taxService,
            IAuditService auditService,
            IIdempotencyService idempotencyService)
        {
            _taxService = taxService;
            _auditService = auditService;
            _idempotencyService = idempotencyService;
        }

        [HttpPost("UpdateRealPropertyValuation")]
        public async Task<ActionResult<CamaResTransactionResponse>> UpdateRealPropertyValuation([FromBody] CamaResTransactionRequest request)
        {
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "rest-client";
            string cleanedParcelId = ValidationHelper.ParseRequiredString(request.ParcelId, "ParcelId");
            string idempotencyKey = $"REST_CAMA_RES:{cleanedParcelId}:{DateTime.UtcNow.Year}:{request.RevisedLand}:{request.RevisedBldg}:{request.RevisedTot}";

            if (!_idempotencyService.TryAcquire(idempotencyKey, out var duplicateMsg))
            {
                return Conflict(new CamaResTransactionResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = duplicateMsg ?? "Duplicate transaction detected."
                });
            }

            try
            {
                var result = await _taxService.UpdateRealPropertyValuationAsync(request);
                _idempotencyService.Complete(idempotencyKey, result.Message ?? "Success");

                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = "REST_UPDATE_REAL_PROPERTY",
                    ParcelId = cleanedParcelId,
                    TaxYear = DateTime.UtcNow.Year,
                    RevisedLand = request.RevisedLand,
                    RevisedBldg = request.RevisedBldg,
                    RevisedTot = request.RevisedTot,
                    Status = "SUCCESS",
                    Message = result.Message ?? "Success",
                    TraceId = Activity.Current?.Id
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                _idempotencyService.Release(idempotencyKey);
                await _auditService.EnqueueAuditAsync(new AuditLogEntry
                {
                    Actor = actor,
                    Action = "REST_UPDATE_REAL_PROPERTY",
                    ParcelId = cleanedParcelId,
                    TaxYear = DateTime.UtcNow.Year,
                    RevisedLand = request.RevisedLand,
                    RevisedBldg = request.RevisedBldg,
                    RevisedTot = request.RevisedTot,
                    Status = "FAILURE",
                    Message = ex.Message,
                    TraceId = Activity.Current?.Id
                });

                return BadRequest(new CamaResTransactionResponse
                {
                    StatusCode = TransactionStatusCodes.FAILURE,
                    Message = ex.Message
                });
            }
        }
    }
}
