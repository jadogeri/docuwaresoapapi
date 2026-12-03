using System.Net;
using System.Net.Http;
using System.Text;
using System.Xml.Linq;

namespace OPAOWebService.Test.E2E;

/// <summary>Opt-in black-box HTTP tests against a deployed non-production ASMX service.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: SoapEndpointTests.cs.</remarks>
[TestFixture, Category("E2E"), Explicit("Requires an explicitly selected non-production IIS endpoint.")]
public class SoapEndpointTests
{
    private HttpClient client = null!;
    private Uri endpoint = null!;
    private static readonly XNamespace ServiceNs = "https://orleansassessors.com";

    [OneTimeSetUp]
    public void SetUp()
    {
        var url = Environment.GetEnvironmentVariable("DOCUWARE_E2E_URL");
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !uri.AbsolutePath.EndsWith(".asmx", StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            Assert.Fail("Set DOCUWARE_E2E_URL to a non-production HTTP(S) .asmx endpoint without credentials, query or fragment.");
        endpoint = uri!;
        client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(30) };
    }

    [OneTimeTearDown]
    public void TearDown() => client?.Dispose();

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
        XNamespace soap = version == "1.1" ? "http://schemas.xmlsoap.org/soap/envelope/" : "http://www.w3.org/2003/05/soap-envelope";
        var envelope = new XDocument(new XElement(soap + "Envelope",
            new XElement(soap + "Body", new XElement(ServiceNs + "UpdateRealPropertyValuation",
                new XElement(ServiceNs + "ParcelId", ""),
                new XElement(ServiceNs + "ReasonCode", "TEST"),
                new XElement(ServiceNs + "RevisedLand", 0),
                new XElement(ServiceNs + "RevisedBldg", 0),
                new XElement(ServiceNs + "RevisedTot", 0),
                new XElement(ServiceNs + "Notes", "INVALID INPUT TEST"),
                new XElement(ServiceNs + "ManualCode", "TEST"),
                new XElement(ServiceNs + "EmailAddress", "")))));
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Content = new StringContent(envelope.ToString(), Encoding.UTF8,
            version == "1.1" ? "text/xml" : "application/soap+xml");
        var action = ServiceNs.NamespaceName + "/UpdateRealPropertyValuation";
        if (version == "1.1") request.Headers.Add("SOAPAction", "\"" + action + "\"");
        else request.Content.Headers.ContentType!.Parameters.Add(new System.Net.Http.Headers.NameValueHeaderValue("action", "\"" + action + "\""));
        using var response = await client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var document = XDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.Root!.Name, Is.EqualTo(soap + "Envelope"));
        var result = document.Descendants(ServiceNs + "UpdateRealPropertyValuationResult").Single();
        Assert.That(result.Element(ServiceNs + "StatusCode")!.Value, Is.EqualTo("0"));
        Assert.That(result.Element(ServiceNs + "Message")!.Value, Is.EqualTo("ParcelId is required."));
    }
}
