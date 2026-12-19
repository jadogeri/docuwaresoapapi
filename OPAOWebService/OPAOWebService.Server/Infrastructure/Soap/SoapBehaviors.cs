using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.Dispatcher;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace OPAOWebService.Server.Infrastructure.Soap
{
    /// <summary>
    /// CoreWCF IDispatchMessageInspector that captures and logs sanitized incoming SOAP envelopes
    /// (with passwords/tokens masked) before deserialization.
    /// </summary>
    public class SoapMessageInspector : IDispatchMessageInspector
    {
        private readonly ILogger<SoapMessageInspector> _logger;

        private static readonly Regex SecretTagRegex = new(
            @"(<(?<tag>[a-zA-Z0-9_:]*?(?:Password|SecurityKey|AuthToken|Token))[^>]*>)(.*?)(</\k<tag>>)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        public SoapMessageInspector(ILogger<SoapMessageInspector> logger)
        {
            _logger = logger;
        }

        public object? AfterReceiveRequest(ref Message request, IClientChannel channel, InstanceContext instanceContext)
        {
            var action = request.Headers.Action ?? "(none)";
            try
            {
                using var buffer = request.CreateBufferedCopy(int.MaxValue);
                var copy = buffer.CreateMessage();
                request = buffer.CreateMessage();

                string rawXml = copy.ToString();
                string sanitized = SecretTagRegex.Replace(rawXml, "$1********$4");
                if (sanitized.Length > 2000) sanitized = sanitized.Substring(0, 2000) + "... [truncated]";

                _logger.LogInformation("CoreWCF SOAP Request received. Action={SoapAction}, Envelope={Envelope}", action, sanitized);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not inspect incoming SOAP envelope for Action={SoapAction}", action);
            }
            return action;
        }

        public void BeforeSendReply(ref Message reply, object correlationState)
        {
            var action = correlationState as string ?? "(none)";
            _logger.LogInformation("CoreWCF SOAP Reply sent. Action={SoapAction}, IsFault={IsFault}", action, reply.IsFault);
        }
    }

    /// <summary>
    /// CoreWCF IErrorHandler converting unhandled C# exceptions into structured SOAP Faults
    /// without leaking stack traces in Production.
    /// </summary>
    public class SoapErrorHandler : IErrorHandler
    {
        private readonly ILogger<SoapErrorHandler> _logger;
        private readonly IHostEnvironment _env;

        public SoapErrorHandler(ILogger<SoapErrorHandler> logger, IHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        public bool HandleError(Exception error)
        {
            _logger.LogError(error, "Unhandled exception inside CoreWCF OPAOService.");
            return true;
        }

        public void ProvideFault(Exception error, MessageVersion version, ref Message fault)
        {
            if (error is FaultException)
                return;

            string safeReason = _env.IsDevelopment()
                ? error.Message
                : "An internal server error occurred while processing the SOAP request.";

            var faultEx = new FaultException(safeReason, new FaultCode("Server"));
            MessageFault messageFault = faultEx.CreateMessageFault();
            fault = Message.CreateMessage(version, messageFault, faultEx.Action);
        }
    }

    /// <summary>
    /// Service behavior attaching SoapMessageInspector and SoapErrorHandler to all CoreWCF endpoints.
    /// </summary>
    public class OpaoSoapServiceBehavior : IServiceBehavior
    {
        private readonly SoapMessageInspector _inspector;
        private readonly SoapErrorHandler _errorHandler;

        public OpaoSoapServiceBehavior(SoapMessageInspector inspector, SoapErrorHandler errorHandler)
        {
            _inspector = inspector;
            _errorHandler = errorHandler;
        }

        public void AddBindingParameters(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase, Collection<ServiceEndpoint> endpoints, BindingParameterCollection bindingParameters)
        {
        }

        public void ApplyDispatchBehavior(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
            foreach (ChannelDispatcherBase dispatcherBase in serviceHostBase.ChannelDispatchers)
            {
                if (dispatcherBase is ChannelDispatcher channelDispatcher)
                {
                    channelDispatcher.ErrorHandlers.Add(_errorHandler);
                    foreach (EndpointDispatcher endpointDispatcher in channelDispatcher.Endpoints)
                    {
                        endpointDispatcher.DispatchRuntime.MessageInspectors.Add(_inspector);
                    }
                }
            }
        }

        public void Validate(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
        }
    }
}
