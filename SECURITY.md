# Security policy

## Reporting vulnerabilities

Do not post exploit details, stack traces, internal hostnames, or credentials in GitHub issues or pull requests. Report suspected vulnerabilities privately to the repository maintainer (`@josephadogeriopao`) or the Orleans Parish Assessor's Office (OPAO) IT Manager via official internal communication channels. No public response SLA is promised.

## Security boundaries

- **Web Service Entry Point (`DocuwareWebService.asmx`):** Exposed strictly to authorized DocuWare workflow consumers over HTTPS/TLS (`TransportWithMessageCredential` on downstream iasWorld WCF calls).
- **Input Validation:** All incoming parameters (`ParcelId`, `ReasonCode`, `ManualCode`, `Notes`, `EmailAddress`, and numeric valuation fields) are sanitized via `ValidationHelper` and validated through dedicated domain validators (`TaxYearValidator`, `MetaValidator`, `AppraisedValidator`, `EmailValidator`) before constructing database queries or iasWorld transactions.
- **Database Access (`TaxRepository`):** Parameterized Oracle SQL queries (`Oracle.ManagedDataAccess`) are enforced across all repository operations to prevent SQL injection.
- **Transaction Lock Verification:** Parcels are checked via `ITransactionManager.VerifyUnlocked` before building or submitting valuation updates so active iasWorld transactions are never overwritten.
- **Secrets & Endpoint Configuration:** Credentials (`USERNAME`, `PASSWORD`), Oracle connection strings, and WCF service URLs reside exclusively in gitignored local configuration files (`appSettings.config`, `wcfEndpoints.config`, `Web.config`) or IIS/server environment settings—never in source control, unit tests, or CI logs.
- **WSDL & Metadata Hygiene:** Generated WCF proxy contracts (`Reference.cs`) are tracked for CI builds, while internal `.wsdl`, `.disco`, and `.xsd` metadata files remain excluded via `.gitignore`.
- **Logging (`Serilog` / Application Insights):** Operational logs record Parcel IDs, tax years, and sanitized status messages. Do not log passwords, SOAP security headers, or raw taxpayer PII.

## Deployment & Distribution

- Proprietary software owned by the Orleans Parish Assessor's Office (OPAO); unauthorized distribution or external hosting is prohibited.
- Disable the public ASMX browser test/help page (`<webServices><protocols><remove name="Documentation" /></protocols></webServices>`) in production IIS configurations if external network access is reachable.

## Dependency & CI checks

- Run `nuget restore OPAOWebService.sln` and review NuGet security advisories (`NU1902` / `NU1903`) reported during `msbuild` in GitHub Actions.
- All pull requests must pass `msbuild` Release compilation and all unit tests in `OPAOWebService.Test` before merging to `main`.
