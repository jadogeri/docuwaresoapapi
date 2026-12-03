# OPAOWebService Tests

NUnit 4 tests targeting .NET Framework 4.8, matching the ASMX application.
Use Windows, the .NET Framework 4.8 Developer Pack, Visual Studio MSBuild/web build tools, NuGet and the .NET 10 SDK.
The SDK is build tooling, not the test runtime.

## Folder structure

```text
OPAOWebService.Test/
├── E2E/
│   ├── SoapEndpointTests.cs
│   └── Support/
│       ├── DummyDocuwareWebService.cs
│       ├── DummyIasWorldServer.cs
│       └── LocalAsmxServer.cs
├── Integration/
│   └── ValuationPipelineTests.cs
├── Unit/
│   ├── Business/Validators/
│   ├── DTO/Requests/
│   ├── DTO/Responses/
│   ├── Data/Constants/
│   ├── Data/Providers/
│   ├── Data/Repositories/
│   ├── Factories/
│   ├── Infrastructure/Helpers/
│   ├── Infrastructure/Proxy/
│   ├── Models/DataContracts/
│   ├── Models/Entities/
│   ├── Models/Exceptions/
│   ├── Services/
│   └── Utils/
├── __Mocks__/
├── GlobalUsings.cs
├── OPAOWebService.Test.csproj
└── README.md
```

## Build and run

From the repository root in a Visual Studio Developer PowerShell:

```powershell
nuget restore OPAOWebService.sln
msbuild OPAOWebService.sln /p:Configuration=Release /p:Platform="Any CPU" /restore
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "FullyQualifiedName~.Unit."
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "TestCategory=Integration"
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "TestCategory=E2E"
```

All three suites run without Oracle, live iasWorld, credentials or populated application configuration.
Existing unit fixtures keep their classic NUnit assertions through `GlobalUsings.cs`; new tests use constraints.
Some older fixtures still check test doubles or contain inspection-only `Assert.Pass` calls. Those are not evidence of production behavior or live database coverage.

## Integration coverage

`ValuationPipelineTests` calls the real `DocuwareWebService` and `TaxService`, including validators, property XML parsing, entity construction and transaction serialization.
Only `ITaxRepository` and `ITransactionManager` are mocked. It checks normalized requests, land-use revision reasons, optional email omission, XML escaping, current assessment selection, next comment numbering, and failure short-circuits.
It does not exercise Oracle SQL, deployed IIS, outbound WS-Security or the actual iasWorld service.

## Dummy-server E2E tests

No deployed service or `DOCUWARE_E2E_URL` is needed. `SoapEndpointTests` automatically starts two temporary, IPv4-loopback-only HTTP endpoints on available ports:

```mermaid
flowchart LR
    Test["HTTP test client"] --> ASMX["Actual ASP.NET ASMX dispatcher"]
    ASMX --> Service["Inherited production DocuwareWebService WebMethod"]
    Service --> Tax["Real TaxService and validators"]
    Tax --> Repo["Deterministic test-only tax repository"]
    Tax --> Manager["Real IasWorldTransactionManager"]
    Manager --> Proxy["Real TransactionServiceProxy and generated TransactionClient"]
    Proxy --> Dummy["Loopback WCF dummy iasWorld server"]
```

`LocalAsmxServer` forwards loopback HTTP requests into a separate ASP.NET application domain using `HttpRuntime` and `SimpleWorkerRequest`.
ASP.NET performs the real ASMX dispatch, parameter binding, SOAP serialization and WSDL generation; the helper does not fabricate SOAP responses.
The test-only `DummyDocuwareWebService` subclass inherits the production WebMethod unchanged and injects the deterministic repository plus a loopback-only WCF client factory.
The manager, proxy, generated client, business logic, validators and XML models are the production implementations.

Fourteen tests cover WSDL, SOAP 1.1 and 1.2 successful updates, missing required input, invalid totals, optional email, escaped note text, unknown/missing parcels, locked records, malformed upstream XML and upstream validation/submission failures.
Successful cases assert the dummy received `Fetch`, `Validate`, then `Submit`, along with expected transaction XML and `Save` mode.
Failures assert processing stops at the correct boundary.

E2E tests now run with ordinary `dotnet test` and the existing CI workflow; they are no longer `[Explicit]`.
The fixture closes both servers, unloads the temporary ASP.NET application domain and removes its generated application directory.
Run fixtures non-parallel to avoid ASP.NET host lifecycle interference.

On Windows, HTTP.sys loopback hosting may require URL-reservation privileges. If the host reports access denied, use an authorized elevated Developer PowerShell for these local tests.
No IIS installation or separately running server is needed, but the .NET Framework `System.Web`/ASMX runtime is required.

These are hermetic application E2E tests, **not** a production deployment certification.
Oracle is replaced by a deterministic repository, and the dummy uses `BasicHttpBinding` without real iasWorld WS-Security.
The suite does not verify Oracle SQL, live iasWorld behavior, production WS-Security, HTTPS, IIS configuration or inbound authentication.

## Diagram exports

From the repository root, with Mermaid CLI and Chrome/Chromium installed:

```powershell
mmdc -i assets/designs/class_diagram.mermaid -o assets/designs/class_diagram.png
mmdc -i assets/designs/architecture.mermaid -o assets/images/architecture.png
```
