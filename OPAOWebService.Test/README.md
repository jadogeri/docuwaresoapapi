# OPAOWebService Tests

NUnit 4 tests targeting .NET Framework 4.8, matching the ASMX application.
Use Windows, the .NET Framework 4.8 Developer Pack, Visual Studio MSBuild/web build tools, NuGet and the .NET 10 SDK.
The SDK is build tooling, not the test runtime.

## Folder structure

```text
OPAOWebService.Test/
├── E2E/
│   └── SoapEndpointTests.cs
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
```

Offline unit and integration tests do not require Oracle, iasWorld or populated application configuration.
Existing unit fixtures keep their classic NUnit assertions through `GlobalUsings.cs`; new tests use constraints.
Some older fixtures still check test doubles or contain inspection-only `Assert.Pass` calls. Those are not evidence of production behavior or live database coverage.

## Integration coverage

`ValuationPipelineTests` calls the real `DocuwareWebService` and `TaxService`, including validators, property XML parsing, entity construction and transaction serialization.
Only `ITaxRepository` and `ITransactionManager` are mocked. It checks normalized requests, land-use revision reasons, optional email omission, XML escaping, current assessment selection, next comment numbering, and failure short-circuits.
It does not exercise Oracle SQL, deployed IIS, outbound WS-Security or the actual iasWorld service.

## Opt-in E2E tests

Deploy the application to a **non-production** IIS site first. The URL must end in `.asmx` and must not contain credentials, a query string or a fragment.
If that deployment uses additional authentication, provision an approved test-access arrangement outside the repository; the fixture does not inject authentication credentials.

```powershell
$env:DOCUWARE_E2E_URL = "https://test-host/Services/DocuwareWebService.asmx"
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "TestCategory=E2E"
```

The category filter deliberately selects the `[Explicit]` fixture. An explicit selection without a valid URL fails setup rather than silently passing.
Normal runs, including the existing GitHub Actions workflow, skip E2E. Run the command above explicitly from an environment that can reach the test deployment.

These tests fetch WSDL and send SOAP 1.1/1.2 requests with a missing parcel ID.
They verify the deployed contract and real HTTP/ASMX failure mapping without reaching the valuation update or writing tax records.
They are **not** successful live valuation-update tests. Such tests need separately approved disposable data, external-service configuration and cleanup.

## Diagram exports

From the repository root, with Mermaid CLI and Chrome/Chromium installed:

```powershell
mmdc -i assets/designs/class_diagram.mermaid -o assets/designs/class_diagram.png
mmdc -i assets/designs/architecture.mermaid -o assets/images/architecture.png
```
