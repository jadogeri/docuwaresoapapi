using System.IO;
using System.Net;
using System.Web;
using System.Web.Hosting;
using System.Xml.Linq;

namespace OPAOWebService.Test.E2E.Support;

/// <summary>Hosts the actual ASP.NET ASMX pipeline in an isolated test application and serves it over loopback HTTP.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: LocalAsmxServer.cs.</remarks>
public sealed class LocalAsmxServer : IDisposable
{
    private readonly HttpListener listener = new HttpListener();
    private readonly string directory;
    private readonly AspNetApplication application;
    private readonly AppDomain applicationDomain = null!;
    private readonly Task acceptLoop;
    public Uri Endpoint { get; }

    public LocalAsmxServer(Uri dummyIasWorld)
    {
        Endpoint = new Uri("http://127.0.0.1:" + DummyIasWorldServer.ReservePort() + "/DocuwareWebService.asmx");
        directory = Path.Combine(Path.GetTempPath(), "opao-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(directory, "bin"));
        try
        {
            var output = Path.GetDirectoryName(typeof(LocalAsmxServer).Assembly.Location)!;
            foreach (var file in Directory.GetFiles(output, "*.dll"))
                File.Copy(file, Path.Combine(directory, "bin", Path.GetFileName(file)));
            File.WriteAllText(Path.Combine(directory, "DocuwareWebService.asmx"),
                "<%@ WebService Language=\"C#\" Class=\"OPAOWebService.Test.E2E.Support.DummyDocuwareWebService, OPAOWebService.Test\" %>");
            new XDocument(new XElement("configuration",
                new XElement("appSettings",
                    new XElement("add", new XAttribute("key", "DUMMY_IASWORLD_URL"), new XAttribute("value", dummyIasWorld.AbsoluteUri)),
                    new XElement("add", new XAttribute("key", "SUBMIT_MODE"), new XAttribute("value", "Save"))),
                new XElement("system.web",
                    new XElement("compilation", new XAttribute("targetFramework", "4.8")),
                    new XElement("webServices", new XElement("protocols",
                        new XElement("clear"),
                        new XElement("add", new XAttribute("name", "HttpSoap")),
                        new XElement("add", new XAttribute("name", "HttpSoap12")),
                        new XElement("add", new XAttribute("name", "Documentation")))))))
                .Save(Path.Combine(directory, "web.config"));
            application = (AspNetApplication)ApplicationHost.CreateApplicationHost(typeof(AspNetApplication), "/", directory);
            applicationDomain = application.GetApplicationDomain();
            listener.Prefixes.Add(Endpoint.GetLeftPart(UriPartial.Authority) + "/");
            listener.Start();
            acceptLoop = Task.Run(AcceptAsync);
        }
        catch
        {
            listener.Close();
            if (applicationDomain != null) AppDomain.Unload(applicationDomain);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            throw;
        }
    }

    private async Task AcceptAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try { context = await listener.GetContextAsync(); }
            catch (HttpListenerException) { return; }
            catch (ObjectDisposedException) { return; }
            try
            {
                using var body = new MemoryStream();
                await context.Request.InputStream.CopyToAsync(body);
                var response = application.Process(context.Request.HttpMethod, context.Request.Url!.Query.TrimStart('?'),
                    context.Request.ContentType, context.Request.Headers["SOAPAction"], body.ToArray(), Endpoint.Port);
                context.Response.StatusCode = response.StatusCode;
                context.Response.ContentType = response.ContentType;
                context.Response.ContentLength64 = response.Body.Length;
                await context.Response.OutputStream.WriteAsync(response.Body, 0, response.Body.Length);
            }
            catch
            {
                context.Response.StatusCode = 500;
            }
            finally { context.Response.Close(); }
        }
    }

    public void Dispose()
    {
        listener.Close();
        acceptLoop.GetAwaiter().GetResult();
        AppDomain.Unload(applicationDomain);
        Directory.Delete(directory, true);
    }
}

/// <summary>Cross-AppDomain bridge into the real System.Web request dispatcher.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: LocalAsmxServer.cs.</remarks>
public sealed class AspNetApplication : MarshalByRefObject
{
    public override object InitializeLifetimeService() => null!;

    public AspNetResponse Process(string method, string query, string? contentType, string? soapAction, byte[] body, int port)
    {
        using var request = new AsmxWorkerRequest(method, query, contentType, soapAction, body, port);
        HttpRuntime.ProcessRequest(request);
        if (!request.Completed.WaitOne(TimeSpan.FromSeconds(25)))
            throw new TimeoutException("Local ASP.NET request did not complete.");
        return request.Response;
    }

    public AppDomain GetApplicationDomain() => AppDomain.CurrentDomain;
}

/// <summary>Serializable HTTP result from the isolated ASP.NET application.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: LocalAsmxServer.cs.</remarks>
[Serializable]
public sealed class AspNetResponse
{
    public int StatusCode = 200;
    public string ContentType = "text/xml; charset=utf-8";
    public byte[] Body = Array.Empty<byte>();
}

/// <summary>Adapts a loopback HTTP request to ASP.NET without replacing its ASMX dispatcher.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: LocalAsmxServer.cs.</remarks>
internal sealed class AsmxWorkerRequest : SimpleWorkerRequest, IDisposable
{
    private readonly string method;
    private readonly string? contentType;
    private readonly string? soapAction;
    private readonly byte[] body;
    private readonly int port;
    private readonly MemoryStream output = new MemoryStream();
    public ManualResetEvent Completed { get; } = new ManualResetEvent(false);
    public AspNetResponse Response { get; } = new AspNetResponse();

    public AsmxWorkerRequest(string method, string query, string? contentType, string? soapAction, byte[] body, int port)
        : base("DocuwareWebService.asmx", query, TextWriter.Null)
    {
        this.method = method;
        this.contentType = contentType;
        this.soapAction = soapAction;
        this.body = body;
        this.port = port;
    }

    public override string GetHttpVerbName() => method;
    public override string GetServerName() => "127.0.0.1";
    public override string GetLocalAddress() => "127.0.0.1";
    public override int GetLocalPort() => port;
    public override byte[] GetPreloadedEntityBody() => body;
    public override int GetTotalEntityBodyLength() => body.Length;
    public override bool IsEntireEntityBodyIsPreloaded() => true;
    public override string GetKnownRequestHeader(int index) =>
        index == HeaderContentType ? contentType! :
        index == HeaderContentLength ? body.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) :
        index == HeaderHost ? "127.0.0.1:" + port : base.GetKnownRequestHeader(index);
    public override string[][] GetUnknownRequestHeaders() =>
        soapAction == null ? Array.Empty<string[]>() : new[] { new[] { "SOAPAction", soapAction } };
    public override void SendStatus(int statusCode, string statusDescription) => Response.StatusCode = statusCode;
    public override void SendKnownResponseHeader(int index, string value)
    {
        if (index == HeaderContentType) Response.ContentType = value;
    }
    public override void SendUnknownResponseHeader(string name, string value) { }
    public override void SendResponseFromMemory(byte[] data, int length) => output.Write(data, 0, length);
    public override void FlushResponse(bool finalFlush) { }
    public override void EndOfRequest()
    {
        Response.Body = output.ToArray();
        Completed.Set();
    }
    public void Dispose() { output.Dispose(); Completed.Dispose(); }
}
