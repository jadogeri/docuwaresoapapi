using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;

namespace OPAOWebService.Server.Infrastructure.Security
{
    /// <summary>
    /// Custom WCF endpoint behavior that attaches <see cref="WsSecurityInspector"/> to outgoing SOAP client requests.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> WsSecurityBehavior.cs</para>
    /// </remarks>
    public class WsSecurityBehavior : IEndpointBehavior
    {
        private readonly string _username;
        private readonly string _password;

        /// <summary>
        /// Initializes a new instance of the <see cref="WsSecurityBehavior"/> class with service credentials.
        /// </summary>
        /// <param name="username">The service account username.</param>
        /// <param name="password">The service account password.</param>
        public WsSecurityBehavior(string username, string password)
        {
            _username = username;
            _password = password;
        }

        /// <summary>
        /// Registers the <see cref="WsSecurityInspector"/> on the client runtime.
        /// </summary>
        /// <param name="endpoint">The service endpoint being configured.</param>
        /// <param name="clientRuntime">The client runtime to modify.</param>
        public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime clientRuntime)
        {
            clientRuntime.ClientMessageInspectors.Add(new WsSecurityInspector(_username, _password));
        }

        /// <inheritdoc />
        public void AddBindingParameters(ServiceEndpoint endpoint, BindingParameterCollection bindingParameters) { }

        /// <inheritdoc />
        public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher endpointDispatcher) { }

        /// <inheritdoc />
        public void Validate(ServiceEndpoint endpoint) { }
    }
}
