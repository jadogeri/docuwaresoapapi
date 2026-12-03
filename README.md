# 🌐OPAOWebService

## **SOAP WCF Web Service**

**Author:** Joseph Adogeri

**Version:** 1.0.0

**Date:** March 31, 2026

---

## Description

C# ASP.NET ASMX SOAP service that accepts DocuWare property valuation updates and coordinates Oracle lookups and outbound iasWorld WCF transactions. The application and tests target **.NET Framework 4.8**.

## Authors

- [joseph adogeri](https://www.github.com/jadogeri)
- [josephadogeriopao](https://github.com/josephadogeriopao)

## 📋 Table of Contents

- [🏗 Project Overview](#project-overview)
- [🏛 Architecture](#architecture)
- [6-Tier Layered Service Architecture Diagram](#six-layered-service)
- [🧩 Class Diagram](#class-diagram)
- [📁 Project Folder Structure](#folder-structure)
- [⚙️ Workflow & Interaction Diagrams](#workflow-diagrams)
- [🚀 Service Endpoints & API Reference](#api-reference)
- [💎 Technology Stack](#technology-stack)
- [🛠 Prerequisites](#prerequisites)
- [🚀 Getting Started](#getting-started)
- [🧪 Testing the Service](#testing-the-service)

<a id="project-overview"></a>
## **🏗 Project Overview**

`Services/DocuwareWebService.asmx` exposes `UpdateRealPropertyValuation`. The service normalizes required strings, maps them to `CamaResTransactionRequest`, calls `ITaxService` and returns `CamaResTransactionResponse`.

`TaxService` validates input, checks the current Oracle tax year and parcel, fetches the existing iasWorld record, verifies the lock, and builds a `CamaResTransaction` containing `Appraisal`, `Assessment`, `Note` and optional `Owner` data. `IasWorldTransactionManager` handles XML retrieval, validation and submission through `TransactionServiceProxy`.

Personal-property request and transaction models exist, but **no personal-property WebMethod is currently exposed**.

<a id="architecture"></a>
## **🏛 Architecture**

| Layer | Responsibility | Current components |
|---|---|---|
| Hosting | ASP.NET ASMX hosting on IIS | `Global.asax`, `web.config`, `DocuwareWebService.asmx` |
| Security | Outbound WCF credentials and token serialization | `CustomCredentials`, `CustomSecurityTokenManager`, `CustomTokenSerializer` |
| Service Interface | Request normalization and response/error mapping | `IDocuwareWebService`, `DocuwareWebService`, request/response DTOs |
| Business Logic | Validation and valuation transaction construction | `ITaxService`, `TaxService`, validators |
| Data Access | Parameterized Oracle queries and connection configuration | `ITaxRepository`, `TaxRepository`, `DatabaseConnection`, `DatabaseQueries` |
| Infrastructure | iasWorld lifecycle, XML validation, logging and factories | `ITransactionManager`, `IasWorldTransactionManager`, `TransactionServiceProxy`, `LoggingConfig` |

The inbound endpoint is **ASMX**, not a hosted `.svc` service. WCF is used for the outbound iasWorld client. The custom token classes do not establish inbound ASMX authentication; configure IIS access restrictions separately.

<a id="six-layered-service"></a>
### 6-Tier Layered Service Architecture Diagram

![Layered service architecture](assets/images/architecture.png)

Editable source: [architecture.mermaid](assets/designs/architecture.mermaid).

<a id="class-diagram"></a>
### 🧩 Class Structure

Current interfaces, inheritance and dependencies are shown below. `BaseValidator` is abstract, and validators implement `IsValid()`. `TaxService` receives an `ITransactionManager`, not client factories directly.

<details>
<summary><b>🔍 Click to view Class Diagram</b></summary>

```mermaid
classDiagram
    direction TB
    class WebService
    class IDocuwareWebService {
        <<interface>>
        +UpdateRealPropertyValuation(ParcelId, ReasonCode, RevisedLand, RevisedBldg, RevisedTot, Notes, ManualCode, EmailAddress) CamaResTransactionResponse
    }
    class DocuwareWebService
    class ITaxService {
        <<interface>>
        +UpdateRealPropertyValuation(CamaResTransactionRequest request) int
    }
    class TaxService
    class ITaxRepository {
        <<interface>>
        +GetCurrentTaxYear() int
        +IsValidParcelId(string parcelId, int taxYear) bool
    }
    class TaxRepository
    class IDatabaseConnection {
        <<interface>>
        +GetConnectionString() string
        +CreateConnection() OracleConnection
    }
    class DatabaseConnection
    class ITransactionManager {
        <<interface>>
        +Fetch(string parcelId, int taxYear, string transactionName) ValueTuple
        +VerifyUnlocked(Information information) void
        +Validate(Transaction transaction) string
        +Submit(Transaction transaction, string transactionXml) void
    }
    class IasWorldTransactionManager
    class ITransactionServiceProxy {
        <<interface>>
    }
    class TransactionServiceProxy
    class ITransactionClientFactory {
        <<interface>>
    }
    class TransactionClientFactory
    class ITransactionGetRequestFactory {
        <<interface>>
    }
    class TransactionGetRequestFactory
    class TransactionClient
    class IValidator {
        <<interface>>
        +IsValid() bool
    }
    class IValidationError {
        <<interface>>
        +string ErrorMessage
    }
    class BaseValidator {
        <<abstract>>
        +IsValid()* bool
    }
    class AppraisedValidator
    class MetaValidator
    class TaxYearValidator
    class XmlValidator
    class EmailValidator
    class BaseTransactionRequest {
        <<abstract>>
        +string ParcelId
    }
    class CamaResTransactionRequest
    class PersonalPropertyStatusRequest
    class BaseTransactionResponse {
        <<abstract>>
        +int StatusCode
        +string Message
    }
    class CamaResTransactionResponse
    class IXElement {
        <<interface>>
        +ToXElement() XElement
    }
    class Transaction {
        <<abstract>>
        +string ParcelId
        +int TaxYear
        +ToXmlString() string
        +ToXElement() XElement
    }
    class CamaResTransaction
    class PersonalPropertyTransaction
    class TransactionFormat
    class Information
    class Property
    class Appraisal
    class Assessment
    class Note
    class Owner
    class Asset

    WebService <|-- DocuwareWebService
    IDocuwareWebService <|.. DocuwareWebService
    ITaxService <|.. TaxService
    ITaxRepository <|.. TaxRepository
    IDatabaseConnection <|.. DatabaseConnection
    ITransactionManager <|.. IasWorldTransactionManager
    ITransactionServiceProxy <|.. TransactionServiceProxy
    ITransactionClientFactory <|.. TransactionClientFactory
    ITransactionGetRequestFactory <|.. TransactionGetRequestFactory
    DocuwareWebService --> ITaxService : injects
    DocuwareWebService ..> CamaResTransactionRequest : creates
    DocuwareWebService ..> CamaResTransactionResponse : returns
    TaxService --> ITaxRepository : injects
    TaxService --> ITransactionManager : injects
    TaxService ..> Information : parses
    TaxService ..> Property : parses
    TaxService ..> CamaResTransaction : creates
    TaxService ..> AppraisedValidator
    TaxService ..> MetaValidator
    TaxService ..> TaxYearValidator
    TaxService ..> EmailValidator
    TaxRepository ..> DatabaseConnection : creates
    IasWorldTransactionManager --> ITransactionClientFactory : injects
    IasWorldTransactionManager --> ITransactionGetRequestFactory : injects
    IasWorldTransactionManager ..> TransactionServiceProxy : creates
    IasWorldTransactionManager ..> XmlValidator
    IasWorldTransactionManager ..> TransactionFormat
    TransactionServiceProxy --> ITransactionClientFactory : injects
    TransactionClientFactory ..> TransactionClient : configures
    IValidator <|.. BaseValidator
    IValidator <|.. EmailValidator
    BaseValidator <|-- AppraisedValidator
    BaseValidator <|-- MetaValidator
    BaseValidator <|-- TaxYearValidator
    BaseValidator <|-- XmlValidator
    IValidationError <|.. AppraisedValidator
    IValidationError <|.. MetaValidator
    IValidationError <|.. TaxYearValidator
    IValidationError <|.. XmlValidator
    BaseTransactionRequest <|-- CamaResTransactionRequest
    BaseTransactionRequest <|-- PersonalPropertyStatusRequest
    BaseTransactionResponse <|-- CamaResTransactionResponse
    IXElement <|.. Transaction
    IXElement <|.. Appraisal
    IXElement <|.. Assessment
    IXElement <|.. Note
    IXElement <|.. Owner
    IXElement <|.. Asset
    Transaction <|-- CamaResTransaction
    Transaction <|-- PersonalPropertyTransaction
    TransactionFormat --> Transaction : wraps
    CamaResTransaction --> Appraisal
    CamaResTransaction --> Assessment
    CamaResTransaction --> Note
    CamaResTransaction --> Owner
    PersonalPropertyTransaction --> Asset

    style DocuwareWebService fill:#ffb74d,stroke:#e65100,color:#000
    style TaxService fill:#81d4fa,stroke:#01579b,color:#000
    style IasWorldTransactionManager fill:#81d4fa,stroke:#01579b,color:#000
    style TransactionServiceProxy fill:#81d4fa,stroke:#01579b,color:#000
    style TaxRepository fill:#a5d6a7,stroke:#2e7d32,color:#000
    style DatabaseConnection fill:#a5d6a7,stroke:#2e7d32,color:#000
    style TransactionClientFactory fill:#80cbc4,stroke:#004d40,color:#000
    style TransactionGetRequestFactory fill:#80cbc4,stroke:#004d40,color:#000
```

</details>

Editable source: [class_diagram.mermaid](assets/designs/class_diagram.mermaid). [PNG export](assets/designs/class_diagram.png).
`Fetch` returns `(XElement InfoNode, XElement PropertyNode)`; the diagram abbreviates that return type as `ValueTuple`.
`WebService` is the framework base class; `TransactionClient` is generated under `Connected Services`.

<a id="folder-structure"></a>
### 📁 Project Folder Structure :

Tracked directories and selected key files are shown below. Generated `bin/`, `obj/`, restored `packages/`, runtime logs and local secrets are omitted.
`App_Data/` and `logs/` are project-declared/runtime folders, not tracked source directories.

```text
.
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── workflows/dotnet-ci.yml
│   └── pull_request_template.md
├── OPAOWebService/
│   ├── App_Config/                    # Local config templates
│   ├── Business/
│   │   ├── Interfaces/ITaxService.cs
│   │   ├── Validators/
│   │   │   └── Interfaces/            # BaseValidator, IValidator, IValidationError
│   │   └── TaxService.cs
│   ├── Connected Services/
│   │   └── IasworldTransactionService/Reference.cs
│   ├── DTO/
│   │   ├── Requests/                  # Base, CamaRes and PersonalProperty requests
│   │   └── Responses/                 # Base and CamaRes responses
│   ├── Data/
│   │   ├── Constants/
│   │   ├── Providers/Interfaces/
│   │   └── Repositories/Interfaces/
│   ├── Factories/
│   │   └── Interfaces/
│   ├── Infrastructure/
│   │   ├── Helpers/
│   │   ├── Logger/Interfaces/
│   │   ├── Proxy/Interfaces/
│   │   └── Security/
│   ├── Models/
│   │   ├── DataContracts/             # Transactions, Information, Property
│   │   ├── Entities/Interfaces/       # IXElement and XML entities
│   │   └── Exceptions/
│   ├── Properties/
│   ├── Services/
│   │   ├── Interfaces/IDocuwareWebService.cs
│   │   ├── DocuwareWebService.asmx
│   │   └── DocuwareWebService.asmx.cs
│   ├── Utils/
│   ├── Global.asax
│   ├── Global.asax.cs
│   ├── OPAOWebService.csproj
│   ├── packages.config
│   └── web.config
├── OPAOWebService.Test/
│   ├── E2E/
│   │   ├── SoapEndpointTests.cs
│   │   └── Support/                   # Local ASMX host and dummy iasWorld server
│   ├── Integration/ValuationPipelineTests.cs
│   ├── Unit/                          # Mirrors tested application areas
│   ├── __Mocks__/
│   ├── GlobalUsings.cs
│   ├── OPAOWebService.Test.csproj
│   └── README.md
├── assets/
│   ├── designs/                       # Mermaid sources and class diagram PNG
│   └── images/architecture.png
├── OPAOWebService.sln
├── README.md
├── CONTRIBUTING.md
├── SECURITY.md
└── web.config                         # Repository-level configuration
```

Validator interfaces currently use the namespace `OPAOWebService.Business.Interfaces`, despite living in `Business/Validators/Interfaces`.
Likewise, `IasWorldTransactionManager` and `TransactionServiceProxy` use `OPAOWebService.Infrastructure.TransactionServiceProxy`, despite living in `Infrastructure/Proxy`.
The existing file `IValidatorError.cs` declares **`IValidationError`**; the diagram uses the declared type name.
`DTO/Requests/PersonalPropertyTransactionRequest.cs` currently declares **`PersonalPropertyStatusRequest`**; the diagram likewise uses the actual type, not the filename.

<a id="workflow-diagrams"></a>
## ⚙️ Workflow & Interaction Diagrams

### 🔄 Process Flow : `UpdateRealPropertyValuation`

```mermaid
---
title: UpdateRealPropertyValuation Logic
---
flowchart TD
    Start([SOAP request]) --> Normalize[Trim and uppercase required strings]
    Normalize --> Year[Get current Oracle tax year]
    Year --> Input[Validate tax year, metadata and appraisal amounts]
    Input --> Parcel{Parcel exists?}
    Parcel -- No --> Failure[Map exception to failure response]
    Parcel -- Yes --> Fetch[ITransactionManager.Fetch]
    Fetch --> Xml[Validate XML and parse INFO and PROPERTY]
    Xml --> Lock{Parcel locked?}
    Lock -- Yes --> Failure
    Lock -- No --> Build[Build appraisal, assessment, note and optional owner]
    Build --> Format[Format CamaResTransaction XML]
    Format --> Validate[Validate with iasWorld]
    Validate --> Submit[Submit using configured SUBMIT_MODE]
    Submit --> Success([StatusCode 1 / Success])
    Normalize -. exception .-> Failure
    Year -. exception .-> Failure
    Input -. exception .-> Failure
    Fetch -. exception .-> Failure
    Xml -. exception .-> Failure
    Validate -. exception .-> Failure
    Submit -. exception .-> Failure
    Failure --> End([StatusCode 0 / Message])
```

### 📡 API Sequence

```mermaid
---
title: UpdateRealPropertyValuation Sequence
---
sequenceDiagram
    participant Client as DocuWare
    participant WS as DocuwareWebService
    participant TS as TaxService
    participant TR as TaxRepository
    participant TM as IasWorldTransactionManager
    participant Proxy as TransactionServiceProxy
    participant IAS as iasWorld
    Client->>WS: UpdateRealPropertyValuation(...)
    WS->>TS: UpdateRealPropertyValuation(CamaResTransactionRequest)
    TS->>TR: GetCurrentTaxYear()
    TR-->>TS: taxYear
    Note over TS: Validate tax year, metadata and amounts
    TS->>TR: IsValidParcelId(parcelId, taxYear)
    TR-->>TS: true
    TS->>TM: Fetch(parcelId, taxYear, CAMA_RES)
    TM->>Proxy: GetTransactionXml(request)
    Proxy->>IAS: GetTransactionXml(request)
    IAS-->>TM: XML via proxy
    TM-->>TS: INFO and PROPERTY nodes
    TS->>TM: VerifyUnlocked(information)
    Note over TS: Build CamaResTransaction and XML entities
    TS->>TM: Validate(transaction)
    TM->>Proxy: ValidateTransactionXml(xml)
    Proxy->>IAS: ValidateTransactionXml(xml)
    IAS-->>TM: response via proxy
    TM-->>TS: transactionXml
    TS->>TM: Submit(transaction, transactionXml)
    TM->>Proxy: SubmitTransactionXml(xml, submitMode)
    Proxy->>IAS: SubmitTransactionXml(xml, submitMode)
    IAS-->>TM: response via proxy
    TS-->>WS: TransactionStatusCodes.SUCCESS
    WS-->>Client: CamaResTransactionResponse
    Note over WS,TS: Exceptions stop processing and map to StatusCode 0
```

<a id="api-reference"></a>
## **🚀 Service Endpoints & API Reference**

<a id="UpdateRealPropertyValuation"></a>
### 1 UpdateRealPropertyValuation

- **Endpoint:** `/Services/DocuwareWebService.asmx`
- **WSDL:** `/Services/DocuwareWebService.asmx?WSDL`
- **Service name:** `OPAODocuwareIntegrationService`
- **Namespace:** `https://orleansassessors.com`
- **SOAP action:** `https://orleansassessors.com/UpdateRealPropertyValuation`
- **Response:** `CamaResTransactionResponse`

Paths are relative to the deployed application root. Check the deployment's WSDL for its enabled SOAP bindings.

| Parameter | Type | Behavior |
|---|---|---|
| `ParcelId` | string | Required; trimmed and uppercased |
| `ReasonCode` | string | Required; trimmed and uppercased |
| `RevisedLand` | int | Non-negative land value |
| `RevisedBldg` | int | Non-negative building value |
| `RevisedTot` | int | Must equal land plus building |
| `Notes` | string | Required; uppercased and serialized in 80-character chunks |
| `ManualCode` | string | Required; mapped to assessment `FLAG3` |
| `EmailAddress` | nullable string | Optional; invalid or blank email omits owner XML |

Example with a generated client proxy named `DocuwareWebService` (run only against approved test data):

```csharp
var client = new DocuwareWebService();
CamaResTransactionResponse response = client.UpdateRealPropertyValuation(
    "TEST-PARCEL", "RES", 100000, 200000, 300000,
    "Valuation update", "A", "owner@example.com");
Console.WriteLine($"{response.StatusCode}: {response.Message}");
```

| Response property | Type | Meaning |
|---|---|---|
| `StatusCode` | int | `1` for successful processing/submission; `0` for failure |
| `Message` | string | `Success` or the mapped exception message |

Success means submission completed in the configured mode; it does **not** necessarily mean a committed update (`Save` and `Validate` differ from `Commit`).
ASMX wraps the result in the SOAP body:

```xml
<UpdateRealPropertyValuationResponse xmlns="https://orleansassessors.com">
  <UpdateRealPropertyValuationResult>
    <StatusCode>1</StatusCode>
    <Message>Success</Message>
  </UpdateRealPropertyValuationResult>
</UpdateRealPropertyValuationResponse>
```

<a id="technology-stack"></a>
## **💎 Technology Stack**

| Category | Component |
|---|---|
| Language | C# |
| Hosting | IIS / ASP.NET ASMX |
| Framework | .NET Framework 4.8 for application and tests |
| Outbound integration | WCF `TransactionClient`, generated `Reference.cs` |
| Database | Oracle via `Oracle.ManagedDataAccess` |
| Security | Custom outbound WCF credentials/token serializer; deployment-managed inbound access |
| Logging | Serilog |
| Documentation | Markdown and Mermaid |
| Testing | NUnit 4, NUnit3TestAdapter, Moq, Microsoft.NET.Test.Sdk |

Dependency versions are maintained in `OPAOWebService/packages.config` and `OPAOWebService.Test/OPAOWebService.Test.csproj`, not duplicated here.

<a id="prerequisites"></a>
## **🛠 Prerequisites**

<a id="windows-features"></a>
### Windows Features (IIS & WCF)

Use Windows with IIS/ASP.NET 4.x support to host the ASMX service. WCF client support is required for outbound iasWorld calls; `.svc` activation is not the inbound hosting mechanism in this repository.

<a id="oracle-data-provider"></a>
### Oracle Data Provider (ODP.NET)

Restore the managed Oracle provider through NuGet. Live operation requires network access and approved credentials for the configured Oracle environment; offline tests do not.

<a id="visual-studio"></a>
### Visual Studio 2026 Setup

Use Visual Studio with **ASP.NET and web development**, MSBuild/web application build targets, NuGet and the **.NET Framework 4.8 Developer Pack**.
Install the **.NET 10 SDK** for the SDK-style test project. Its target runtime remains `net48`.
Visual Studio 2022 with the required tooling also supports the application.

<a id="database-connectivity"></a>
### Database Connectivity

`DatabaseConnection` reads the `OracleIAS` connection-string template and the `DB_HOSTNAME`, `DB_PORT`, `DB_SID`, `DB_USERNAME` and `DB_PASSWORD` application settings.
Confirm development connectivity before attempting live valuation updates.

<a id="getting-started"></a>
## **🚀 Getting Started**

<a id="service-reference"></a>
### 1. Service Reference (Connected Services)

The tracked `Connected Services/IasworldTransactionService/Reference.cs` defines the outbound contract.
If it must be regenerated, use the approved iasWorld development WSDL and retain the `IasworldTransactionService` namespace.
Do not commit private endpoint metadata or credentials.

<a id="file-setup"></a>
### 2. File Setup

Copy (do not rename or remove) the templates:

```powershell
Copy-Item OPAOWebService\App_Config\appSettings.config.template OPAOWebService\App_Config\appSettings.config
Copy-Item OPAOWebService\App_Config\wcfEndpoints.config.template OPAOWebService\App_Config\wcfEndpoints.config
```

Populate only the local copies for your approved development environment.

<a id="configuration"></a>
### 3. Configuration Details

| Location | Setting | Purpose |
|---|---|---|
| `App_Config/appSettings.config` | `DB_HOSTNAME`, `DB_PORT`, `DB_SID`, `DB_USERNAME`, `DB_PASSWORD` | Oracle connection values |
| `App_Config/appSettings.config` | `USERNAME`, `PASSWORD` | Outbound iasWorld credentials |
| `App_Config/appSettings.config` | `SUBMIT_MODE` | `Save` (fallback), `Commit`, `Validate`, `ForceCommit` |
| `App_Config/wcfEndpoints.config` | endpoint `address` | Approved outbound iasWorld SOAP URL |
| `web.config` | `OracleIAS`, WCF binding and external config references | Application hosting/client configuration |

The request factory and transaction XML currently use jurisdiction **9** in code. There is no configurable `JUR` setting consumed by these classes.

<a id="security-and-production"></a>
### 4. Security & Production

Keep populated external configuration out of source control. Restrict IIS access, use HTTPS where supported and secure deployment configuration.
See [SECURITY.md](SECURITY.md) for reporting and configuration guidance.
The test suite does not establish production readiness, inbound authentication or live external-service correctness.

<a id="testing-the-service"></a>
## **🧪 Testing the Service**

The suite has three scopes: isolated unit tests, offline multi-component integration tests and hermetic SOAP E2E tests backed by a local dummy server.
The [test guide](OPAOWebService.Test/README.md) documents prerequisites, limitations and the detailed folder layout.

From a Visual Studio Developer PowerShell at the repository root:

```powershell
nuget restore OPAOWebService.sln
msbuild OPAOWebService.sln /p:Configuration=Release /p:Platform="Any CPU" /restore
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "FullyQualifiedName~.Unit."
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "TestCategory=Integration"
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj -c Release --no-build --filter "TestCategory=E2E"
```

E2E tests automatically start a temporary ASP.NET ASMX application and a loopback WCF dummy iasWorld server.
They exercise the real inherited WebMethod, `TaxService`, validators, transaction manager, proxy and generated WCF client over HTTP/SOAP, with only the Oracle repository and outbound client configuration replaced.
They verify WSDL, successful SOAP 1.1/1.2 updates, XML output and failure handling without live credentials or tax records.
The existing CI command now includes E2E automatically; there is no endpoint environment variable or `[Explicit]` selection required.
This validates the hermetic application pipeline, not live Oracle, production WS-Security or IIS deployment settings. See the test guide for Windows loopback hosting permissions.

<a id="testing-explorer"></a>
### Running Tests via Test Explorer

Build the solution, open **Test > Test Explorer** and group by namespace/category. Run unit, integration and E2E fixtures normally; the E2E fixture manages its own local servers.

<a id="debugging-test"></a>
### Debugging a Specific Test

Right-click the test and choose **Debug**. Set breakpoints in the implementation under test. Do not inspect or log live credentials.

<a id="testing-example"></a>
### Example Test Structure

```csharp
using NUnit.Framework;
using OPAOWebService.Business.Validators;

[TestFixture, Category("Unit")]
public class AppraisalRuleTests
{
    [Test]
    public void MismatchedTotal_IsRejected()
    {
        var validator = new AppraisedValidator(10, 20, 40);
        Assert.That(validator.IsValid(), Is.False);
        Assert.That(validator.ErrorMessage, Does.Contain("Computation Mismatch"));
    }
}
```

See [CONTRIBUTING.md](CONTRIBUTING.md) for test boundaries and keeping Markdown/Mermaid documentation synchronized.
