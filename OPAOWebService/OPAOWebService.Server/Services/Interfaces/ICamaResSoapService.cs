using CoreWCF;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;

namespace OPAOWebService.Server.Services.Interfaces
{
    [ServiceContract(Name = ServiceNames.CamaResOperations, Namespace = ServiceNamespaces.CamaRes)]
    public interface ICamaResSoapService
    {
        [OperationContract]
        Task<SoapAuthenticateResponse> Authenticate(SoapAuthenticateRequest request);

        [OperationContract]
        Task<CamaResTransactionResponse> UpdateRealPropertyValuation(CamaResTransactionRequest request);

        [OperationContract]
        Dictionary<string, string> ShowEnvironmentDataFields();
    }
}
