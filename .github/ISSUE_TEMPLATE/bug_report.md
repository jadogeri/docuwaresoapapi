---
name: Bug report
about: Report a reproducible OPAOWebService, DocuWare, or iasWorld integration issue
title: '[Bug]: '
labels: bug
---

## Summary

A clear and concise description of the bug or integration failure.

## Affected Area

- [ ] ASMX Web Service / WSDL (`DocuwareWebService`)
- [ ] Business Logic / Validation (`TaxService`, validators)
- [ ] iasWorld WCF Transaction Proxy (`IasWorldTransactionManager`, `TransactionServiceProxy`)
- [ ] Database / Oracle Queries (`TaxRepository`)
- [ ] DocuWare Workflow / Field Mapping
- [ ] CI / Build (`OPAOWebService.sln`, GitHub Actions)

## Reproduction steps

1. Target WebMethod / operation (e.g., `UpdateRealPropertyValuation`):
2. Input parameters used (use sample/redacted values):
3. Steps to reproduce:

## Expected and actual behavior

- **Expected behavior:**
- **Actual behavior (including `StatusCode` and `Message` returned):**

## Environment

- Hosting environment (IIS / IIS Express / Local):
- .NET Framework / Runtime version:
- App version / branch (`AssemblyInfo.cs`):
- Transaction type (`CAMA_RES`, etc.):

## Redacted diagnostics

Paste relevant Serilog entries, SOAP fault responses, or stack traces below.  
**Do not include credentials, connection strings, `appSettings.config`, `wcfEndpoints.config`, or confidential taxpayer data.** Security issues must be reported privately; see `SECURITY.md`.
