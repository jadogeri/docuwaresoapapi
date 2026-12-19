# IIS & Visual Studio Setup Tutorial — OPAOWebService v2.0.0

**Author:** Joseph Adogeri  
**Version:** 2.0.0  
**Date:** December 18, 2026  

This guide walks step-by-step through configuring, running, publishing, and hardening **OPAOWebService v2.0.0** (.NET 10 ASP.NET Core + CoreWCF SOAP + REST API + SignalR + React 19 Vite SPA) in **Visual Studio** (local development) and **Internet Information Services (IIS)** (Windows Server production).

> **Authentication Note:** Windows Authentication (Negotiate / Kerberos / NTLM) is intentionally **excluded** in v2.0.0. All REST, SignalR, and CoreWCF SOAP endpoints use **JWT Bearer + HttpOnly Cookie** authentication backed by Argon2id and SQLite RBAC. Keep Anonymous Authentication **enabled** and Windows Authentication **disabled** in IIS.

---

## Part 1: Visual Studio Local Development Setup

### 1.1 Prerequisites
Install the following on your Windows development workstation:
- **Visual Studio 2022 (17.14+) or Visual Studio 2026** with the **ASP.NET and web development** workload.
- **.NET 10 SDK** (`10.0.100` or newer) — verify with `dotnet --version`.
- **Node.js 22+ or 24+** (includes `npm`) — verify with `node --version`.
- **Git for Windows**.

### 1.2 Open the Solution
1. Clone the repository and open `OPAOWebService/OPAOWebService.slnx` in Visual Studio.
2. In **Solution Explorer**, confirm the three projects load cleanly:
   - `OPAOWebService.Server` (.NET 10 Web + CoreWCF + REST + SignalR)
   - `opaowebservice.client` (React 19 + TypeScript + Vite + Tailwind CSS v4)
   - `OPAOWebService.Test` (NUnit + `WebApplicationFactory<Program>` integration tests)
3. Set `OPAOWebService.Server` as the **Startup Project** (right-click -> **Set as Startup Project**).

### 1.3 Configure .NET User Secrets (Development)
Never store real Oracle, iasWorld, or JWT secrets in `appsettings.json`. Use `.NET User Secrets` (stored in `%APPDATA%\Microsoft\UserSecrets\570f1f0b-8799-491f-82b7-1c0fa06d29aa\secrets.json`):

**Option A — Visual Studio UI:**
1. Right-click `OPAOWebService.Server` -> **Manage User Secrets**.
2. Paste and customize the JSON below:
```json
{
  "JwtSettings": {
    "SecretKey": "REPLACE-WITH-A-STRONG-RANDOM-SECRET-AT-LEAST-32-CHARS"
  },
  "SEED_ADMIN_EMAIL": "root@opao.local",
  "SEED_ADMIN_PASSWORD": "ChangeMeRoot!2026",
  "SECURITY_KEY": "ChangeMeSecurityKey-2026",
  "ORACLE_HOST": "your-oracle-host.opao.local",
  "ORACLE_PORT": "1521",
  "ORACLE_SID": "IASPROD",
  "ORACLE_USERNAME": "opao_service_user",
  "ORACLE_PASSWORD": "your-oracle-password",
  "IAS_ENDPOINT_ADDRESS": "https://iasworld.opao.local/Transaction.svc",
  "IAS_GIS_ENDPOINT_ADDRESS": "https://iasworld.opao.local/gis/Transaction.svc",
  "IAS_USERNAME": "ias_service_user",
  "IAS_PASSWORD": "your-ias-password",
  "IAS_JUR": "OPAO",
  "IAS_SUBMIT_MODE": "Save"
}
```

**Option B — Developer PowerShell / CLI:**
```powershell
cd OPAOWebService/OPAOWebService.Server
dotnet user-secrets set "JwtSettings:SecretKey" "REPLACE-WITH-A-STRONG-RANDOM-SECRET-AT-LEAST-32-CHARS"
dotnet user-secrets set "ORACLE_HOST" "your-oracle-host.opao.local"
dotnet user-secrets set "ORACLE_PASSWORD" "your-oracle-password"
dotnet user-secrets set "IAS_PASSWORD" "your-ias-password"
```

### 1.4 Trust the ASP.NET Core HTTPS Dev Certificate
Run once in Developer PowerShell so Vite (`https://localhost:59959`) and Kestrel (`https://localhost:7169`) share a trusted local TLS certificate:
```powershell
dotnet dev-certs https --trust
```

