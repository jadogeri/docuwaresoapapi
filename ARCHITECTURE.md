# OPAOWebService Architecture & Feature Blueprint (v2.0.0)

**Version:** 2.0.0  
**Date:** December 18, 2026  
**Target Stack:** .NET 10 (ASP.NET Core + CoreWCF + SignalR + Dapper + SQLite/Oracle) & React 19 (TypeScript + Vite + Tailwind CSS v4 + RTK Query)

---

## 1. Configuration, Secrets & Startup
1. **IOptions & IOptionsSnapshot / IOptionsMonitor**: Strongly typed configuration classes (`IasSettings`, `OracleConnectionSettings`, `JwtSettings`, `DataProtectionSettings`, `CorsSettings`, `RateLimitingSettings`) that reload without restarting IIS.
2. **Options Validation (`ValidateDataAnnotations` & `ValidateOnStart`)**: Fails fast at startup if required IIS environment variables or User Secrets are missing or left as `placeholder`.
3. **.NET User Secrets**: Stores local development secrets in `%APPDATA%` outside Git (`UserSecretsId: 570f1f0b-8799-491f-82b7-1c0fa06d29aa`).
4. **Hierarchical Environment Variable Mapping (`__`)**: IIS Application Pool environment variables override `appsettings.json` keys cleanly (e.g., `JwtSettings__SecretKey`, `Oracle__MaxPoolSize`).
5. **IHostApplicationLifetime**: Hooks into `ApplicationStarted`, `ApplicationStopping`, and `ApplicationStopped` to flush Serilog and log graceful IIS recycles.
6. **Environment-Specific Startup (`IWebHostEnvironment`)**: Exposes Scalar UI, OpenAPI JSON, Developer Exception Page, and detailed SOAP faults in Development while enforcing HSTS and hardened error responses in Production.

