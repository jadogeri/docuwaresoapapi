using System.Diagnostics;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Dispatcher;

namespace OPAOWebService.Server.Infrastructure.Security
{
    /// <summary>
    /// Custom client message inspector that intercepts outgoing SOAP requests
    /// and injects <see cref="WsSecurityHeader"/> into the SOAP headers.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> WsSecurityInspector.cs</para>
    /// </remarks>
    public class WsSecurityInspector : IClientMessageInspector
    {
        private readonly string _username;
        private readonly string _password;

        /// <summary>
        /// Initializes a new instance of the <see cref="WsSecurityInspector"/> class with service credentials.
        /// </summary>
        /// <param name="username">The service account username.</param>
        /// <param name="password">The service account password.</param>
        public WsSecurityInspector(string username, string password)
        {
            _username = username;
            _password = password;
        }

        /// <summary>
        /// Intercepts outgoing SOAP requests to attach the custom WS-Security header before transmission.
        /// </summary>
        /// <param name="request">The outgoing SOAP <see cref="Message"/>.</param>
        /// <param name="channel">The WCF client channel.</param>
        /// <returns>Always returns <see langword="null"/> as no correlation state is required.</returns>
        public object BeforeSendRequest(ref Message request, IClientChannel channel)
        {
            int existingIndex = request.Headers.FindHeader("Security", WsSecurityHeader.WsseNamespace);
            if (existingIndex >= 0)
            {
                request.Headers.RemoveAt(existingIndex);
            }

            request.Headers.Add(new WsSecurityHeader(_username, _password));

            // Log outgoing SOAP envelope (redact password before sharing!)
            Debug.WriteLine("=== OUTGOING SOAP REQUEST ===");
            Debug.WriteLine(request.ToString());

            return null!;
        }

        /// <summary>
        /// Inspects incoming SOAP responses after receipt.
        /// </summary>
        /// <param name="reply">The incoming SOAP <see cref="Message"/>.</param>
        /// <param name="correlationState">State returned from <see cref="BeforeSendRequest"/>.</param>
        public void AfterReceiveReply(ref Message reply, object correlationState) { }
    }
}