### 1.5 Run & Verify Locally in Visual Studio
Press **F5** (or click **https** in the toolbar). Visual Studio automatically starts `OPAOWebService.Server` and launches the Vite SPA Proxy (`npm run dev`):
- **React Portal (SPA):** `https://localhost:59959` (sign in with `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD`)
- **Scalar Interactive REST UI (Dev only):** `https://localhost:7169/scalar/v1`
- **OpenAPI v1 Spec (Dev only):** `https://localhost:7169/openapi/v1.json`
- **CoreWCF WSDL Metadata:** `https://localhost:7169/OPAOService.svc?singleWsdl`
- **Health Checks:** `https://localhost:7169/healthz`

### 1.6 Run Integration & Unit Tests
Open **Test Explorer** (**Test -> Test Explorer**) and click **Run All**, or run:
```powershell
dotnet test OPAOWebService/OPAOWebService.Test/OPAOWebService.Test.csproj
```

---

## Part 2: Windows Server & IIS Production Deployment

### 2.1 Install Required Windows Features & Hosting Bundle
1. Open **Server Manager -> Add Roles and Features -> Web Server (IIS)** and ensure these features are installed:
   - **Web Server -> Application Development -> WebSocket Protocol** *(Required for SignalR `/hubs/notifications`)*
   - **Web Server -> Security -> Request Filtering** *(Required for `web.config` 100 MB payload limits)*
   - **Web Server -> Security -> Anonymous Authentication** *(Enabled)*
   - **Management Tools -> IIS Management Console**
2. Download and install the **.NET 10 Hosting Bundle** (includes the .NET 10 Runtime and **AspNetCoreModuleV2**).
3. Restart IIS from an elevated PowerShell prompt:
   ```powershell
   net stop was /y
   net start w3svc
   ```

### 2.2 Publish the Application from Visual Studio or CLI
Publish `OPAOWebService.Server` (which automatically builds and bundles the React SPA into `wwwroot/`):
```powershell
dotnet publish OPAOWebService/OPAOWebService.Server/OPAOWebService.Server.csproj -c Release -o C:\inetpub\wwwroot\OPAOWebService
```
Verify that `C:\inetpub\wwwroot\OPAOWebService` contains:
- `OPAOWebService.Server.dll`
- `web.config` (already pre-configured with `hostingModel="inprocess"`, `requestTimeout="00:05:00"`, `maxAllowedContentLength="104857600"`, and `<webSocket enabled="true" />`)
- `wwwroot\index.html` and compiled React assets

### 2.3 Create the IIS Application Pool
1. Open **IIS Manager** (`inetmgr`).
2. Right-click **Application Pools -> Add Application Pool...**
   - **Name:** `OPAOWebServicePool`
   - **.NET CLR version:** **No Managed Code** *(critical for ASP.NET Core In-Process hosting)*
   - **Managed pipeline mode:** **Integrated**
3. Select `OPAOWebServicePool` -> **Advanced Settings**:
   - **Enable 32-Bit Applications:** `False` (64-bit)
   - **Start Mode:** `AlwaysRunning` (keeps the BackgroundService audit worker and HybridCache warm)
   - **Identity:** `ApplicationPoolIdentity` (or a dedicated domain service account)

### 2.4 Configure IIS App Pool Environment Variables (`__` Hierarchical Mapping)
OPAOWebService v2.0.0 reads hierarchical configuration from IIS Application Pool environment variables using double underscores (`__`), so production secrets never live in `appsettings.json` or `web.config`.

