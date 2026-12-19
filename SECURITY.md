# Security Policy — OPAOWebService v2.0.0

**Version:** 2.0.0  
**Date:** December 18, 2026  

## Reporting Vulnerabilities

Do not post exploit details, stack traces, internal hostnames, or credentials in GitHub issues or pull requests. Report suspected vulnerabilities privately to the repository maintainer (`@jadogeri`) or the Orleans Parish Assessor's Office (OPAO) IT Manager via official internal communication channels.

## Security Boundaries (v2.0.0)

- **Shared Authentication & Pre-CoreWCF Token Guard:** Both REST (`POST /api/v1/auth/authenticate`) and CoreWCF (`Authenticate`) issue HMAC-SHA256 JWT Bearer tokens backed by Argon2id credential verification. `CoreWcfTokenGuardMiddleware` intercepts all protected `/OPAOService.svc` calls before CoreWCF runs and returns HTTP `401` (`s:Client.Unauthorized`) on missing or invalid tokens.
- **No Windows Authentication:** Negotiate / Kerberos / NTLM Windows Authentication is intentionally excluded. IIS sites must keep Anonymous Authentication enabled and Windows Authentication disabled.
- **Role-Based Access Control (RBAC):** Policy-based authorization (`RootOnly`, `AssessorAdmin`, `AssessorOrAbove`, `AuthenticatedUser`) restricts user/role administration exclusively to active `Root` users. Disabled users (`IsActive = false`) are blocked from both REST and SOAP authentication.
- **Input Validation & Strict Serialization:** REST auth and admin DTOs enforce `[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]`. Valuation inputs are sanitized via `ValidationHelper` and validated through domain validators (`TaxYearValidator`, `MetaValidator`, `AppraisedValidator`, `EmailValidator`).
- **Database Access:** Parameterized **Dapper** queries are enforced across both Oracle (`Oracle.ManagedDataAccess.Core`) and SQLite (`Microsoft.Data.Sqlite`) repositories to prevent SQL injection.
- **Idempotency & Audit Trail:** `IdempotencyService` blocks duplicate `CAMA_RES` valuation submissions within a short window, and `AuditLogs` records actor, timestamp, valuation totals, status, and W3C `traceId`.
- **Secrets Management:** Production secrets (`JwtSettings__SecretKey`, `ORACLE_PASSWORD`, `IAS_PASSWORD`, `SEED_ADMIN_PASSWORD`, `SECURITY_KEY`) must be configured via **IIS Application Pool Environment Variables** in Production or **`.NET User Secrets`** in Development—never committed to Git.
- **Secrets Redaction & Security Headers:** `SecretsMaskingEnricher` redacts passwords, tokens, and connection-string secrets from Serilog JSON logs. `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, and `Content-Security-Policy`, alongside HSTS, CORS origin restrictions, Anti-Forgery tokens, and Rate Limiting.
- **Data Protection API:** ASP.NET Core Data Protection keys persist to `C:\Keys\OPAOWebService\` on IIS with restricted NTFS ACLs (`IIS AppPool\OPAOWebServicePool` Modify only).

## Verification Checks

- Run `dotnet test OPAOWebService/OPAOWebService.Test/OPAOWebService.Test.csproj` to verify all `WebApplicationFactory<Program>` integration and security tests pass.
- Run `npm run build` in `OPAOWebService/opaowebservice.client` and review `npm audit` and NuGet advisories before production releases.
