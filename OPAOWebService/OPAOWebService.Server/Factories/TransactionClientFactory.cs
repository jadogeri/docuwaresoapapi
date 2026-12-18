using IasworldTransactionService;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security;
using System;
using System.Diagnostics;
using System.ServiceModel;

namespace OPAOWebService.Server.Factories
{
    /// <summary>
    /// Factory class responsible for instantiating and configuring the iasWorld TransactionClient.
    /// Handles binding configuration and attaches <see cref="WsSecurityBehavior"/> for WS-Security authentication.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TransactionClientFactory.cs</para>
    /// </remarks>
    public class TransactionClientFactory : ITransactionClientFactory
    {
        private readonly ITransactionBindingProvider _bindingProvider;

        public TransactionClientFactory(ITransactionBindingProvider bindingProvider)
        {
            _bindingProvider = bindingProvider ?? throw new ArgumentNullException(nameof(bindingProvider));
        }

        /// <summary>
        /// Creates a <see cref="TransactionClient"/> configured with the specified endpoint URL and <see cref="WsSecurityBehavior"/>.
        /// </summary>
        /// <param name="endpointUrl">The target SOAP service URL.</param>
        /// <param name="username">The service account username.</param>
        /// <param name="password">The service account password.</param>
        /// <returns>A configured <see cref="TransactionClient"/>.</returns>
        /// <exception cref="ArgumentException">Thrown if the URL or credentials are missing.</exception>
        public TransactionClient Create(string endpointUrl, string username, string password)
        {
            if (string.IsNullOrWhiteSpace(endpointUrl)) throw new ArgumentException("Endpoint URL cannot be null or empty.", nameof(endpointUrl));
            if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username cannot be null or empty.", nameof(username));
            if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("Password cannot be null or empty.", nameof(password));

            try
            {
                var binding = _bindingProvider.GetBinding(endpointUrl);
                var endpointAddress = new EndpointAddress(endpointUrl);

                var transactionClient = new TransactionClient(binding, endpointAddress);
                transactionClient.ClientCredentials.UserName.UserName = username;
                transactionClient.ClientCredentials.UserName.Password = password;

                Debug.WriteLine($"TransactionClient initialized for {endpointUrl}");

                return transactionClient;
            }
            catch (CommunicationException ex)
            {
                throw new InvalidOperationException("WCF communication channel could not be initialized.", ex);
            }
        }
    }
}