## 2. Security, Authentication & Authorization
1. **JWT Bearer Authentication**: Stateless HMAC-SHA256 JWT validation supporting `Authorization: Bearer` headers, `AuthToken` HttpOnly cookies, and SignalR `access_token` query strings.
2. ~~Windows Authentication (Negotiate / Kerberos / NTLM)~~ — **Intentionally Excluded** per v2.0.0 specification.
3. **Policy-Based Authorization & Root RBAC**: Reusable policies (`RootOnly`, `AssessorAdmin`, `AssessorOrAbove`, `AuthenticatedUser`) backed by SQLite `Users` and `Roles` tables. Root users can create/delete/disable users, reset user passwords, create custom roles, and assign/elevate privileges; created users can reset their own passwords via security key or authenticated password change.
4. **ASP.NET Core Data Protection API**: Persists encryption keys to `C:\Keys\OPAOWebService\` on Windows/IIS (with a safe local fallback on non-Windows dev environments).
5. **CORS Policies (`AddCors`)**: Restricts browser access to configured `Cors:AllowedOrigins` with `AllowCredentials()`.
6. **Anti-Forgery (`IAntiforgery`)**: Configured with `X-CSRF-TOKEN` header and exposed via `/api/v1/system/antiforgery-token`.
7. **HSTS & HTTPS Redirection (`UseHsts`, `UseHttpsRedirection`)**: Enforces TLS in Production.
8. **Rate Limiting (`AddRateLimiter`)**: Fixed-window global limiter (`global`) and sliding-window auth limiter (`auth`).
9. **Secrets Masking in Logs (`SecretsMaskingEnricher`)**: Redacts passwords, Bearer tokens, security keys, and Oracle connection string passwords before writing Serilog JSON files.

## 3. API Design, Routing & Serialization
1. **Minimal APIs & Route Groups (`MapGroup`)**: `/api/v1/system` group for status, anti-forgery token, and embedded XML templates.
2. **Endpoint Filters (`AuditEndpointFilter : IEndpointFilter`)**: Structured timing and actor logging on Minimal API routes.
3. **Built-in OpenAPI Generation (`AddOpenApi`)**: Native `/openapi/v1.json` in .NET 10.
4. **Scalar API Reference (`MapScalarApiReference`)**: Interactive REST UI at `/scalar/v1` in Development.
5. **API Versioning (`Asp.Versioning`)**: Supports `v1` and `v2` URL segments and `X-Api-Version` headers alongside legacy `/api/...` compatibility routes.
6. **System.Text.Json Source Generators**: `OpaoJsonSerializerContext` pre-compiles JSON serialization at build time.
7. **Strict JSON Deserialization (`JsonUnmappedMemberHandling.Disallow`)**: Rejects unexpected fields on auth and admin request DTOs with `400 Bad Request`.
8. **Typed Results (`TypedResults` / `Results<...>`)**: Compile-time return type safety on Minimal API endpoints.
9. **Problem Details (`AddProblemDetails`)**: RFC 9457 error responses enriched with W3C `traceId`.

## 4. Resilience, HTTP & External Integrations (WCF / REST)
1. **IHttpClientFactory & Typed Clients**: `IasWorldHttpClient` manages outbound HTTP health/reachability checks cleanly.
2. **Standard Resilience Handler (`Microsoft.Extensions.Http.Resilience`)**: Adds exponential backoff retries, circuit breakers, and timeouts.
3. **CoreWCF Middleware (`UseServiceModel`)**: Hosts `/OPAOService.svc` side-by-side with REST and SignalR.
4. **WCF `ClientCredentials` & `EndpointBehavior`**: `WsSecurityBehavior` / `WsSecurityInspector` / `WsSecurityHeader` attach WS-Security headers to outbound iasWorld calls.
5. **Keyed Dependency Injection (`AddKeyedScoped`)**: Registers `"standard"` and `"gis"` `ITransactionClientFactory` bindings by key.
6. **Scoped Lifetime Management (`AddScoped`)**: Ensures per-request Oracle connections, repositories, and WCF proxies dispose cleanly.

## 5. Real-Time, Background Work & Performance
1. **SignalR (`MapHub<NotificationHub>("/hubs/notifications")`)**: Pushes real-time audit and valuation events to the React SPA over WebSockets.
2. **Background Services (`TransactionAuditWorker : BackgroundService`)**: Persists queued audit records to SQLite and broadcasts SignalR notifications asynchronously.
3. **System.Threading.Channels (`AuditChannelQueue`)**: Bounded producer/consumer channel decoupling API/SOAP latency from persistence and WebSocket fan-out.
4. **Output Caching (`AddOutputCache`)**: Caches `/api/v1/roles` with `"roles"` tag invalidation on create/delete.
5. **HybridCache (`AddHybridCache`)**: Stampede-resistant L1/L2 caching in `RoleService`.
6. **Response Compression (`AddResponseCompression`)**: Brotli and Gzip compression for HTTPS JSON/XML responses.
7. **Static Assets Optimization (`MapStaticAssets`)**: Serves fingerprinted React SPA assets in .NET 10.
8. **SPA Fallback Routing (`MapFallbackToFile`)**: Routes client-side React Router paths to `index.html` after CoreWCF and API routes.

## 6. Observability, Diagnostics & Error Handling
1. **Global Exception Handler (`GlobalExceptionHandler : IExceptionHandler`)**: Returns RFC 9457 ProblemDetails with `traceId`.
2. **Health Checks (`MapHealthChecks("/healthz")`)**: Checks SQLite, Oracle DB connectivity, iasWorld reachability, and disk space.
3. **OpenTelemetry Integration**: Exports ASP.NET Core and HttpClient traces and metrics under service `OPAOWebService` v2.0.0.
4. **W3C Activity / TraceIdentifier**: Surfaced via `X-Trace-Id` header and ProblemDetails.
5. **HTTP Logging Middleware (`AddHttpLogging`)**: Logs method, path, status, and duration with `Authorization` and `Cookie` redacted.
6. **Structured Logging (`ILogger<T>` + `[LoggerMessage]`)**: Source-generated zero-allocation log methods in `OpaoLogMessages`.
7. **Developer Exception Page (`UseDeveloperExceptionPage`)**: Enabled strictly in Development.

## 7. Middleware, Data & Testing
1. **Custom Middleware (`AuditContextMiddleware : IMiddleware`)**: Injects `X-Trace-Id`, `X-Jurisdiction`, and `X-Response-Time-Ms`.
2. **Forwarded Headers Middleware (`UseForwardedHeaders`)**: Preserves client IP and HTTPS scheme behind IIS/reverse proxies.
3. **Request Timeouts (`AddRequestTimeouts`)**: Cancels stalled requests cleanly via `CancellationToken`.
4. **File Providers (`EmbeddedFileProvider`)**: Serves embedded XML templates (`Templates/CamaResTemplate.xml`).
5. **WebApplicationFactory<Program>**: In-memory ASP.NET Core + CoreWCF integration test suite in `OPAOWebService.Test`.

## 8. CoreWCF & Outbound SOAP Enhancements
1. **CoreWCF Server-Side Message Inspector (`SoapMessageInspector : IDispatchMessageInspector`)**: Logs sanitized SOAP envelopes with sensitive XML tags masked.
2. **CoreWCF `IErrorHandler` (`SoapErrorHandler`)**: Maps unhandled SOAP exceptions to structured SOAP Faults without leaking stack traces in Production.
3. **WCF Channel Pooling (`CachedTransactionChannelFactory`)**: Singleton cache of `ChannelFactory<ITransaction>` per endpoint URL.

## 9. Oracle Database & Data Access
1. **Dapper**: Strongly typed parameterized `QueryFirstOrDefault` and `ExecuteScalar` in `TaxRepository`.
2. **Oracle Connection Pooling & CommandTimeout Tuning**: `Min Pool Size`, `Max Pool Size`, `Connection Timeout`, and `CommandTimeoutSeconds` in `OracleConnectionSettings`.
3. **Database Health Check (`OracleHealthCheck`)**: Integrated into `/healthz`.

## 10. Assessment Transaction Safety & Auditing
1. **Idempotency Keys (`IdempotencyService`)**: Prevents duplicate `CAMA_RES` submissions for the same `ParcelId + TaxYear + Valuations` within a 2-minute window.
2. **Audit Trail Table (`AuditLogs`)**: Records actor (`WHO`), timestamp (`WHEN`), action, `ParcelId`, `TaxYear`, `RevisedLand`, `RevisedBldg`, `RevisedTot`, `TransactionId`, `Status`, `Message`, and `TraceId`.

## 11. Security & IIS Production Hardening
1. **IIS `web.config` Alignment**: Aligns `maxAllowedContentLength` (100 MB) and `requestTimeout` (5 min) with Kestrel `MaxRequestBodySize` and enables `<webSocket enabled="true" />`.
2. **Security Response Headers (`SecurityHeadersMiddleware`)**: Sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, and `Content-Security-Policy`.

## 12. Shared `/authenticate` + Pre-CoreWCF Token Guard
1. **Shared `IAuthService` & `ITokenService`**: Both REST `POST /api/v1/auth/authenticate` and CoreWCF `Authenticate` validate credentials via Argon2id/SQLite and issue identical signed JWTs.
2. **REST Endpoint Protection**: `AddJwtBearer` + `[Authorize(Policy = ...)]` protects all operational and admin controllers.
3. **Pre-CoreWCF Token Guard (`CoreWcfTokenGuardMiddleware`)**: Runs *before* `UseServiceModel`. Permits WSDL GET requests and the `Authenticate` SOAP action; intercepts all other `/OPAOService.svc` POST requests, validates the JWT Bearer token, and immediately short-circuits with HTTP `401` and a `s:Client.Unauthorized` SOAP Fault if missing or invalid—never hitting CoreWCF, `OPAOService`, Oracle, or iasWorld.
