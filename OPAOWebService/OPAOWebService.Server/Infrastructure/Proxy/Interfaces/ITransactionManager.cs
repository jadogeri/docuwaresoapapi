using OPAOWebService.Server.Models.DataContracts;
using System.Xml.Linq;

namespace OPAOWebService.Server.Infrastructure.Proxy.Interfaces
{
    /// <summary>
    /// Defines a high-level coordinator for managing the lifecycle of iasWorld property transactions.
    /// Abstracts record retrieval, XML structure validation, parcel lock verification,
    /// and transaction submission workflows.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 02-DEC-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> ITransactionManager.cs</para>
    /// </remarks>
    public interface ITransactionManager
    {
        /// <summary>
        /// Retrieves an existing transaction record from iasWorld and parses its XML structure.
        /// </summary>
        /// <param name="parcelId">The target Parcel ID to retrieve.</param>
        /// <param name="taxYear">The applicable tax year.</param>
        /// <param name="transactionName">The transaction name.</param>
        /// <returns>A tuple containing the <c>&lt;INFO&gt;</c> <see cref="XElement"/> node and the <c>&lt;PROPERTY&gt;</c> <see cref="XElement"/> node.</returns>
        (XElement InfoNode, XElement PropertyNode) Fetch(string parcelId, int taxYear, string transactionName);

        /// <summary>
        /// Verifies that the parcel described by <paramref name="information"/> is not currently locked by another active transaction.
        /// </summary>
        /// <param name="information">The parsed <see cref="Information"/> metadata containing lock details.</param>
        void VerifyUnlocked(Information information);

        /// <summary>
        /// Formats a <see cref="Transaction"/> into XML and validates it against the iasWorld service
        /// without committing changes to the database.
        /// </summary>
        /// <param name="transaction">The transaction instance to serialize and validate.</param>
        /// <returns>The validated transaction XML string ready for submission.</returns>
        string Validate(Transaction transaction);

        /// <summary>
        /// Submits a validated transaction XML string to the iasWorld service using the configured submission mode.
        /// </summary>
        /// <param name="transaction">The transaction instance associated with the submission.</param>
        /// <param name="transactionXml">The validated transaction XML string to submit.</param>
        void Submit(Transaction transaction, string transactionXml);

    }
}
