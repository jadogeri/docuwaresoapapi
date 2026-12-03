using System.Net;
using System.Net.Http;
using System.Text;
using System.Xml.Linq;
using OPAOWebService.IasworldTransactionService;
using OPAOWebService.Test.E2E.Support;

namespace OPAOWebService.Test.E2E;

/// <summary>Hermetic HTTP tests through real ASMX and WCF pipelines with a loopback dummy iasWorld server.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: SoapEndpointTests.cs.</remarks>
[TestFixture, Category("E2E"), NonParallelizable]
public class SoapEndpointTests
{
    private HttpClient client = null!;
    private Uri endpoint = null!;
    private DummyIasWorldServer dummy = null!;
    private LocalAsmxServer application = null!;
    private static readonly XNamespace ServiceNs = "https://orleansassessors.com";

    [OneTimeSetUp]
    public void SetUp()
    {
        dummy = new DummyIasWorldServer();
        application = new LocalAsmxServer(dummy.Address);
        endpoint = application.Endpoint;
        client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(35) };
    }

    [SetUp]
    public void ResetDummy() => dummy.Reset();

    [OneTimeTearDown]
    public void TearDown()
    {
        client?.Dispose();
        try { application?.Dispose(); }
        finally { dummy?.Dispose(); }
    }

    [Test]
    public async Task Wsdl_ExposesCurrentOperationAndResponse()
    {
        using var response = await client.GetAsync(endpoint.AbsoluteUri + "?WSDL");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var wsdl = XDocument.Parse(await response.Content.ReadAsStringAsync());
        XNamespace ns = "http://schemas.xmlsoap.org/wsdl/";
        Assert.That(wsdl.Root!.Name, Is.EqualTo(ns + "definitions"));
        Assert.That((string)wsdl.Root.Attribute("targetNamespace"), Is.EqualTo(ServiceNs.NamespaceName));
        Assert.That(wsdl.Descendants(ns + "operation").Any(x => (string)x.Attribute("name") == "UpdateRealPropertyValuation"), Is.True);
        XNamespace xsd = "http://www.w3.org/2001/XMLSchema";
        Assert.That(wsdl.Descendants(xsd + "complexType").Any(x => (string)x.Attribute("name") == "CamaResTransactionResponse"), Is.True);
    }

    [TestCase("1.1")]
    [TestCase("1.2")]
    public async Task Soap_MissingParcel_ReturnsFailureWithoutUpdatingData(string version)
    {
        var result = await SendAsync(version, "");
        Assert.That(result.Element(ServiceNs + "StatusCode")!.Value, Is.EqualTo("0"));
        Assert.That(result.Element(ServiceNs + "Message")!.Value, Is.EqualTo("ParcelId is required."));
        Assert.That(dummy.Calls, Is.Empty);
    }

    [TestCase("1.1", "user@example.com")]
    [TestCase("1.2", "user@example.com")]
    [TestCase("1.1", "invalid")]
    [TestCase("1.2", null)]
    public async Task Soap_ValidUpdate_SubmitsThroughRealWcfClient(string version, string? email)
    {
        var result = await SendAsync(version, " p1 ", email: email);
        Assert.That(result.Element(ServiceNs + "StatusCode")!.Value, Is.EqualTo("1"));
        Assert.That(result.Element(ServiceNs + "Message")!.Value, Is.EqualTo("Success"));
        Assert.That(dummy.Calls.ToArray(), Is.EqualTo(new[] { "Fetch", "Validate", "Submit" }));
        Assert.That(dummy.SubmittedMode, Is.EqualTo(TransactionSubmitMode.Save));
        var submitted = XElement.Parse(dummy.SubmittedXml!);
        Assert.That(submitted.Descendants("PARID").First().Value, Is.EqualTo("P1"));
        Assert.That(submitted.Descendants("REVTOT").Single().Value, Is.EqualTo("30"));
        Assert.That(submitted.Descendants("COMNT").Single(x => x.HasElements).Element("COMNT")!.Value, Is.EqualTo("A & <B>"));
        Assert.That(submitted.Descendants("EMAIL").Select(x => x.Value),
            Is.EqualTo(email == "user@example.com" ? new[] { "USER@EXAMPLE.COM" } : Array.Empty<string>()));
    }

    [TestCase("UNKNOWN", "does not exist", 0)]
    [TestCase("LOCKED", "DUMMY OPERATOR", 1)]
    [TestCase("MISSING", "does not exist", 1)]
    [TestCase("BADXML", "malformed", 1)]
    [TestCase("VALIDATEFAIL", "validating", 2)]
    [TestCase("SUBMITFAIL", "final submission", 3)]
    public async Task Soap_Failure_StopsAtExpectedBoundary(string parcelId, string message, int calls)
    {
        var result = await SendAsync("1.1", parcelId);
        Assert.That(result.Element(ServiceNs + "StatusCode")!.Value, Is.EqualTo("0"));
        Assert.That(result.Element(ServiceNs + "Message")!.Value, Does.Contain(message));
        Assert.That(dummy.Calls.Count, Is.EqualTo(calls));
        if (calls < 3) Assert.That(dummy.SubmittedXml, Is.Null);
    }

    [Test]
    public async Task Soap_InvalidAmounts_DoesNotReachDummyServer()
    {
        var result = await SendAsync("1.2", "P1", total: 40);
        Assert.That(result.Element(ServiceNs + "StatusCode")!.Value, Is.EqualTo("0"));
        Assert.That(result.Element(ServiceNs + "Message")!.Value, Does.Contain("Computation Mismatch"));
        Assert.That(dummy.Calls, Is.Empty);
    }

    private async Task<XElement> SendAsync(string version, string parcelId, string? email = "user@example.com", int total = 30)
    {
        XNamespace soap = version == "1.1" ? "http://schemas.xmlsoap.org/soap/envelope/" : "http://www.w3.org/2003/05/soap-envelope";
        var envelope = new XDocument(new XElement(soap + "Envelope",
            new XElement(soap + "Body", new XElement(ServiceNs + "UpdateRealPropertyValuation",
                new XElement(ServiceNs + "ParcelId", parcelId),
                new XElement(ServiceNs + "ReasonCode", "TEST"),
                new XElement(ServiceNs + "RevisedLand", 10),
                new XElement(ServiceNs + "RevisedBldg", 20),
                new XElement(ServiceNs + "RevisedTot", total),
                new XElement(ServiceNs + "Notes", "a & <b>"),
                new XElement(ServiceNs + "ManualCode", "TEST"),
                new XElement(ServiceNs + "EmailAddress", email)))));
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Content = new StringContent(envelope.ToString(), Encoding.UTF8,
            version == "1.1" ? "text/xml" : "application/soap+xml");
        var action = ServiceNs.NamespaceName + "/UpdateRealPropertyValuation";
        if (version == "1.1") request.Headers.Add("SOAPAction", "\"" + action + "\"");
        else request.Content.Headers.ContentType!.Parameters.Add(new System.Net.Http.Headers.NameValueHeaderValue("action", "\"" + action + "\""));
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), text);
        var document = XDocument.Parse(text);
        Assert.That(document.Root!.Name, Is.EqualTo(soap + "Envelope"));
        return document.Descendants(ServiceNs + "UpdateRealPropertyValuationResult").Single();
    }
}
