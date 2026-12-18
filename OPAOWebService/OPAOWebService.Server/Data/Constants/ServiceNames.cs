namespace OPAOWebService.Server.Data.Constants
{
    /// <summary>
    /// Defines standardized CoreWCF SOAP service and contract names exposed by the application.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ServiceNames.cs</para>
    /// </remarks>
    public static class ServiceNames
    {
        /// <summary>
        /// The SOAP service contract name for residential CAMA property valuation operations.
        /// </summary>
        public const string CamaResOperations = "CamaResOperations";

        /// <summary>
        /// The primary CoreWCF service implementation name for OPAO operations.
        /// </summary>
        public const string OPAOService = "OPAOService";
    }
}
