using System.Diagnostics;
using OPAOWebService.Factories.Interfaces;
using OPAOWebService.IasworldTransactionService;

namespace OPAOWebService.Factories
{
    /// <summary>
    /// Factory class responsible for building <see cref="TransactionGetRequest"/> objects.
    /// Maps input parameters into the iasWorld request structure.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TransactionGetRequestFactory.cs</para>
    /// </remarks>
    public class TransactionGetRequestFactory : ITransactionGetRequestFactory
    {
        /// <inheritdoc />
        public TransactionGetRequest Create(string parcelId, int taxYear, string transactionName)
        {
            Debug.WriteLine($"values to create new object {parcelId} , {taxYear} , {transactionName}");

            TransactionGetRequest req = new TransactionGetRequest
            {
                TaxYear = taxYear,
                Jurisdiction = "9",
                TransactionName = transactionName,
                IncludeDeactivatedRecords = true,
                IncludeHistoryRecords = false,
                SubjectId = parcelId
            };

            return req;
        }
    }
}
