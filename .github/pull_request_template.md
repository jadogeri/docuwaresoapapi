## Description

Explain the change, motivation, and related DocuWare workflow or iasWorld transaction requirement.

## Areas affected

- [ ] ASMX Web Service / WSDL contract (`DocuwareWebService`, `IDocuwareWebService`)
- [ ] Business logic / validation (`TaxService`, validators, DTOs)
- [ ] Infrastructure / iasWorld WCF proxy (`IasWorldTransactionManager`, `TransactionServiceProxy`)
- [ ] Database repositories / SQL queries (`TaxRepository`)
- [ ] Configuration / CI workflow (`Web.config`, `*.template`, `.github/workflows`)
- [ ] Documentation (`README.md`, architecture diagrams)

## Validation

- [ ] `nuget restore OPAOWebService.sln`
- [ ] `msbuild OPAOWebService.sln /p:Configuration=Release /p:Platform="Any CPU"`
- [ ] `dotnet test OPAOWebService.Test\OPAOWebService.Test.csproj --configuration Release --no-build`
- [ ] Local IIS Express / ASMX endpoint smoke test (`UpdateRealPropertyValuation` / SOAP test page)
- [ ] DocuWare WSDL refresh & workflow test (if method names, parameters, or namespaces changed)

## Review checklist

- [ ] Input parameters validated and cleaned before calling business/service layers
- [ ] No credentials, connection strings, or internal server URLs committed (`appSettings.config`, `wcfEndpoints.config`, `*.wsdl`, `*.disco`, `*.xsd` remain ignored)
- [ ] Sensitive payloads are not logged to Serilog / Application Insights
- [ ] XML documentation (`/// <summary>`) and `AssemblyInfo.cs` version updated where applicable
- [ ] Any unrun tests or environment limitations stated explicitly
