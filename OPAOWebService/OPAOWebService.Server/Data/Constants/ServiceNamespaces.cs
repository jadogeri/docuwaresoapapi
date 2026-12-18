namespace OPAOWebService.Server.Data.Constants
{
    /// <summary>
    /// Defines standardized XML and SOAP namespaces for CoreWCF service contracts and data contracts.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ServiceNamespaces.cs</para>
    /// </remarks>
    public static class ServiceNamespaces
    {
        /// <summary>
        /// The root XML namespace for the OPAO CoreWCF service.
        /// </summary>
        public const string Base = "http://orleansassessors.com";

        /// <summary>
        /// The XML namespace applied to incoming SOAP request data contracts.
        /// </summary>
        public const string Requests = "http://orleansassessors.com";

        /// <summary>
        /// The XML namespace applied to outgoing SOAP response data contracts.
        /// </summary>
        public const string Responses = "http://orleansassessors.com";

        /// <summary>
        /// The XML namespace for the residential CAMA (<c>CamaResOperations</c>) service contract.
        /// </summary>
        public const string CamaRes = "http://orleansassessors.com";
    }
}
