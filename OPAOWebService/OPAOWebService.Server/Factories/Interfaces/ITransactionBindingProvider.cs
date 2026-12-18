using System.ServiceModel.Channels;

namespace OPAOWebService.Server.Factories.Interfaces
{
    /// <summary>
    /// Defines a contract for providing configured WCF <see cref="Binding"/> instances for external SOAP endpoints.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ITransactionBindingProvider.cs</para>
    /// </remarks>
    public interface ITransactionBindingProvider
    {
        /// <summary>
        /// Builds and configures a WCF <see cref="Binding"/> tailored to the specified service endpoint URL.
        /// </summary>
        /// <param name="endpointUrl">The target SOAP service URL.</param>
        /// <returns>A configured <see cref="Binding"/> instance ready for WCF client initialization.</returns>
        Binding GetBinding(string endpointUrl);
    }
}
