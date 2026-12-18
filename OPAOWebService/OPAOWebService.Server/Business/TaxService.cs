using Microsoft.Extensions.Options;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Business.Validators;
using OPAOWebService.Server.Business.Validators.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Helpers;
using OPAOWebService.Server.Infrastructure.Proxy.Interfaces;
using OPAOWebService.Server.Models.DataContracts;
using OPAOWebService.Server.Models.Entities;
using OPAOWebService.Server.Models.Exceptions;
using OPAOWebService.Utils;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Business
{
    /// <summary>
    /// Implements business logic for property tax valuation updates.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TaxService.cs</para>
    /// </remarks>
    public class TaxService : ITaxService
    {
        private readonly ITaxRepository _taxRepository;
        private readonly ITransactionManager _transactionManager;
        private readonly IasSettings _iasSettings;
        private readonly OracleConnectionSettings _oracleSettings;

        private readonly Serilog.ILogger _dbLog = Log.ForContext("SourceContext", "Database");

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxService"/> class.
        /// </summary>
        /// <param name="taxRepository">The repository used to query tax year and parcel validity.</param>
        /// <param name="transactionManager">The coordinator responsible for iasWorld retrieval, validation, and submission.</param>
        /// <param name="iasOptions">The configured iasWorld integration settings.</param>
        /// <param name="oracleSettings">The configured Oracle connection settings.</param>
        public TaxService(
            ITaxRepository taxRepository,
            ITransactionManager transactionManager,
            IOptions<IasSettings> iasOptions,
            OracleConnectionSettings oracleSettings)
        {
            _taxRepository = taxRepository ?? throw new ArgumentNullException(nameof(taxRepository));
            _transactionManager = transactionManager ?? throw new ArgumentNullException(nameof(transactionManager));
            _iasSettings = iasOptions?.Value ?? throw new ArgumentNullException(nameof(iasOptions));
            _oracleSettings = oracleSettings ?? throw new ArgumentNullException(nameof(oracleSettings));
        }

        /// <inheritdoc />
        /// <remarks>
        /// This implementation updates the Appraisal, Assessment, Note, and Owner entities 
        /// for a residential CAMA (<c>CAMA_RES</c>) transaction.
        /// </remarks>
        public Task<CamaResTransactionResponse> UpdateRealPropertyValuationAsync(CamaResTransactionRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            int taxYear = _taxRepository.GetCurrentTaxYear();

            Debug.WriteLine($"the tax year retrieved from ias is {taxYear}");
            Console.WriteLine($"the tax year retrieved from ias is {taxYear}");

            var validators = new List<IValidator>
            {
                new TaxYearValidator(taxYear),
                new MetaValidator(request.ParcelId, request.ReasonCode, request.Notes, request.ManualCode),
                new AppraisedValidator(request.RevisedLand, request.RevisedBldg, request.RevisedTot)
            };

            string validEmail = string.Empty;
            if (!string.IsNullOrWhiteSpace(request.EmailAddress))
            {
                var emailValidator = new EmailValidator { EmailAddress = request.EmailAddress };
                validators.Add(emailValidator);
                validEmail = request.EmailAddress;
            }

            ValidationHelper.EnsureValid(validators);

            if (!_taxRepository.IsValidParcelId(request.ParcelId, taxYear))
            {
                _dbLog.Error("The parcel ID '{ParcelId}' does not exist in our records for tax year {TaxYear}.", request.ParcelId, taxYear);
                throw new EntityNotFoundException(
                    message: $"The parcel with ID '{request.ParcelId}' does not exist in our records.",
                    entityName: "ASSESSMENT",
                    entityKey: request.ParcelId);
            }

            var (informationNode, propertyNode) = _transactionManager.Fetch(request.ParcelId, taxYear, TransactionNames.CAMA_RES);
            var information = new Information(informationNode);
            _transactionManager.VerifyUnlocked(information);

            var property = new Property(propertyNode);

            string revReas = property.LandUseCode == "488" ? "CMX" : "Y";
            var appraisal = new Appraisal(request.ParcelId, request.ReasonCode, revReas, request.RevisedLand, request.RevisedBldg, request.RevisedTot, taxYear, property.AppraisalId);
            var assessment = new Assessment(request.ManualCode, property.AssessmentId);
            var note = new Note(request.ParcelId, request.Notes, property.CommentNumber, property.NoteId);
            var owner = new Owner(validEmail, property.OwnerId);

            Transaction transaction = new CamaResTransaction(request.ParcelId, taxYear, appraisal, assessment, note, owner);
            string transactionXml = _transactionManager.Validate(transaction);
            _transactionManager.Submit(transaction, transactionXml);

            var response = new CamaResTransactionResponse
            {
                StatusCode = TransactionStatusCodes.SUCCESS,
                Message = $"Real property valuation updated successfully for parcel {request.ParcelId}."
            };

            return Task.FromResult(response);
        }

        /// <inheritdoc />
        public Dictionary<string, string> ShowEnvironmentDataFields()
        {
            return new Dictionary<string, string>
            {
                ["IAS_ENDPOINT_ADDRESS"] = _iasSettings.EndpointAddress,
                ["IAS_GIS_ENDPOINT_ADDRESS"] = _iasSettings.GisEndpointAddress,
                ["IAS_USERNAME"] = _iasSettings.Username,
                ["IAS_PASSWORD"] = MaskSecret(_iasSettings.Password),
                ["IAS_JUR"] = _iasSettings.Jur,
                ["IAS_SUBMIT_MODE"] = _iasSettings.SubmitMode.ToString(),
                ["OracleDbConnection"] = MaskConnectionStringPassword(_oracleSettings.ConnectionString)
            };
        }

        private static string MaskSecret(string? secret) =>
            string.IsNullOrEmpty(secret) ? "(empty)" : "********";

        private static string MaskConnectionStringPassword(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return "(empty)";

            const string token = "Password=";
            var start = connectionString.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                return connectionString;

            var valueStart = start + token.Length;
            var end = connectionString.IndexOf(';', valueStart);

            return end < 0
                ? string.Concat(connectionString.AsSpan(0, valueStart), "********")
                : string.Concat(connectionString.AsSpan(0, valueStart), "********", connectionString.AsSpan(end));
        }
    }
}
