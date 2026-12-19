# OPAOWebService v2.0.0

## Enterprise CoreWCF SOAP, REST API & React Control Portal

**Author:** Joseph Adogeri  
**Version:** 2.0.0  
**Date:** December 18, 2026  

---

## Description

**OPAOWebService v2.0.0** is an enterprise **.NET 10** application for the Orleans Parish Assessor's Office (OPAO) that hosts **CoreWCF SOAP (`/OPAOService.svc`)**, **versioned REST APIs (`/api/v1/...`, `/api/v2/...`)**, **SignalR real-time notifications (`/hubs/notifications`)**, and a **React 19 + TypeScript + Tailwind CSS v4** management portal in a single unified ASP.NET Core process.

It accepts DocuWare property valuation updates, authenticates callers via a shared JWT Bearer + Argon2id identity engine, enforces a **pre-CoreWCF token guard**, coordinates **Dapper + Oracle** tax lookups, and executes outbound **iasWorld WCF** transactions with idempotency protection and immutable audit logging.

> **Setup Guide:** For step-by-step **Visual Studio** and **IIS Production** instructions (User Secrets, App Pool environment variables, `web.config` tuning, Data Protection key ACLs, and WebSockets), see [docs/IIS_AND_VISUAL_STUDIO_SETUP.md](docs/IIS_AND_VISUAL_STUDIO_SETUP.md).

---

## Key Capabilities in v2.0.0

- **Shared `/authenticate` + Pre-CoreWCF Token Guard:** Both REST (`POST /api/v1/auth/authenticate`) and CoreWCF (`Authenticate`) call the same `IAuthService` to issue signed JWT Bearer tokens. Unauthenticated SOAP requests to `/OPAOService.svc` are rejected with HTTP 401 and a structured SOAP Fault *before* reaching CoreWCF, `OPAOService`, Oracle, or iasWorld.
- **Root User & RBAC Administration:** Built-in roles (`Root`, `AssessorAdmin`, `Assessor`, `Viewer`) plus custom role creation. Root users can create, disable/enable, or delete users, reset user passwords, create custom roles, and assign/elevate user role privileges. Created users can self-reset their passwords via Security Key (`PUT /api/v1/auth/reset`) or change passwords while authenticated (`PUT /api/v1/auth/change-password`).
- **Enterprise React 19 Control Portal:** Unified SPA combining the enhanced `rest_old` telemetry/auth portal with a redesigned Postman-style **CoreWCF SOAP WSDL Workbench**, **System Health Dashboard**, **Exception & Telemetry Logs**, **Audit Trail**, **Root User & Role Console**, and **SignalR live notifications**.
- **Production Hardening & Observability:** Strongly typed `IOptions` with `ValidateDataAnnotations` + `ValidateOnStart`, `.NET User Secrets`, IIS `__` hierarchical env vars, ASP.NET Core Data Protection API, CORS, Anti-Forgery, HSTS, Rate Limiting, Serilog secrets masking, RFC 9457 Problem Details, OpenTelemetry, `/healthz` checks (SQLite, Oracle, iasWorld, Disk), Output Caching + HybridCache, Response Compression, `System.Threading.Channels` background audit worker, Idempotency Guard, Cached WCF `ChannelFactory<ITransaction>`, and Dapper Oracle data access.
- **Excluded by Design:** Windows Authentication (Negotiate / Kerberos / NTLM) is intentionally excluded in favor of stateless JWT Bearer + HttpOnly Cookie authentication.

---

## Architecture Overview

See [ARCHITECTURE.md](ARCHITECTURE.md) for the complete v2.0.0 architectural blueprint.

| Layer | Responsibility | Key Components |
|---|---|---|
| **Hosting & Hardening** | ASP.NET Core 10 + IIS In-Process + Kestrel | `Program.cs`, `web.config`, `SecurityHeadersMiddleware`, `AuditContextMiddleware`, `GlobalExceptionHandler` |
| **Authentication & RBAC** | Shared JWT Bearer + Cookie auth, Argon2id, Policy-Based Auth | `AuthService`, `TokenService`, `Argon2Service`, `CoreWcfTokenGuardMiddleware`, `AuthenticationExtensions` |
| **SOAP Service (CoreWCF)** | DocuWare SOAP endpoint, WSDL, Message Inspector, Error Handler | `OPAOService`, `ICamaResSoapService`, `SoapMessageInspector`, `SoapErrorHandler` |
| **Versioned REST & Minimal APIs** | Auth, Users, Roles, Logs, Audit, Tax, System Status | `AuthController`, `UsersController`, `RolesController`, `LogController`, `AuditController`, `TaxController`, `/api/v1/system/*` |
| **Business & Safety** | Valuation orchestration, Validators, Idempotency, Audit Queue | `TaxService`, `UserService`, `RoleService`, `IdempotencyService`, `AuditService`, `TransactionAuditWorker` |
| **Data Access** | Dapper + Oracle tax lookups; SQLite Users/Roles/AuditLogs | `TaxRepository`, `UserRepository`, `RoleRepository`, `AuditRepository`, `SqliteDBFactory`, `DatabaseConnection` |
| **Outbound iasWorld WCF** | Pooled ChannelFactory, Keyed DI (`standard`/`gis`), WS-Security | `CachedTransactionChannelFactory`, `TransactionClientFactory`, `IasWorldTransactionManager`, `WsSecurityBehavior` |
| **React 19 SPA** | Unified portal: SOAP Workbench, Logs, Audit, Root Admin, SignalR | `opaowebservice.client` (React 19, TypeScript, Redux Toolkit / RTK Query, Tailwind CSS v4, `@microsoft/signalr`) |

---

## Project Folder Structure

