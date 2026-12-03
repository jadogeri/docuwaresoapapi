using System.Configuration;
using System.ServiceModel;
using System.Web.Services;
using OPAOWebService.Business;
using OPAOWebService.Data.Repositories.Interfaces;
using OPAOWebService.Factories;
using OPAOWebService.Factories.Interfaces;
using OPAOWebService.IasworldTransactionService;
using OPAOWebService.Infrastructure.TransactionServiceProxy;

namespace OPAOWebService.Test.E2E.Support;

/// <summary>Test-only composition root; inherits the unchanged production ASMX WebMethod.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: DummyDocuwareWebService.cs.</remarks>
[WebService(Name = "OPAODocuwareIntegrationService", Namespace = "https://orleansassessors.com")]
[WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
public sealed class DummyDocuwareWebService : DocuwareWebService
{
    public DummyDocuwareWebService() : base(new TaxService(new DummyTaxRepository(),
        new IasWorldTransactionManager(new LoopbackTransactionClientFactory(),
            new TransactionGetRequestFactory()))) { }

    private sealed class DummyTaxRepository : ITaxRepository
    {
        public int GetCurrentTaxYear() => 2026;
        public bool IsValidParcelId(string parcelId, int taxYear) => parcelId != "UNKNOWN" && taxYear == 2026;
    }

    private sealed class LoopbackTransactionClientFactory : ITransactionClientFactory
    {
        public TransactionClient Create(string username, string password)
        {
            var address = new Uri(ConfigurationManager.AppSettings["DUMMY_IASWORLD_URL"]);
            if (address.Scheme != Uri.UriSchemeHttp || address.Host != "127.0.0.1")
                throw new InvalidOperationException("Dummy iasWorld must use IPv4 loopback HTTP.");
            var binding = new BasicHttpBinding(BasicHttpSecurityMode.None)
            {
                UseDefaultWebProxy = false,
                OpenTimeout = TimeSpan.FromSeconds(5),
                CloseTimeout = TimeSpan.FromSeconds(5),
                SendTimeout = TimeSpan.FromSeconds(10),
                ReceiveTimeout = TimeSpan.FromSeconds(10)
            };
            return new TransactionClient(binding, new EndpointAddress(address));
        }
    }
}
