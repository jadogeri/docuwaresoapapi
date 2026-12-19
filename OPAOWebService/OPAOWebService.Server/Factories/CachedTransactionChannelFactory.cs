using IasworldTransactionService;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security;
using System;
using System.Collections.Concurrent;
using System.ServiceModel;

namespace OPAOWebService.Server.Factories
{
    /// <summary>
    /// Caches ChannelFactory&lt;Transaction&gt; instances per endpoint URL as a Singleton to avoid
    /// costly WCF factory reconstruction on every outbound iasWorld call.
    /// </summary>
    public sealed class CachedTransactionChannelFactory : IDisposable
    {
        private readonly ITransactionBindingProvider _bindingProvider;
        private readonly ConcurrentDictionary<string, ChannelFactory<ITransaction>> _factories = new(StringComparer.OrdinalIgnoreCase);

        public CachedTransactionChannelFactory(ITransactionBindingProvider bindingProvider)
        {
            _bindingProvider = bindingProvider ?? throw new ArgumentNullException(nameof(bindingProvider));
        }

        public ITransaction CreateChannel(string endpointUrl, string username, string password)
        {
            var cacheKey = $"{endpointUrl}|{username}";
            var factory = _factories.GetOrAdd(cacheKey, _ =>
            {
                var binding = _bindingProvider.GetBinding(endpointUrl);
                var address = new EndpointAddress(endpointUrl);
                var cf = new ChannelFactory<ITransaction>(binding, address);
                cf.Credentials.UserName.UserName = username;
                cf.Credentials.UserName.Password = password;
                cf.Endpoint.EndpointBehaviors.Add(new WsSecurityBehavior(username, password));
                return cf;
            });

            if (factory.State is CommunicationState.Faulted or CommunicationState.Closed)
            {
                _factories.TryRemove(cacheKey, out _);
                return CreateChannel(endpointUrl, username, password);
            }

            return factory.CreateChannel();
        }

        public void Dispose()
        {
            foreach (var kv in _factories)
            {
                try
                {
                    if (kv.Value.State == CommunicationState.Opened)
                        kv.Value.Close();
                    else
                        kv.Value.Abort();
                }
                catch
                {
                    kv.Value.Abort();
                }
            }
            _factories.Clear();
        }
    }
}