In **IIS Manager**, open **Configuration Editor** (at Server level) -> Section `system.applicationHost/applicationPools` -> locate `OPAOWebServicePool` -> **environmentVariables**, OR run PowerShell as Administrator:
```powershell
Import-Module WebAdministration
$pool = "IIS:\AppPools\OPAOWebServicePool"

$envVars = @{
  "ASPNETCORE_ENVIRONMENT"     = "Production"
  "JwtSettings__SecretKey"     = "REPLACE-WITH-64-CHAR-PRODUCTION-SECRET"
  "JwtSettings__Issuer"        = "OPAOWebService"
  "JwtSettings__Audience"      = "OPAOApplication"
  "SEED_ADMIN_EMAIL"           = "root@orleansassessors.com"
  "SEED_ADMIN_PASSWORD"        = "REPLACE-WITH-STRONG-ROOT-PASSWORD"
  "SECURITY_KEY"               = "REPLACE-WITH-STRONG-SECURITY-KEY"
  "ORACLE_HOST"                = "oracle-prod.opao.local"
  "ORACLE_PORT"                = "1521"
  "ORACLE_SID"                 = "IASPROD"
  "ORACLE_USERNAME"            = "opao_svc"
  "ORACLE_PASSWORD"            = "REPLACE-WITH-ORACLE-PASSWORD"
  "Oracle__MinPoolSize"        = "5"
  "Oracle__MaxPoolSize"        = "100"
  "IAS_ENDPOINT_ADDRESS"       = "https://iasworld.opao.local/Transaction.svc"
  "IAS_GIS_ENDPOINT_ADDRESS"   = "https://iasworld.opao.local/gis/Transaction.svc"
  "IAS_USERNAME"               = "ias_svc"
  "IAS_PASSWORD"               = "REPLACE-WITH-IAS-PASSWORD"
  "IAS_JUR"                    = "OPAO"
  "IAS_SUBMIT_MODE"            = "Commit"
  "Cors__AllowedOrigins__0"    = "https://opao-api.orleansassessors.com"
  "DataProtection__KeyPath"    = "C:\Keys\OPAOWebService\"
}

foreach ($kv in $envVars.GetEnumerator()) {
  Add-WebConfigurationProperty -PSPath "MACHINE/WEBROOT/APPHOST" `
    -Filter "system.applicationHost/applicationPools/add[@name='OPAOWebServicePool']/environmentVariables" `
    -Name "." -Value @{ name = $kv.Key; value = $kv.Value }
}
```

### 2.5 Create Required Directories & NTFS Permissions
Grant the Application Pool identity (`IIS AppPool\OPAOWebServicePool`) **Modify** permissions on:
1. **ASP.NET Core Data Protection Key Ring:** `C:\Keys\OPAOWebService\`
2. **SQLite Identity & Audit Database Folder:** `C:\inetpub\wwwroot\OPAOWebService\instance\database\`
3. **Serilog JSON Logs Folder:** `C:\inetpub\wwwroot\OPAOWebService\logs\`

Run in an elevated PowerShell prompt:
```powershell
New-Item -ItemType Directory -Force -Path "C:\Keys\OPAOWebService"
New-Item -ItemType Directory -Force -Path "C:\inetpub\wwwroot\OPAOWebService\instance\database"
New-Item -ItemType Directory -Force -Path "C:\inetpub\wwwroot\OPAOWebService\logs"

$identity = "IIS AppPool\OPAOWebServicePool"
icacls "C:\Keys\OPAOWebService" /grant "${identity}:(OI)(CI)M" /T
icacls "C:\inetpub\wwwroot\OPAOWebService\instance" /grant "${identity}:(OI)(CI)M" /T
icacls "C:\inetpub\wwwroot\OPAOWebService\logs" /grant "${identity}:(OI)(CI)M" /T
```

### 2.6 Create the IIS Site & Bind HTTPS/TLS
1. Right-click **Sites -> Add Website...**
   - **Site name:** `OPAOWebService`
   - **Application pool:** `OPAOWebServicePool`
   - **Physical path:** `C:\inetpub\wwwroot\OPAOWebService`
   - **Type:** `https`, **Port:** `443`, **Host name:** `opao-api.orleansassessors.com`
   - **SSL certificate:** Select your internal/trusted TLS certificate.
2. Open **Authentication** for the `OPAOWebService` site:
   - **Anonymous Authentication:** **Enabled**
   - **Windows Authentication:** **Disabled**

### 2.7 Post-Deployment Verification Checklist
1. **Health Check:** Browse to `https://opao-api.orleansassessors.com/healthz` -> verify `sqlite`, `oracle`, `iasworld`, and `disk` report `Healthy`.
2. **CoreWCF WSDL:** Browse to `https://opao-api.orleansassessors.com/OPAOService.svc?singleWsdl` -> verify XML WSDL renders.
3. **Token Guard Verification:** Send an unauthenticated POST to `/OPAOService.svc` for `UpdateRealPropertyValuation` -> confirm `HTTP 401` with `s:Client.Unauthorized` SOAP Fault.
4. **Shared Authentication:** Call `POST /api/v1/auth/authenticate` (or SOAP `Authenticate`) with your Root credentials -> confirm a signed JWT Bearer token is returned.
5. **React Control Portal:** Open `https://opao-api.orleansassessors.com` -> sign in as Root, test the **SOAP WSDL Workbench**, inspect **Exception Logs** & **Audit Trail**, and provision operational users and roles under **Users & Roles**.
