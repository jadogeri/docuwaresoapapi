# Contributing

Thank you for contributing to `OPAOWebService` (`DocuwareAPI`). Follow these guidelines to keep the codebase, WSDL contracts, and CI pipeline reliable and secure.

## Development setup

- **OS & IDE:** Windows with Visual Studio 2022+ (with `.NET desktop development` and `ASP.NET and web development` workloads) and .NET 10 SDK (for running `OPAOWebService.Test`).
- **Local Configuration:** Copy the sample/template config files into your local `appSettings.config` and `App_Config\wcfEndpoints.config` and populate valid dev credentials. Never commit the populated `.config` files.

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

Run the exact commands used by `.github/workflows/dotnet-ci.yml`:

```powershell
nuget restore OPAOWebService.sln
msbuild OPAOWebService.sln /p:Configuration=Release /p:Platform="Any CPU" /restore
dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj --configuration Release --no-build
```

## Pull request guidelines

1. Keep changes focused on a single feature, endpoint, or bug fix.
2. Add or update unit tests in `OPAOWebService.Test` using mocked interfaces (`ITaxRepository`, `ITransactionManager`, `ITaxService`)—never write unit tests that call live Oracle or iasWorld endpoints.
3. Verify `git status` before pushing to ensure no secrets, `.wsdl`/`.disco`/`.xsd` files, or local `bin/`/`obj/` artifacts are staged.
4. Note in the PR description if a change alters the ASMX WSDL signature so DocuWare administrators know to refresh the Web Service definition after deployment.
