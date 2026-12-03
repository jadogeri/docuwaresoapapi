# 🌐OPAOWebService

## **SOAP WCF Web Service**

**Author:** Joseph Adogeri

**Version:** 1.0.0

**Date:** March 31, 2026

---

## Description

A robust, production-ready C# WCF (Windows Communication Foundation) web service providing a comprehensive OPAO API. This system demonstrates how to handle financial data using both SOAP protocols within a single service.
## Authors

- [joseph adogeri](https://www.github.com/jadogeri) 
- [josephadogeriopao](https://github.com/josephadogeriopao)

## 📋 Table of Contents

<ul>
    <li><a href="#project-overview">🏗 Project Overview</a> </li>
    <li><a href="#architecture">🏛 Architecture</a>
		<ul>
        	<li><a href="#six-layered-service">6-Tier Layered Service Architecture Diagram </a></li>
        	<li><a href="#class-diagram">🧩 Class Diagram </a></li>
	        <li><a href="#folder-structure">📁 Project Folder Structure </a></li>
		</ul>
    </li>
    <li><a href="#workflow-diagrams">⚙️ Workflow & Interaction Diagrams</a></li>
    <li><a href="#api-reference">🚀 Service Endpoints & API Reference</a>
		<ul>
			<li><a href="#GetAssessmentUpdateStatus">1. GetAssessmentUpdateStatus</a></li>
		</ul> 
	</li>
    <li><a href="#technology-stack">💎 Technology Stack</a> </li>
    <li><a href="#prerequisites">🛠 Prerequisites</a> 
		<ul>
        	<li><a href="#windows-features">Windows Features (IIS & WCF)</a></li>
        	<li><a href="#oracle-data-provider">Oracle Data Provider (ODP.NET)</a></li>
	        <li><a href="#visual-studio">Visual Studio 2026 Setup</a></li>
		    <li><a href="#database-connectivity">Database Connectivity</a></li>
		</ul>
	</li>
    <li><a href="#getting-started">🚀 Getting Started</a> 
		<ol type="1">
        	<li><a href="#service-reference">Service Reference (Connected Services)</a></li>
        	<li><a href="#file-setup">File Setup</a></li>
	        <li><a href="#configuration">Configuration</a></li>
			<li><a href="#security-and-production">Security & Production</a></li>
		</ol>
	</li>
    <li><a href="#testing-the-service">🧪 Testing the Service</a>
		<ul>
			<li><a href="#testing-explorer">Running Tests via Test Explorer
</a></li>
        	<li><a href="#debugging-test">Debugging a Specific Test</a></li>
        	<li><a href="#testing-example">Example Test Structure</a></li>
		</ul>
	</li>
</ul>

---
<a id="project-overview"></a>
## **🏗 Project Overview**

This project provides a standard WCF implementation for a modern Docuware API serving as proxy and handles complex transactions. It is designed to be consumed by legacy ERP systems (via SOAP).

<a id="architecture"></a>
## **🏛 Architecture**
The system follows a Layered Service Architecture to ensure a strict separation of concerns between communication protocols, business logic, and data persistence.

| Layer | Responsibility | Example Files / Components |
|---|---|---|
| 🏠 Hosting | Runtime environment & Config | `Web.config` |
| 🛡️ Security |	Handles Authentication and Authorization . Manages message encryption. | `CustomCredentials.cs`, `CustomSecurityTokenManager.cs`, `CustomTokenSerializer.cs` |
| 📡 Service Interface | Acts as the Controller Layer. Defines the entry points, API contracts, and handles request/response mapping. | `DocuwareWebService.asmx.cs` |
| 🧠 Business Logic | Acts as the Service Layer. Contains the *brains* of the app, validation rules, and core calculations. | `TaxService.cs` |
| 💾 Data Access | Acts as the Repository Layer. Handles all database interactions and queries. | `TaxRepository.cs` |
| ⚙️ Infrastructure | Handles cross-cutting concerns like logging, security, and WCF configuration. | `Web.config`, `LoggingConfig.cs`, `TransactionServiceProxy.cs` |

<a id="six-layered-service"></a>
### 6-Tier Layered Service Architecture Diagram 
<details>
<summary><b>🔍 Click to view 6-Tier Layered Service Architecture Diagram </b></summary>
<img src="./assets/images/architecture.png" alt="View Sketch 🎨" width="20%" height="400"/>
</details>

<a id="class-diagram"></a>
### 🧩 Class Structure
This diagram shows the relationships between the Service interfaces, Implement

<details>
<summary><b>🔍 Click to view Class Diagram</b></summary>

<div style="overflow-x: auto; white-space: nowrap; border: 1px solid #ddd; padding: 10px;">

```mermaid

classDiagram
    direction TB

    %% --- LAYER 1: WEB (DARK ORANGE) ---
    class WebService { <<System.Web.Services>> }
    class DocuwareWebService {
        << (🌐) ASMX Service >>
        -ITaxService taxService
        +DocuwareWebService(ITaxService taxService)
        +GetAssessmentUpdateStatus(...) AssessmentStatusResponse
    }
    class IDocuwareWebService {
        <<interface>>
        +GetAssessmentUpdateStatus(...) AssessmentStatusResponse
    }

    %% --- LAYER 2: BUSINESS (DARK BLUE) ---
    class ITaxService { << (⚙️) interface >> }
    class TaxService {
        << (⚙️) Service >>
        -ITaxRepository taxRepository
        -ITransactionClientFactory transactionClientFactory
        -ITransactionGetRequestFactory transactionGetRequestFactory
        +UpdatePropertyValuation(AssessmentStatusRequest request) int
    }
    class BaseValidator { <<interface>> +Validate() bool }
    class IValidator { <<interface>> +Validate() bool }
    class MetaValidator { +Validate() bool }
    class TaxYearValidator {+Validate() bool } 
    class XmlValidator { +Validate() bool }
    class AppraisedValidator { +Validate() bool }

    %% --- LAYER 3: DATA & PROXY (DARK GREEN) ---
    class ITaxRepository { <<interface>> }
    class TaxRepository { << (📦) Repo >> }
    class ITransactionServiceProxy { <<interface>> }
    class TransactionServiceProxy {
        << (🛰️, #01579b) Proxy >>
        -ITransactionClientFactory _clientFactory
        +GetTransactionXml(TransactionGetRequest req) string
    }
    class IDatabaseConnection { <<interface>> }
    class DatabaseConnection { << (🗄️) Util >> }

    %% --- LAYER 4: FACTORIES (DARK TEAL) ---
    class ITransactionClientFactory { <<interface>> }
    class TransactionClientFactory { }
    class ITransactionGetRequestFactory { <<interface>> }
    class TransactionGetRequestFactory { }

    %% --- LAYER 5: MODELS & ENTITIES (WHITE - NO TABLE LINKS) ---
    class IXElement { <<interface>> }
    class Appraisal { <<Local Entity>> }
    class Assessment { <<Local Entity>> }
    class Note { <<Local Entity>> }
    class Information { <<Local XML Node>> }
    class Property { <<Local XML Node>> }
    class AssessmentStatusRequest { <<DataContract>> }
    class AssessmentStatusResponse { <<DataContract>> }

    %% --- RELATIONSHIPS ---
    IDocuwareWebService <|.. DocuwareWebService
    ITaxService <|.. TaxService
    ITaxRepository <|.. TaxRepository
    IDatabaseConnection <|.. DatabaseConnection
    ITransactionServiceProxy <|.. TransactionServiceProxy
    ITransactionClientFactory <|.. TransactionClientFactory
    ITransactionGetRequestFactory <|.. TransactionGetRequestFactory
    BaseValidator <|.. IValidator
    IValidator <|.. MetaValidator
    IValidator <|.. TaxYearValidator
    IValidator <|.. AppraisedValidator
    IValidator <|.. XmlValidator
    IXElement <|.. Assessment
    IXElement <|.. Appraisal
    IXElement <|.. Note
    WebService <|-- DocuwareWebService

    DocuwareWebService o-- ITaxService : «injects»
    TaxService o-- ITaxRepository : «injects»
    TaxService o-- ITransactionClientFactory : «injects»
    TaxService o-- ITransactionGetRequestFactory : «injects»
    DocuwareWebService ..> AssessmentStatusRequest : «instantiates»
    DocuwareWebService ..> AssessmentStatusResponse : returns
    TaxService ..> TransactionServiceProxy : «instantiates»
    TaxService ..> Information : «local»
    TaxService ..> Property : «local»
    TaxService ..> TaxYearValidator : «uses»
    TaxService ..> MetaValidator : «uses»
    TaxService ..> XmlValidator : «uses»
    TaxService ..> AppraisedValidator : «uses»
    TaxService ..> Appraisal : «instantiates»
    TaxService ..> Assessment : «instantiates»
    TaxService ..> Note : «instantiates»
    TaxService ..> AssessmentStatusRequest : «processes»
    TaxRepository ..> DatabaseConnection : «uses»

    %% --- UPDATED DARKER STYLES ---
    %% Web (Deep Orange)
    style WebService fill:#ffb74d,stroke:#e65100,color:#000
    style DocuwareWebService fill:#ffb74d,stroke:#e65100,color:#000
    style IDocuwareWebService fill:#ffb74d,stroke:#e65100,color:#000

    %% Business/Proxy (Deep Blue)
    style ITaxService fill:#81d4fa,stroke:#01579b,color:#000
    style TaxService fill:#81d4fa,stroke:#01579b,color:#000
    style BaseValidator fill:#81d4fa,stroke:#01579b,color:#000
    style IValidator fill:#81d4fa,stroke:#01579b,color:#000
    style MetaValidator fill:#81d4fa,stroke:#01579b,color:#000
    style TaxYearValidator fill:#81d4fa,stroke:#01579b,color:#000
    style XmlValidator fill:#81d4fa,stroke:#01579b,color:#000
    style AppraisedValidator fill:#81d4fa,stroke:#01579b,color:#000
    style ITransactionServiceProxy fill:#81d4fa,stroke:#01579b,color:#000
    style TransactionServiceProxy fill:#81d4fa,stroke:#01579b,color:#000

    %% Data/Repo (Deep Green)
    style ITaxRepository fill:#a5d6a7,stroke:#2e7d32,color:#000
    style TaxRepository fill:#a5d6a7,stroke:#2e7d32,color:#000
    style IDatabaseConnection fill:#a5d6a7,stroke:#2e7d32,color:#000
    style DatabaseConnection fill:#a5d6a7,stroke:#2e7d32,color:#000

    %% Factories (Deep Teal)
    style ITransactionClientFactory fill:#80cbc4,stroke:#004d40,color:#000
    style TransactionClientFactory fill:#80cbc4,stroke:#004d40,color:#000
    style ITransactionGetRequestFactory fill:#80cbc4,stroke:#004d40,color:#000
    style TransactionGetRequestFactory fill:#80cbc4,stroke:#004d40,color:#000

    %% Models/Entities (Pure White)
    style IXElement fill:#ffffff,stroke:#757575,color:#000
    style Appraisal fill:#ffffff,stroke:#757575,color:#000
    style Assessment fill:#ffffff,stroke:#757575,color:#000
    style Note fill:#ffffff,stroke:#757575,color:#000
    style Information fill:#ffffff,stroke:#757575,color:#000
    style Property fill:#ffffff,stroke:#757575,color:#000
    style AssessmentStatusRequest fill:#ffffff,stroke:#757575,color:#000
    style AssessmentStatusResponse fill:#ffffff,stroke:#757575,color:#000


```
</div>

</details>

<a id="folder-structure"></a>

### 📁 Project Folder Structure :

<details>
<summary><b>🔍 Click to view Project Folder Structure</b></summary>


```
---
title:  Project Folder Structure
---
OPAOWebService/
├── 📂 App_Config/              # ⚙️ Application Secrets & XML resources
├── 📂 App_Data/                # 💾 Local storage & XML resources
├── 📂 assets/
│   └── 📂 images/              # 🎨 project.png (Architecture Diagram)
├── 📂 Business/                # 🧠 Business Logic Layer (BLL)
│   └── 📂 Validators/          # ✅ Rule-based validation logic
├── 📂 Connected Services/      # 🔗 External SOAP/WSDL integrations
├── 📂 Data/                    # 💾 Data Access Layer (DAL)
│   ├── 📂 Constants/           # 🔑 Connection strings & static keys
│   ├── 📂 Providers/           # 🗄️ Oracle ODP.NET (v4.122.23.1)
│   └── 📂 Repositories/        # 🛠️ Repository Pattern implementation
├── 📂 Factories/               # 🏗️ Object instantiation & DI logic
├── 📂 Infrastructure/          # ⚙️ Cross-cutting concerns
│   ├── 📂 Helpers/             # 🛠️ Utility extensions
│   ├── 📂 Logger/              # 📝 System logging & diagnostics
│   ├── 📂 Proxy/               # 📡 WCF Client proxies
│   └── 📂 Security/            # 🛡️ WS-Security 1.0 (UsernameToken)
├── 📂 Models/                  # 📦 Data Structures
│   ├── 📂 DataContracts/       # 📡 DTOs for Service Interface
│   ├── 📂 Entities/            # 💾 Database domain models
│   └── 📂 Exceptions/          # ⚠️ Custom FaultContracts
├── 📂 Services/                # 🏠 Hosting Layer (WCF .svc files)
└── 📂 Utils/                   # 🔧 Common helper methods

 ```
</details>

<a id="workflow-diagrams"></a>
## ⚙️ Workflow & Interaction Diagrams

<details>
<summary><b>🔍 Click to view Process Flow & API Sequence Diagrams</b></summary>

### 🔄 Process Flow : ` GetAssessmentUpdateStatus`
The flowchart below outlines the internal logic and validation steps for property valuation updates.

```mermaid
---
title:  GetAssessmentUpdateStatus Logic
---
flowchart TD
    Start([Start]) --> GetYear[Get Current Tax Year]
    GetYear --> ValidateInput[Run Input Validators]
    ValidateInput --> CheckParcelId{Is ParcelId Valid?}
    
    CheckParcelId -- No --> ThrowNotFound[Throw EntityNotFoundException]
    CheckParcelId -- Yes --> GetProxy[Initialize TransactionProxy]
    
    GetProxy --> GetXml[Request XML from Iasworld]
    GetXml --> XmlCheck{Is XML Valid?}
    
    XmlCheck -- No --> ThrowXmlErr[Throw XmlException]
    XmlCheck -- Yes --> ParseNodes[Parse INFO & PROPERTY Nodes]
    
    ParseNodes --> LockCheck{Is Record Locked?}
    LockCheck -- Yes --> ThrowLock[Throw ParcelLockedException]
    LockCheck -- No --> BuildObjs[Build Appraisal, Assessment, Note DTOs]
    
    BuildObjs --> ConvertXml[Convert DTOs to Transaction XML]
    ConvertXml --> ValidateIas[Validate via Proxy]
    
    ValidateIas --> ErrorCheck{IAS Errors?}
    ErrorCheck -- Yes --> ThrowFail[Throw TransactionFailedException]
    ErrorCheck -- No --> Finalize[Check Submit Mode & Post]
    
    Finalize --> End([End])

```

### 📡 API Sequence
This diagram shows the message exchange between service layers during a successful transaction.


```mermaid
---
title:  GetAssessmentUpdateStatus Sequence
---
sequenceDiagram
    participant Client
    participant TS as TaxService
    participant TR as TaxRepository
    participant TSP as TransactionServiceProxy
    
    Client->>TS: UpdatePropertyValuation(params)
    TS->>TR: GetCurrentTaxYear()
    TR-->>TS: taxYear
    
    Note over TS: Instantiate Validators
    TS->>TR: IsValidParcelId(ParcelId, taxYear)
    TR-->>TS: isValid
    
    alt isNotValid
        TS-->>Client: throw EntityNotFoundException
    end
    
    TS->>TSP: GetTransactionXml(request)
    TSP-->>TS: returnXml
    
    alt returnXml is Empty/Invalid
        TS-->>Client: throw Exception
    end
    
    Note over TS: Parse XML & Business Rules
    
    TS->>TSP: ValidateTransactionXml(transactionString)
    TSP-->>TS: transactionSubmitResponse
    
    alt Has Errors
        TS-->>Client: throw TransactionFailedException
    end
    
    TS-->>Client: return result

```

</details>

<a id="api-reference"></a>

## **🚀 Service Endpoints & API Reference**
<details>
<summary><b>🔍 Click to view Service Endpoints & API Reference</b></summary>

<a id="GetAssessmentUpdateStatus"></a>

### 1  GetAssessmentUpdateStatus 
Updates the valuation details for a specific property parcel. This operation includes a multi-step validation against the Iasworld proxy as detailed in the Workflow & Interaction Diagrams.

*   **Method Type:** `SOAP` / `POST`
*   **Parameters:**
    *   `ParcelId` (string): The unique parcel identifier.
    *   `ReasonCode` (string): The reason for the update.
    *   `RevisedLand` (int): The revised land amount.
    *   `ReavisedBldg` (int): The revised building amount.
    *   `RevistedTot` (int): The revised total amount.
    *   `Note` (string): The description/notes about the transaction.
    *   `ManualCode` (string): The flag of the update.
*   **Returns:** `AssessmentStatusResponse` (Object)

Example Usage (C# Client):

```c#
var client = new DocuwareWebService();

string ParcelIdId = "ParcelId";
string ReasonCode = "ReasonCode";
int RevisedLand = 100000;
int RevisedBldg = 200000 ;
int RevisedTot =300000;
string Note= "this is a updated of the parcel";
string ManualCode = "EXCAMPLE";

AssessmentStatusResponse response = client.GetAssessmentUpdateStatus(ParcelId, ReasonCode, RevisedLand, RevisedBldg, RevisedTot, Note, ManualCode);
    
if (response.StatusCode == 1)
{
    Console.WriteLine($"Update successful.");
}
else{
    Console.WriteLine($"Update failed.");
}
```

Response Object Structure (AssessmentStatusResponse):

| Property | Type | Description |
|---|---|---|
| StatusCode | int | `1` if the transaction was accepted by the proxy, `0` Failed . |
| Message | string | The description of the transaction. |

Sample XML Response:

```xml
<AssessmentStatusResponse>
   <StatusCode>1</StatusCode>
   <Message>Success</Message>
</AssessmentStatusResponse>
```

</details>

<a id="technology-stack"></a>
## **💎 Technology Stack**
| Category | Component |
|---|---|
| 💻 Programming Languages | `C#`, `SQL` |
| 🛠️ IDE |	`Visual Studio 2026` |
| 🏠 Hosting |	`Internet Informationrmation Services (IIS)` |
| ⚙️ Framework | `WCF (Windows Communication Foundation) - .NET Framework 4.8` |
| 📡 Protocol |	`SOAP 1.2 (via wsHttpBinding)` |
| 🗄️ Database |	`Oracle Database (via ODP.NET Managed Driver) 122.23.1:` |
| 🛡️ Security |	`WS-Security 1.0 WCF Message Security` |
| 📝 Logging |	`SeriLog` |
| 📊 Documentation | `Mermaid`, `Class Designer` |
| 🧪 Testing | `NUnit Framework` |

<a id="prerequisites"></a>
## **🛠 Prerequisites**

Before running or deploying the service, ensure your local development environment meets the following requirements:
<a id="windows-features"></a>
### Windows Features (IIS & WCF)
You must enable the **WCF** Activation components in Windows to host the service locally.
- Enable **IIS**: Navigate to Turn Windows features on or off > Internet Informationrmation Services.
- **WCF** Services: Under .**NET** Framework 4.8 Advanced Services, ensure the following are checked:
o	✅ **HTTP** Activation (Required for .svc endpoints).
o	✅ **TCP** Activation (Required if using net.tcp bindings).
<a id="oracle-data-provider"></a>
### Oracle Data Provider (ODP.NET)
The project utilizes the Oracle Managed Driver (v4.**122**.23.1). This driver is fully managed and does not require a heavy Oracle Client installation.
- 📦 Installation: Install the Oracle.ManagedDataAccess package via the NuGet Package Manager.
<a id="visual-studio"></a>
### Visual Studio 2026 Setup
Ensure the following workloads and components are installed via the Visual Studio Installer:
- Workload: **ASP**.**NET** and web development.
- Component: Windows Communication Foundation (Found under the *Individual components* tab).
- Tooling: Oracle Developer Tools for Visual Studio (Optional, for **EDMX** or Database project support).
<a id="database-connectivity"></a>
### Database Connectivity
- Connection: Ensure your local tnsnames.ora or Easy Connect string is correctly configured within the web.config connection string.
- Version: The application requires access to an Oracle instance (v12c or higher).

<a id="getting-started"></a>
## **🚀 Getting Started**

Follow these steps to configure your local environment and connect to the database and services.
<a id="service-reference"></a>
### 1. Service Reference (Connected Services)
This project consumes Iasworld Service. If the reference is missing or needs updating:
1. In Visual Studio, right-click `Connected Services` > `Add Service Reference`.
2. Enter the Address: `YOUR CONNECTED SERVICE ADDRESS`  (e.g., `http://server/service.svc`)
3. Set the Namespace/Variable name to: `IasworldTransactionService`
<a id="file-setup"></a>
### 2. File Setup
The project uses template files for sensitive configurations. You must create local versions:
1. Rename `appSettings.config.template` to `appSettings.config`.
2. Rename `wcfEndpoints.config.template` to `wcfEndpoints.config`.
<a id="configuration"></a>
### 3. Configuration Details
Update the new files with your credentials. Refer to the table below for key descriptions:

| File | Key / Attribute | Description |
| :--- | :--- | :--- |
| `appSettings.config` | `DB_...` | Host, Port, SID, and Credentials for the Oracle/SQL Instance. |
| `appSettings.config` | `SUBMIT_MODE` | Options: `Save` (default), `Commit`, `Validate`, or `ForceCommit`. |
| `appSettings.config` | `JUR` | Your specific Jurisdiction code. |
| `wcfEndpoints.config`| `address` | The full SOAP URL (e.g., `http://server/service.svc`). |
<a id="security-and-production"></a>
### 4. Security & Production
If deploying to a live IIS server, encrypt these sections to protect plain-text passwords:
```bash
# Encrypt the appSettings section in your physical folder
aspnet_regiis -pef "appSettings" "C:\path\to\your\app"
```

[!IMPORTANT]
Check your .gitignore! Ensure the files below are ignored so you don't accidentally commit passwords to the repo.
- appSettings.config 
- wcfEndpoints.config

appSettings.config
wcfEndpoints.configl

<a id="testing-the-service"></a>
## **🧪 Testing the Service**

The project utilizes NUnit 3 as the primary testing framework. Tests are fully integrated into the Visual Studio **2026** ecosystem. ## Prerequisites for Testing Ensure the following packages are installed via NuGet in your Test Project:

- NUnit: The core testing framework.
- NUnit3TestAdapter: Allows Visual Studio Test Explorer to *see* and run the tests.
- Microsoft.**NET**.Test.Sdk: Required for the test engine to interface with the project.

<a id="testing-explorer"></a>
### Running Tests via Test Explorer

    1. Open Test Explorer: Go to the top menu: Test > Test Explorer (or press Ctrl + E, T).
    2. Build the Solution: Click Build > Build Solution. The Test Explorer automatically scans your code for methods marked with the [Test] attribute.
    3. Run All: Click the Run All button (Green Play icon) in the Test Explorer window.
    4. Analyze Results:
    * ✅ Green Check: The test passed successfully.
    * ❌ Red X: The test failed. Check the Test Detail Summary at the bottom for the error message and Stack Trace.

<a id="debugging-test"></a>
### Debugging a Specific Test
If a test is failing within the Business or Data layers:

    1. Right-click the specific test in Test Explorer.
    2. Select Debug.
    3. Visual Studio will hit your breakpoints, allowing you to inspect the finalConnString or logic flow in real-time.

<a id="testing-example"></a>
### Example Test Structure

```bash
using NUnit.Framework;
using OPAOWebService.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace OPAOWebService.Test.Unit.Utils
{
    [TestFixture]
    public class CommentUtilTests
    {
        #region Happy Paths 
        [Test]
        [Category("HappyPath")]
        public void GetNoteNumbers_SingleValidElement_ReturnsCorrectId()
        {
            var elements = new List<XElement> { new XElement("COMNT", new XElement("COMNTNO", "101")) };
            var result = CommentUtil.GetNoteNumbers(elements);
            Assert.That(result, Is.EqualTo(new List<int> { 101 }));
        }
```

