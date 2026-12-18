using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Server.Controllers
{
    [Authorize] // 🔥 ADD THIS LINE: This forces the endpoint to look for the Bearer token
    public class TaxController : ApiControllerBase
    {
        private readonly ITaxService _taxService;
        private readonly ILogger<TaxController> _logger;

        public TaxController(ITaxService taxService, ILogger<TaxController> logger)
        {
            _taxService = taxService;
            _logger = logger;
        }

        [HttpPost("AssessmentUpdateStatus", Name = "PostAssessmentUpdateStatus")]
        public AssessmentStatusResponse PostAssessmentUpdateStatus([FromBody] AssessmentStatusRequest request)
        {
            try
            {
                string cleanedParcelId = ValidationHelper.ParseRequiredString(request.ParcelId, "ParcelId");
                string cleanedManualCode = ValidationHelper.ParseRequiredString(request.ManualCode, "ManualCode");
                string cleanedReasonCode = ValidationHelper.ParseRequiredString(request.ReasonCode, "ReasonCode");
                string cleanedNotes = ValidationHelper.ParseRequiredString(request.Notes, "Notes");

                _logger.LogInformation("Started property update for ParcelId: {ParcelId}", request.ParcelId);
                var requestDto = new AssessmentStatusRequest
                {
                    ParcelId = cleanedParcelId,
                    ReasonCode = cleanedReasonCode,
                    RevisedLand = request.RevisedLand,
                    RevisedBldg = request.RevisedBldg,
                    RevisedTot = request.RevisedTot,
                    Notes = cleanedNotes,
                    ManualCode = cleanedManualCode
                };

                int status = this._taxService.UpdatePropertyValuation(requestDto);
                _logger.LogInformation("Successful property update for ParcelId: {ParcelId}", request.ParcelId);
                return new AssessmentStatusResponse { StatusCode = 1, Message = "Success" };

            }

            catch (Exception ex)
            {
                // One line handles all logging and response logic
                return LoggingHelper.HandleException(ex, request.ParcelId, _logger);
            }

        }

    }

}
