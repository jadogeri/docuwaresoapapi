using IasworldTransactionService;
using Microsoft.Extensions.Options;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Extensions;
using OPAOWebService.Server.Infrastructure.Proxy.Interfaces;
using Serilog;
using System;
using System.Diagnostics;
using System.ServiceModel;

namespace OPAOWebService.Server.Infrastructure.Proxy
{
    /// <summary>
    /// Implementation of ITransactionServiceProxy that manages the lifecycle of the iasWorld WCF client.
    /// Implements IDisposable to ensure persistent connections are properly closed or aborted.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.3.0</para>
    /// <para><strong>File:</strong> TransactionServiceProxy.cs</para>
    /// </remarks>    
    public class TransactionServiceProxy : ITransactionServiceProxy, IDisposable
    {
        private readonly ITransactionClientFactory _clientFactory;
        private readonly IasSettings _settings;

        // This persistent instance allows for subsequent calls on the same connection
        private TransactionClient? _client;

        /// <summary>
        /// Initializes the proxy with the client factory and iasWorld configuration settings.
        /// </summary>
        public TransactionServiceProxy(
            ITransactionClientFactory clientFactory,
            IOptions<IasSettings> options)
        {
            _clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
            _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// Logic to retrieve the current client or instantiate a new one if the channel is faulted.
        /// </summary>
        /// <returns>A valid, non-faulted <see cref="TransactionClient"/>.</returns>
        private TransactionClient GetClient()
        {
            if (_client == null || _client.State == CommunicationState.Faulted)
            {
                if (_client?.State == CommunicationState.Faulted)
                {
                    _client.Abort();
                }

                _client = _clientFactory.Create(
                    _settings.EndpointAddress,
                    _settings.Username,
                    _settings.Password);
            }
            return _client;
        }

        /// <summary>
        /// Wrapper to execute WCF service calls with centralized error handling and channel state management.
        /// </summary>
        /// <typeparam name="TResult">The expected return type of the service operation.</typeparam>
        /// <param name="action">The specific service method to invoke.</param>
        /// <returns>The result of the service operation.</returns>
        private TResult Execute<TResult>(Func<TransactionClient, TResult> action)
        {
            var client = GetClient();
            try
            {
                return action(client);
            }
            catch (FaultException ex)
            {
                string msg = $"[WCF FaultException] Code: {ex.Code?.Name} | Reason: {ex.Message} | Inner: {ex.InnerException?.Message}";
                Debug.WriteLine(msg);
                Console.WriteLine(msg);
                Log.Error(ex, "SOAP Fault from External Transaction Service: {Reason}", ex.Message);

                client.Abort();
                _client = null;
                throw new Exception(msg, ex);
            }
            catch (ProtocolException ex)
            {
                string msg = $"[WCF ProtocolException] {ex.Message} | Inner: {ex.InnerException?.Message}";
                Debug.WriteLine(msg);
                Console.WriteLine(msg);
                Log.Error(ex, "Protocol error with External Transaction Service");

                client.Abort();
                _client = null;
                throw new Exception(msg, ex);
            }
            catch (CommunicationException ex)
            {
                string msg = $"[WCF CommunicationException] {ex.Message} | Inner: {ex.InnerException?.Message}";
                Debug.WriteLine(msg);
                Console.WriteLine(msg);
                Log.Error(ex, "Network/Communication error with External Transaction Service");

                client.Abort();
                _client = null;
                throw new Exception($"The external transaction service is currently unreachable. Details: {ex.Message}", ex);
            }
            catch (TimeoutException ex)
            {
                string msg = $"[WCF TimeoutException] {ex.Message}";
                Debug.WriteLine(msg);
                Console.WriteLine(msg);
                Log.Error(ex, "Timeout occurred calling External Transaction Service");

                client.Abort();
                _client = null;
                throw new Exception("The request to the transaction service timed out.", ex);
            }
            catch (Exception ex)
            {
                string msg = $"[WCF Unexpected Exception] {ex.GetType().Name}: {ex.Message} | Inner: {ex.InnerException?.Message}";
                Debug.WriteLine(msg);
                Console.WriteLine(msg);
                Log.Error(ex, "Unexpected error calling External Transaction Service");

                client.Abort();
                _client = null;
                throw;
            }
        }

        /// <summary>
        /// Retrieves raw XML data for a specific transaction request.
        /// </summary>
        public string GetTransactionXml(TransactionGetRequest req)
        {
            Log.Information("Fetching XML for Transaction: {TransactionName}", req.TransactionName);
            return Execute(client => client.GetTransactionXml(req));
        }

        /// <summary>
        /// Validates XML data against iasWorld business logic without committing changes.
        /// </summary>
        public TransactionSubmitResponse ValidateTransactionXml(string xmlData)
        {
            Log.Information("Validating Transaction XML data...");
            return Execute(client => client.ValidateTransactionXml(xmlData));
        }

        /// <summary>
        /// Submits the transaction XML to the external service for processing.
        /// </summary>
        public TransactionSubmitResponse SubmitTransactionXml(string xml, TransactionSubmitMode mode)
        {
            Log.Information("Submitting Transaction to External Service...");
            return Execute(client => client.SubmitTransactionXml(xml, mode));
        }

        /// <summary>
        /// Reassigns an existing transaction to a new user account.
        /// </summary>
        public bool ReassignTransaction(int transactionId, string toUsername)
        {
            Log.Information("Reassigning Transaction {Id} to User {User}...", transactionId, toUsername);
            return Execute(client => client.ReassignTransaction(transactionId, toUsername));
        }

        /// <summary>
        /// Abandons/Cancels an active transaction in the external system.
        /// </summary>
        public bool AbandonTransaction(int transactionId)
        {
            Log.Information("Abandoning Transaction {Id}...", transactionId);
            return Execute(client => client.AbandonTransaction(transactionId));
        }

        /// <summary>
        /// Explicitly cleans up the WCF channel. Closes gracefully if possible, or Aborts if faulted.
        /// </summary>
        public void Dispose()
        {
            if (_client != null)
            {
                try
                {
                    if (_client.State != CommunicationState.Faulted)
                    {
                        _client.Close();
                    }
                    else
                    {
                        _client.Abort();
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "Error while closing the TransactionClient during Dispose");
                    _client.Abort();
                }
                finally
                {
                    ((IDisposable)_client).Dispose();
                    _client = null;
                }
            }
        }
    }
}
