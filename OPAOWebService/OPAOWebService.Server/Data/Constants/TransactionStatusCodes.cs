namespace OPAOWebService.Server.Data.Constants
{
    /// <summary>
    /// Defines standard integer status codes returned in transaction responses to external consumers such as DocuWare.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 07-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TransactionStatusCodes.cs</para>
    /// </remarks>
    public static class TransactionStatusCodes
    {
        /// <summary>
        /// Indicates the transaction failed due to validation, parcel lock, or system error.
        /// </summary>
        public const int FAILURE = 0;

        /// <summary>
        /// Indicates the transaction completed and was submitted successfully.
        /// </summary>
        public const int SUCCESS = 1;
    }
}
