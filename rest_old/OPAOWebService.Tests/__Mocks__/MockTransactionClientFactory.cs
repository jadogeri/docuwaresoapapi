using IasworldTransactionService;
using OPAOWebService.Server.Factories.Interfaces;
using System;
using System.Diagnostics.CodeAnalysis;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Threading.Tasks;

namespace OPAOWebService.Tests.__Mocks__
{
    [ExcludeFromCodeCoverage]
    public class MockTransactionClientFactory : ITransactionClientFactory
    {
        public string MockXmlResponse { get; set; } = "<ROOT><INFO>Mock Info Node</INFO><PROPERTY>Mock Property Node</PROPERTY></ROOT>";
        public bool ShouldThrowOnClientCreation { get; set; }
        public bool ShouldThrowOnXmlRetrieval { get; set; }
        public bool ShouldReturnNullXml { get; set; }

        public TransactionSubmitResponse MockValidateTransactionXmlResponse { get; set; }
        public TransactionSubmitResponse MockSubmitTransactionXmlResponse { get; set; }

        public string CapturedUsername { get; private set; }
        public string CapturedPassword { get; private set; }

        // Route the parameterless constructor through your mock execution pipeline
        public TransactionClient Create()
        {
            return Create(string.Empty, string.Empty);
        }

        public TransactionClient Create(string username, string password)
        {
            if (ShouldThrowOnClientCreation)
                throw new CommunicationException("Simulated target WCF infrastructure endpoint unreachable.");

            CapturedUsername = username;
            CapturedPassword = password;

            var customBinding = new CustomBinding(new TextMessageEncodingBindingElement(), new HttpTransportBindingElement());
            var endpointAddress = new EndpointAddress("http://localhost/MockIasworldService");

            return new MockTransactionClient(customBinding, endpointAddress, this);
        }

        private class MockTransactionClient : TransactionClient
        {
            private readonly MockTransactionClientFactory _factory;

            public MockTransactionClient(Binding binding, EndpointAddress remoteAddress, MockTransactionClientFactory factory)
                : base(binding, remoteAddress)
            {
                _factory = factory;
            }

            protected override ITransaction CreateChannel()
            {
                return new FakeTransactionChannel(_factory);
            }
        }

        // Implements IClientChannel to eliminate the InvalidCastException inside ClientBase's state tracker
        private class FakeTransactionChannel : ITransaction, IClientChannel
        {
            private readonly MockTransactionClientFactory _factory;

            public FakeTransactionChannel(MockTransactionClientFactory factory)
            {
                _factory = factory;
            }

            public string GetTransactionXml(TransactionGetRequest req)
            {
                if (_factory.ShouldThrowOnXmlRetrieval)
                    throw new TimeoutException("Simulated WCF channel read timeout.");

                if (_factory.ShouldReturnNullXml || string.IsNullOrEmpty(_factory.MockXmlResponse))
                    return null;

                return _factory.MockXmlResponse;
            }

            public Task<string> GetTransactionXmlAsync(TransactionGetRequest req)
            {
                return Task.FromResult(GetTransactionXml(req));
            }

            public TransactionSubmitResponse SubmitTransactionXml(string xml, TransactionSubmitMode mode)
            {
                return _factory.MockSubmitTransactionXmlResponse ?? new TransactionSubmitResponse { Errors = new string[0] };
            }

            public Task<TransactionSubmitResponse> SubmitTransactionXmlAsync(string xml, TransactionSubmitMode mode)
            {
                return Task.FromResult(SubmitTransactionXml(xml, mode));
            }

            public TransactionSubmitResponse ValidateTransactionXml(string xml)
            {
                return _factory.MockValidateTransactionXmlResponse ?? new TransactionSubmitResponse { Errors = new string[0] };
            }

            public Task<TransactionSubmitResponse> ValidateTransactionXmlAsync(string xml)
            {
                return Task.FromResult(ValidateTransactionXml(xml));
            }

            public bool AbandonTransaction(int transactionId) => true;
            public Task<bool> AbandonTransactionAsync(int transactionId) => Task.FromResult(true);
            public bool ReassignTransaction(int transactionId, string toUsername) => true;
            public Task<bool> ReassignTransactionAsync(int transactionId, string toUsername) => Task.FromResult(true);

            // --- IClientChannel / ICommunicationObject / IChannel Stub Layer ---
            public CommunicationState State => CommunicationState.Opened;
            public T GetProperty<T>() where T : class => default;

            public event EventHandler Closed { add { } remove { } }
            public event EventHandler Closing { add { } remove { } }
            public event EventHandler Faulted { add { } remove { } }
            public event EventHandler Opened { add { } remove { } }
            public event EventHandler Opening { add { } remove { } }

            public void Abort() { }
            public void Close() { }
            public void Close(TimeSpan timeout) { }
            public void Open() { }
            public void Open(TimeSpan timeout) { }

            public IAsyncResult BeginClose(AsyncCallback callback, object state) => null;
            public IAsyncResult BeginClose(TimeSpan timeout, AsyncCallback callback, object state) => null;
            public IAsyncResult BeginOpen(AsyncCallback callback, object state) => null;
            public IAsyncResult BeginOpen(TimeSpan timeout, AsyncCallback callback, object state) => null;
            public void EndClose(IAsyncResult result) { }
            public void EndOpen(IAsyncResult result) { }

            // Extended WCF Channel parameters
            public bool AllowInitializationUI { get; set; }
            public bool DidInteractiveInitialization => false;
            public Uri OperationContextUri => null;
            public IInputSession InputSession => null;
            public IOutputSession OutputSession => null;
            public EndpointAddress LocalAddress => new EndpointAddress("http://localhost");
            public EndpointAddress RemoteAddress => new EndpointAddress("http://localhost");
            public Uri Via => null;

            public IAsyncResult BeginDisplayInitializationUI(AsyncCallback callback, object state) => null;
            public void DisplayInitializationUI() { }
            public void EndDisplayInitializationUI(IAsyncResult result) { }
            public void Dispose() { }

            // Added missing event handler requirement for IClientChannel
            public event EventHandler<UnknownMessageReceivedEventArgs> UnknownMessageReceived { add { } remove { } }

            // Added missing property requirement for IContextChannel
            public bool AllowOutputBatching { get; set; }

            // Additional missing WCF lifecycle configurations to be absolutely robust
            public TimeSpan OperationTimeout { get; set; }
            public IExtensionCollection<IContextChannel> Extensions => null;

            // Corrected SessionId signature to comply with standard WCF specification
            public string SessionId => "MockSessionId";
        }
    }
}