```text
docuwaresoapapi/
├── ARCHITECTURE.md
├── CHANGELOG
├── README.md
├── SECURITY.md
├── docs/
│   └── IIS_AND_VISUAL_STUDIO_SETUP.md
└── OPAOWebService/
    ├── OPAOWebService.slnx
    ├── OPAOWebService.Server/
    │   ├── Business/                  # TaxService, AuthService, UserService, RoleService, LogService, IdempotencyService
    │   ├── Controllers/               # AuthController, UsersController, RolesController, OperationalControllers (Log/Audit/Tax)
    │   ├── Data/                      # Constants (RolesAndPolicies, etc.), Providers, Repositories (Dapper Oracle + SQLite)
    │   ├── DTO/                       # Strict JSON Request DTOs, Responses, SOAP DataContracts
    │   ├── Factories/                 # SqliteDBFactory, CachedTransactionChannelFactory, TransactionClientFactory
    │   ├── Infrastructure/            # Configuration, Extensions, Filters, Health, Logging, Middleware, Realtime, Security, Serialization, Soap
    │   ├── Models/                    # Entities (User, RoleEntity, AuditLogEntry, Appraisal, etc.), DataContracts, Exceptions
    │   ├── Services/                  # CoreWCF OPAOService & ICamaResSoapService
    │   ├── Templates/                 # Embedded XML templates (CamaResTemplate.xml)
    │   ├── Program.cs
    │   ├── web.config                 # IIS In-Process, 100MB requestLimits, 5m timeout, WebSockets
    │   └── appsettings.json
    ├── opaowebservice.client/         # React 19 + TypeScript + Vite + Tailwind CSS v4 + RTK Query + SignalR SPA
    │   └── src/
    │       ├── components/            # AppShell, SoapTester (Enterprise WSDL Workbench)
    │       ├── hooks/                 # useSignalRNotifications
    │       ├── pages/                 # Login, ResetPassword, Dashboard, SoapTesterPage, Log, AuditTrail, AdminUsersRoles, AccountSecurity
    │       ├── redux/                 # store, apiSlice, authApiSlice, adminApiSlice
    │       └── routes/                # ProjectRoutes, PrivateRoutes
    └── OPAOWebService.Test/           # NUnit + WebApplicationFactory<Program> integration & unit tests
```

---

## Service Endpoints & API Reference

### CoreWCF SOAP Endpoint (`/OPAOService.svc`)
- **WSDL:** `GET /OPAOService.svc?singleWsdl` *(public)*
- **`Authenticate(SoapAuthenticateRequest)`** *(public)* — validates credentials via shared `IAuthService` and returns a JWT Bearer token.
- **`UpdateRealPropertyValuation(CamaResTransactionRequest)`** *(requires `Authorization: Bearer <token>`)* — executes idempotency-guarded `CAMA_RES` valuation update and writes an audit record.
- **`ShowEnvironmentDataFields()`** *(requires `Authorization: Bearer <token>`)* — returns masked integration settings.

### REST API Endpoints (`/api/v1/...` and `/api/v2/...`)

| Method | Route | Access | Description |
|---|---|---|---|
| `POST` | `/api/v1/auth/authenticate` | Public | Returns raw JWT Bearer token (`token`, `token_type`, `expires_in`, `role`) |
| `POST` | `/api/v1/auth/login` | Public | Sets HttpOnly `AuthToken` cookie and returns `{ user, token }` |
| `PUT` | `/api/v1/auth/reset` | Public | Self-service password reset using email + current security key |
| `PUT` | `/api/v1/auth/change-password` | Authenticated | Logged-in user password & security key change |
| `GET` | `/api/v1/auth/current` | Authenticated | Returns active user profile & role |
| `POST` | `/api/v1/auth/logout` | Public | Clears `AuthToken` cookie |
| `GET` | `/api/v1/users` | `Root` only | List all user accounts |
| `POST` | `/api/v1/users` | `Root` only | Create a user with initial password, security key, and role |
| `DELETE` | `/api/v1/users/{id}` | `Root` only | Delete a user account |
| `PATCH` | `/api/v1/users/{id}/status` | `Root` only | Disable or enable a user account |
| `POST` | `/api/v1/users/{id}/reset-password` | `Root` only | Root admin password reset for a user |
| `PUT` | `/api/v1/users/{id}/role` | `Root` only | Assign or elevate a user's role privilege |
| `GET` / `POST` / `DELETE` | `/api/v1/roles` | `Root` only | List built-in/custom roles, create custom roles, delete custom roles |
| `POST` | `/api/v1/tax/UpdateRealPropertyValuation` | `Assessor`+ | REST property valuation update |
| `GET` | `/api/v1/log/LogEntries` | Authenticated | Structured Serilog JSON telemetry logs |
| `GET` | `/api/v1/audit` | Authenticated | Valuation & RBAC audit trail records |
| `GET` | `/api/v1/system/status` | Public | Service version, environment, and W3C `traceId` |
| `GET` | `/api/v1/system/antiforgery-token` | Public | Issues CSRF token for cookie-authenticated requests |
| `GET` | `/healthz` | Public | Live health checks (`sqlite`, `oracle`, `iasworld`, `disk`) |
| `WS` | `/hubs/notifications` | Authenticated | SignalR real-time audit & valuation notifications |

---

## Quick Start (CLI)

```bash
# 1. Run backend + integration tests (.NET 10)
dotnet test OPAOWebService/OPAOWebService.Test/OPAOWebService.Test.csproj

# 2. Build React 19 SPA
cd OPAOWebService/opaowebservice.client
npm install
npm run build
```

For full Visual Studio and IIS setup, see [docs/IIS_AND_VISUAL_STUDIO_SETUP.md](docs/IIS_AND_VISUAL_STUDIO_SETUP.md).
