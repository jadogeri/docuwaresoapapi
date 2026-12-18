using OPAOWebService.Server.Factories.Interfaces;
using System;
using System.ServiceModel;
using System.ServiceModel.Channels;

namespace OPAOWebService.Server.Factories
{
    /// <summary>
    /// Provides the configured <see cref="WSHttpBinding"/> for iasWorld SOAP calls.
    /// Configures <see cref="SecurityMode.TransportWithMessageCredential"/> with <see cref="MessageCredentialType.UserName"/>
    /// and disables secure conversation establishment to match the iasWorld service policy.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> WsBindingProvider.cs</para>
    /// </remarks>
    public class WsBindingProvider : ITransactionBindingProvider
    {
        /// <summary>
        /// Builds and configures a <see cref="WSHttpBinding"/> with WS-Security username credentials and large message quotas.
        /// </summary>
        /// <param name="endpointUrl">The target iasWorld SOAP service URL.</param>
        /// <returns>A configured <see cref="Binding"/> instance ready for <see cref="IasworldTransactionService.TransactionClient"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="endpointUrl"/> is null, empty, or whitespace.</exception>
        public Binding GetBinding(string endpointUrl)
        {
            if (string.IsNullOrWhiteSpace(endpointUrl))
                throw new ArgumentException("Endpoint URL cannot be null or empty.", nameof(endpointUrl));

            var binding = new WSHttpBinding(SecurityMode.TransportWithMessageCredential)
            {
                MaxReceivedMessageSize = int.MaxValue,
                MaxBufferPoolSize = int.MaxValue
            };

            binding.Security.Transport.ClientCredentialType = HttpClientCredentialType.None;
            binding.Security.Message.ClientCredentialType = MessageCredentialType.UserName;
            binding.Security.Message.EstablishSecurityContext = false;

            binding.ReaderQuotas.MaxDepth = 32;
            binding.ReaderQuotas.MaxStringContentLength = int.MaxValue;
            binding.ReaderQuotas.MaxArrayLength = int.MaxValue;
            binding.ReaderQuotas.MaxBytesPerRead = int.MaxValue;
            binding.ReaderQuotas.MaxNameTableCharCount = int.MaxValue;

            return binding;
        }
    }
}
