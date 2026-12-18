namespace OPAOWebService.Server.Data.Constants
{
    /// <summary>
    /// Defines constant iasWorld transaction type names used across data contracts and service requests.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 07-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TransactionNames.cs</para>
    /// </remarks>
    public static class TransactionNames
    {
        /// <summary>Residential CAMA property transaction (<c>CAMA_RES</c>).</summary>
        public const string CAMA_RES = "CAMA_RES";

        /// <summary>Personal property asset transaction (<c>PERSONAL_PROPERTY</c>).</summary>
        public const string PERSONAL_PROPERTY = "PERSONAL_PROPERTY";
    }
}
