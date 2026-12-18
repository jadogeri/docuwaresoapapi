using IasworldTransactionService;
using Microsoft.Extensions.Options;
using OPAOWebService.Server.Business.Validators;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Extensions;
using OPAOWebService.Server.Infrastructure.Proxy.Interfaces;
using OPAOWebService.Server.Models.DataContracts;
using OPAOWebService.Server.Models.Exceptions;
using OPAOWebService.Server.Utils;
using Serilog;
using System;
using System.Diagnostics;
using System.Xml;
using System.Xml.Linq;

namespace OPAOWebService.Server.Infrastructure.Proxy
{
    /// <summary>
    /// Coordinates retrieval, XML validation, lock verification, and submission of iasWorld property transactions.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 01-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> IasWorldTransactionManager.cs</para>
    /// </remarks>
    public class IasWorldTransactionManager : ITransactionManager
    {
        private readonly ITransactionServiceProxy _proxy;
        private readonly ITransactionGetRequestFactory _getRequestFactory;
        private readonly IasSettings _settings;

        private readonly Serilog.ILogger _dbLog = Log.ForContext("SourceContext", "Database");

        /// <summary>
        /// Initializes a new instance of the <see cref="IasWorldTransactionManager"/> class.
        /// </summary>
        /// <param name="proxy">The WCF proxy used to communicate with the iasWorld transaction service.</param>
        /// <param name="getRequestFactory">The factory used to build transaction retrieval requests.</param>
        /// <param name="options">The configured iasWorld integration settings.</param>
        public IasWorldTransactionManager(
            ITransactionServiceProxy proxy,
            ITransactionGetRequestFactory getRequestFactory,
            IOptions<IasSettings> options)
        {
            _proxy = proxy ?? throw new ArgumentNullException(nameof(proxy));
            _getRequestFactory = getRequestFactory ?? throw new ArgumentNullException(nameof(getRequestFactory));
            _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
        }

        /// <inheritdoc />
        public (XElement InfoNode, XElement PropertyNode) Fetch(string parcelId, int taxYear, string transactionName)
        {

            Debug.WriteLine($"data to generate get request object: tax year : {taxYear}, parcel id : {parcelId}, transaction name : {transactionName}");
            Console.WriteLine($"data to generate get request object: tax year : {taxYear}, parcel id : {parcelId}, transaction name : {transactionName}");
            var getRequest = _getRequestFactory.Create(parcelId, taxYear, transactionName);
            string returnXml = _proxy.GetTransactionXml(getRequest);

            Debug.WriteLine($"the xml returned is {returnXml}");
            Console.WriteLine($"the xml returned is {returnXml}");



            if (string.IsNullOrEmpty(returnXml))
                throw new TransactionNotFoundException(
                    $"The requested tax record does not exist in our database for Parcel {parcelId} in tax year {taxYear}.",
                    parcelId, taxYear.ToString());

            var xmlValidator = new XmlValidator();
            xmlValidator.SetXmlString(returnXml);
            if (!xmlValidator.IsValid())
                throw new XmlException(
                    $"The XML content for Parcel {parcelId} (Tax Year {taxYear}) retrieved from Iasworld server contains malformed or invalid XML data.");

            XElement root = XElement.Parse(returnXml);
            XElement infoNode = root.Element("INFO") ?? throw new XmlException($"Mandatory <INFO> node is missing for Parcel {parcelId}.");
            XElement propNode = root.Element("PROPERTY") ?? throw new XmlException($"Mandatory <PROPERTY> node is missing for Parcel {parcelId}.");

            return (infoNode, propNode);
        }

        /// <inheritdoc />
        public void VerifyUnlocked(Information information)
        {
            if (information.IsLocked())
            {
                _dbLog.Warning("Access Denied: Parcel {ParcelId} is locked by Transaction {TransID}.", information.ParcelId, information.TransactionId);
                throw new ParcelLockedException(information, nameof(IasWorldTransactionManager));
            }
        }

        /// <inheritdoc />
        public string Validate(Transaction transaction)
        {
            string transactionXml = new TransactionFormat(transaction).ToXmlString();

            var validateResponse = _proxy.ValidateTransactionXml(transactionXml);
            if (validateResponse?.Errors != null && validateResponse.Errors.Length > 0)
            {
                _dbLog.Error("Iasworld validation failed. Parcel: {ParcelId}, Tax Year: {TaxYear}", transaction.ParcelId, transaction.TaxYear);
                throw new TransactionFailedException(
                    $"Iasworld server returned errors while validating xml transaction string. Parcel: {transaction.ParcelId}, Tax Year: {transaction.TaxYear}",
                    validateResponse.Errors);
            }

            return transactionXml;
        }

        /// <inheritdoc />
        public void Submit(Transaction transaction, string transactionXml)
        {
            var submitResponse = _proxy.SubmitTransactionXml(transactionXml, _settings.SubmitMode);
            if (submitResponse?.Errors != null && submitResponse.Errors.Length > 0)
            {
                _dbLog.Error("Iasworld final submission failed. Parcel: {ParcelId}, Tax Year: {TaxYear}, Mode: {Mode}",
                    transaction.ParcelId, transaction.TaxYear, SubmitModeUtil.GetSubmitText(_settings.SubmitMode));
                throw new TransactionFailedException(
                    $"Iasworld server returned errors during final submission. Parcel: {transaction.ParcelId}, Tax Year: {transaction.TaxYear}",
                    submitResponse.Errors);
            }
        }
    }
}
