using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.ServiceModel;
using System.Xml.Linq;
using OPAOWebService.IasworldTransactionService;

namespace OPAOWebService.Test.E2E.Support;

/// <summary>Loopback-only WCF dummy implementing the real generated iasWorld contract.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: DummyIasWorldServer.cs.</remarks>
[ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Single)]
public sealed class DummyIasWorldServer : IDummyIasWorldContract, IDisposable
{
    private readonly ServiceHost host;
    public Uri Address { get; }
    public ConcurrentQueue<string> Calls { get; } = new ConcurrentQueue<string>();
    public string? SubmittedXml { get; private set; }
    public TransactionSubmitMode? SubmittedMode { get; private set; }

    public DummyIasWorldServer()
    {
        Address = new Uri("http://127.0.0.1:" + ReservePort() + "/iasworld/");
        host = new ServiceHost(this, Address);
        host.AddServiceEndpoint(typeof(IDummyIasWorldContract), new BasicHttpBinding(BasicHttpSecurityMode.None), "");
        try { host.Open(TimeSpan.FromSeconds(10)); }
        catch { host.Abort(); throw; }
    }

    internal static int ReservePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
        finally { listener.Stop(); }
    }

    public void Reset()
    {
        while (Calls.TryDequeue(out _)) { }
        SubmittedXml = null;
        SubmittedMode = null;
    }

    public string GetTransactionXml(TransactionGetRequest req)
    {
        Calls.Enqueue("Fetch");
        if (req.SubjectId == "MISSING") return "";
        if (req.SubjectId == "BADXML") return "<PRC>";
        return new XElement("PRC",
            new XElement("INFO", new XElement("PARID", req.SubjectId),
                new XElement("TRANS_ID", req.SubjectId == "LOCKED" ? "99" : "0"),
                new XElement("OWNER", "DUMMY OPERATOR")),
            new XElement("PROPERTY",
                new XElement("PARDATS", new XElement("PARDAT", new XElement("LUC", "100"))),
                new XElement("APRVALS", new XElement("APRVAL", new XElement("IASW_ID", "APR1"))),
                new XElement("ASMTS", new XElement("ASMT", new XElement("CUR", "Y"), new XElement("IASW_ID", "AS1"))),
                new XElement("OWNDATS", new XElement("OWNDAT", new XElement("IASW_ID", "OWN1"))),
                new XElement("COMNTS"))).ToString();
    }

    public TransactionSubmitResponse ValidateTransactionXml(string xml)
    {
        Calls.Enqueue("Validate");
        return new TransactionSubmitResponse
        {
            Errors = Parcel(xml) == "VALIDATEFAIL" ? new[] { "Dummy validation rejection" } : null
        };
    }

    public TransactionSubmitResponse SubmitTransactionXml(string xml, TransactionSubmitMode mode)
    {
        Calls.Enqueue("Submit");
        SubmittedXml = xml;
        SubmittedMode = mode;
        return new TransactionSubmitResponse
        {
            TransactionId = 123,
            SubjectId = Parcel(xml),
            Errors = Parcel(xml) == "SUBMITFAIL" ? new[] { "Dummy submission rejection" } : null
        };
    }

    private static string Parcel(string xml) =>
        XElement.Parse(xml).Element("INFO")!.Element("PARAMETERS")!.Element("PARID")!.Value;

    public bool AbandonTransaction(int transactionId) => throw new NotSupportedException();
    public bool ReassignTransaction(int transactionId, string toUsername) => throw new NotSupportedException();

    public void Dispose()
    {
        try { host.Close(TimeSpan.FromSeconds(5)); }
        catch { host.Abort(); }
    }
}

// Server-side synchronous subset of the generated client contract. Using the
// generated client interface directly would also expose duplicate Task operations.
/// <summary>Wire-compatible synchronous subset served by the local dummy.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: DummyIasWorldServer.cs.</remarks>
[ServiceContract(Name = "ITransaction", Namespace = "http://services.tylertech.com/iasworld")]
public interface IDummyIasWorldContract
{
    [OperationContract(Action = "GetTransactionXml", ReplyAction = "http://services.tylertech.com/iasworld/ITransaction/GetTransactionXmlResponse")]
    string GetTransactionXml(TransactionGetRequest req);
    [OperationContract(Action = "ValidateTransactionXml", ReplyAction = "http://services.tylertech.com/iasworld/ITransaction/ValidateTransactionXmlResponse")]
    TransactionSubmitResponse ValidateTransactionXml(string xml);
    [OperationContract(Action = "SubmitTransactionXml", ReplyAction = "http://services.tylertech.com/iasworld/ITransaction/SubmitTransactionXmlResponse")]
    TransactionSubmitResponse SubmitTransactionXml(string xml, TransactionSubmitMode mode);
}
