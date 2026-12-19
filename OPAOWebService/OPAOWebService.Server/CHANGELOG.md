# Changelog — OPAOWebService.Server

## [2.0.0] - 2026-12-18
- Implemented v2.0.0 architecture from `app_ideas.docx` (excluding Windows Authentication).
- Migrated SQLite/Argon2id/JWT auth and telemetry log services from `rest_old`.
- Added Root User & Role Management (`UsersController`, `RolesController`), Audit Trail (`AuditController`, `TransactionAuditWorker`), SignalR `NotificationHub`, and pre-CoreWCF JWT token guard (`CoreWcfTokenGuardMiddleware`).
- Added Dapper Oracle access, Cached WCF `ChannelFactory<ITransaction>`, `IdempotencyService`, `/healthz`, OpenTelemetry, Rate Limiting, and hardened IIS `web.config`.
