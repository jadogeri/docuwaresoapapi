using OPAOWebService.IasworldTransactionService;
using OPAOWebService.Infrastructure.TransactionServiceProxy;
using System.Collections.Generic;

namespace OPAOWebService.Tests.__Mocks__
{
    public class MockTransactionServiceProxy : ITransactionServiceProxy
    {
        // Control return values
        public string MockXmlResponse { get; set; } = "<PRC/>";
        public TransactionSubmitResponse MockResponse { get; set; } = new TransactionSubmitResponse();
        public bool MockReassignResult { get; set; } = true;
        public bool MockAbandonResult { get; set; } = true;

        public List<string> CallLog { get; } = new List<string>();

        public string GetTransactionXml(TransactionGetRequest req)
        {
            CallLog.Add(nameof(GetTransactionXml));
            return MockXmlResponse;
        }

        public TransactionSubmitResponse ValidateTransactionXml(string xml)
        {
            CallLog.Add(nameof(ValidateTransactionXml));
            return MockResponse;
        }

        public TransactionSubmitResponse SubmitTransactionXml(string xml, TransactionSubmitMode mode)
        {
            CallLog.Add(nameof(SubmitTransactionXml));
            return MockResponse;
        }

        public bool ReassignTransaction(int transactionId, string toUsername)
        {
            CallLog.Add(nameof(ReassignTransaction));
            return MockReassignResult;
        }

        public bool AbandonTransaction(int transactionId)
        {
            CallLog.Add(nameof(AbandonTransaction));
            return MockAbandonResult;
        }
    }
}
