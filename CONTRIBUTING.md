# Contributing

Thank you for contributing to `OPAOWebService`. Follow these guidelines to keep the codebase, WSDL contracts, and CI pipeline reliable and secure.

## Development setup

- **OS & IDE:** Windows with Visual Studio 2022+ (with `.NET desktop development` and `ASP.NET and web development` workloads), .NET Framework 4.8 Developer Pack and .NET 10 SDK. Both projects target .NET Framework 4.8; the SDK builds the SDK-style test project.
- **Local Configuration:** Copy `OPAOWebService\App_Config\appSettings.config.template` and `wcfEndpoints.config.template` to files without the `.template` suffix in that same directory. Populate only local development credentials. Never commit the populated `.config` files.

## Coding & architecture standards

- **Layered Separation:**
  - `DocuwareWebService` (`.asmx`): Input trimming/sanitization, Serilog request logging, and centralized `ExecuteWebMethod` exception-to-`TransactionStatusCodes` mapping.
  - `Business` (`TaxService`, validators): Business rules, validation orchestration, and domain entity construction.
  - `Infrastructure` (`IasWorldTransactionManager`, `TransactionServiceProxy`): WCF client lifecycle, XML parsing, lock checks, and iasWorld validation/submission.
  - `Data` (`TaxRepository`, constants): Parameterized Oracle queries and shared constants (`TransactionNames`, `TransactionStatusCodes`).
- **Naming & Documentation:**
  - Use clear `Verb + Noun` names on `[WebMethod]` operations (e.g., `UpdateRealPropertyValuation`) with a plain-English `[WebMethod(Description = "...")]` for DocuWare Workflow Designer consumers.
  - Include XML `<summary>` and `<remarks>` headers (`Author`, `Since`, `Version`, `File`) on new classes and interfaces, and use `/// <inheritdoc />` on interface implementations.
  - Use `TransactionStatusCodes.SUCCESS` and `TransactionStatusCodes.FAILURE` instead of raw integer literals.

## Verification before opening a Pull Request

Build the solution and run all three hermetic suites. The existing `.github/workflows/dotnet-ci.yml` runs them together; these filters also let you run each scope separately:

```powershell
nuget restore OPAOWebService.sln
msbuild OPAOWebService.sln /p:Configuration=Release /p:Platform="Any CPU" /restore
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj --configuration Release --no-build --filter "FullyQualifiedName~.Unit."
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj --configuration Release --no-build --filter "TestCategory=Integration"
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj --configuration Release --no-build --filter "TestCategory=E2E"
```

## Pull request guidelines

1. Keep changes focused on a single feature, endpoint, or bug fix.
2. Add or update unit tests in `OPAOWebService.Test` using mocked interfaces (`ITaxRepository`, `ITransactionManager`, `ITaxService`)—never write unit tests that call live Oracle or iasWorld endpoints.
3. Verify `git status` before pushing to ensure no secrets, `.wsdl`/`.disco`/`.xsd` files, or local `bin/`/`obj/` artifacts are staged.
4. Note in the PR description if a change alters the ASMX WSDL signature so DocuWare administrators know to refresh the Web Service definition after deployment.

## Test scope and documentation

- Put isolated implementation tests under `Unit/`. Mock a dependency, not the subject under test; verify calls and meaningful outputs instead of unconditional `Assert.Pass`.
- Put multi-component, offline pipeline tests under `Integration/`. These exercise `DocuwareWebService`, `TaxService`, validators and XML models together, replacing Oracle and iasWorld at their interfaces. They are not live database or WCF integration tests.
- Put hermetic HTTP tests under `E2E/`, with `[Category("E2E")]`. Use the local ASMX host and dummy iasWorld server under `E2E/Support/`; never add live endpoints, credentials or a test-mode switch to production startup. These tests run in normal CI. See the [test guide](OPAOWebService.Test/README.md) for commands, loopback hosting permissions and coverage limitations.
- Keep the existing project/document titles. Update removed type and operation names to the actual source declarations.
- Update `assets/designs/class_diagram.mermaid` and the identical README class diagram together. Regenerate the PNG exports after changing Mermaid sources; the source diagrams are authoritative.
- The `PersonalPropertyStatusRequest`, `PersonalPropertyTransaction` and `Asset` types exist, but there is no public personal-property `[WebMethod]` yet. Do not document one as available.
