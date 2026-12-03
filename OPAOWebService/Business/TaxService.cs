using System.Collections.Generic;
using OPAOWebService.Business.Interfaces;
using OPAOWebService.Business.Validators;
using OPAOWebService.Data.Constants;
using OPAOWebService.Data.Repositories;
using OPAOWebService.Data.Repositories.Interfaces;
using OPAOWebService.DTO.Requests;
using OPAOWebService.Factories;
using OPAOWebService.Infrastructure.Helpers;
using OPAOWebService.Infrastructure.Proxy.Interfaces;
using OPAOWebService.Infrastructure.TransactionServiceProxy;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Models.Entities;
using OPAOWebService.Models.Exceptions;
using OPAOWebService.Utils;
using Serilog;

namespace OPAOWebService.Business
{
    /// <summary>
    /// Implements business logic for property tax valuation updates.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 2.1.0</para>
    /// <para><strong>File:</strong> TaxService.cs</para>
    /// </remarks>
    public class TaxService : ITaxService
    {
        private readonly ITaxRepository taxRepository;
        private readonly ITransactionManager transactionManager;
        private readonly ILogger dbLog = Log.ForContext("SourceContext", "Database");

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxService"/> class using a preconfigured transaction manager.
        /// </summary>
        /// <param name="taxRepository">The repository used to query tax year and parcel validity.</param>
        /// <param name="transactionManager">The coordinator responsible for iasWorld retrieval, validation, and submission.</param>
        public TaxService(
            ITaxRepository taxRepository,
            ITransactionManager transactionManager)
        {
            this.taxRepository = taxRepository;
            this.transactionManager = transactionManager;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxService"/> class with default dependencies.
        /// </summary>
        public TaxService()
            : this(
                new TaxRepository(),
                new IasWorldTransactionManager(new TransactionClientFactory(), new TransactionGetRequestFactory()))
        {
        }

        /// <inheritdoc />
        /// <remarks>
        /// This implementation updates the Appraisal, Assessment, Note, and Owner entities 
        /// for a residential CAMA (<c>CAMA_RES</c>) transaction.
        /// </remarks>
        public int UpdateRealPropertyValuation(CamaResTransactionRequest request)
        {
            int taxYear = this.taxRepository.GetCurrentTaxYear();

            var validators = new List<IValidator>
            {
                new TaxYearValidator(taxYear),
                new MetaValidator(request.ParcelId, request.ReasonCode, request.Notes, request.ManualCode),
                new AppraisedValidator(request.RevisedLand, request.RevisedBldg, request.RevisedTot)
            };
            ValidationHelper.EnsureValid(validators);

            if (!this.taxRepository.IsValidParcelId(request.ParcelId, taxYear))
            {
                dbLog.Error("The parcel ID '{ParcelId}' does not exist in our records for tax year {TaxYear}.", request.ParcelId, taxYear);
                throw new EntityNotFoundException(
                    message: $"The parcel with ID '{request.ParcelId}' does not exist in our records.",
                    entityName: "ASSESSMENT",
                    entityKey: request.ParcelId);
            }

            var (informationNode, propertyNode) = this.transactionManager.Fetch(request.ParcelId, taxYear, TransactionNames.CAMA_RES);
            Information information = new Information(informationNode);
            this.transactionManager.VerifyUnlocked(information);

            var property = new Property(propertyNode);

            string revReas = property.LandUseCode == "488" ? "CMX" : "Y";
            var appraisal = new Appraisal(request.ParcelId, request.ReasonCode, revReas, request.RevisedLand, request.RevisedBldg, request.RevisedTot, taxYear, property.AppraisalId);
            var assessment = new Assessment(request.ManualCode, property.AssessmentId);
            var note = new Note(request.ParcelId, request.Notes, property.CommentNumber, property.NoteId);

            var emailValidator = new EmailValidator { EmailAddress = request.EmailAddress };
            string validEmail = emailValidator.IsValid() ? emailValidator.EmailAddress : null;
            var owner = new Owner(validEmail, property.OwnerId);

            Transaction transaction = new CamaResTransaction(request.ParcelId, taxYear, appraisal, assessment, note, owner);
            string transactionXml = this.transactionManager.Validate(transaction);
            this.transactionManager.Submit(transaction, transactionXml);

            return TransactionStatusCodes.SUCCESS;
        }
    }
}