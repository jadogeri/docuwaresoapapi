using OPAOWebService.IasworldTransactionService;

namespace OPAOWebService.Factories.Interfaces
{
    /// <summary>
    /// Defines a factory for creating <see cref="TransactionGetRequest"/> objects.
    /// Abstracts the mapping of parcel data into the service request structure.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ITransactionGetRequestFactory.cs</para>
    /// </remarks>
    public interface ITransactionGetRequestFactory
    {
        /// <summary>
        /// Creates a new instance of <see cref="TransactionGetRequest"/> based on the provided parameters.
        /// </summary>
        /// <param name="parcelId">The Parcel Identification Number (PARID) to query.</param>
        /// <param name="taxYear">The specific tax year for the property assessment.</param>
        /// <param name="transactionName">The iasWorld transaction type name (e.g., <c>CAMA_RES</c>, <c>PERSONAL_PROPERTY</c>).</param>
        /// <returns>A configured <see cref="TransactionGetRequest"/> object ready for the Web Service call.</returns>
        TransactionGetRequest Create(string parcelId, int taxYear, string transactionName);
    }
}
