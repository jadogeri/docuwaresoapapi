# OPAOWebService Architecture & Feature Blueprint

## 1. Configuration, Secrets & Startup
1. **IOptions & IOptionsSnapshot**: Strongly typed configuration classes (`IasSettings`, `OracleConnectionSettings`, `JwtSettings`) that reload automatically when config files change without restarting IIS.
2. **Options Validation (`ValidateDataAnnotations` & `ValidateOnStart`)**: Fails fast at startup if an IIS environment variable or User Secret is missing or malformed.
3. **.NET User Secrets**: Stores local development secrets in `%APPDATA%` outside your Git repository to prevent accidental credential leaks.
4. **Hierarchical Environment Variable Mapping (`__`)**: Lets IIS Application Pool environment variables override `appsettings.json` keys without changing C# code.
5. **IHostApplicationLifetime**: Hooks into `ApplicationStarted`, `ApplicationStopping`, and `ApplicationStopped` to flush logs or gracefully close Oracle/WCF connections during IIS recycles.
6. **Environment-Specific Startup (`IWebHostEnvironment`)**: Separates Development diagnostics (Scalar UI, detailed SOAP faults) from locked-down Production behavior.

## 2. Security, Authentication & Authorization
1. **JWT Bearer Authentication**: Validates stateless bearer tokens for your React SPA and external REST consumers.
2. **Windows Authentication (Negotiate / Kerberos / NTLM)**: Authenticates internal corporate Active Directory users silently in IIS without login prompts.
3. **Policy-Based Authorization**: Defines reusable role and claim rules (e.g., `[Authorize(Policy = "AssessorAdmin")]`) across controllers and endpoints.
4. **ASP.NET Core Data Protection API**: Encrypts cookies, tokens, and sensitive payloads using keys persisted to a shared folder (`C:\Keys\OPAOWebService\`) across IIS worker processes.
5. **CORS Policies (`AddCors`)**: Restricts browser access strictly to approved internal React origins while allowing `AllowCredentials()` for auth cookies.
6. **Anti-Forgery (`IAntiforgery`)**: Protects cookie-authenticated endpoints against Cross-Site Request Forgery (CSRF) attacks.
7. **HSTS & HTTPS Redirection (`UseHsts`, `UseHttpsRedirection`)**: Enforces encrypted TLS traffic and prevents protocol downgrade attacks in IIS.
8. **Rate Limiting (`AddRateLimiter`)**: Throttles abusive or runaway API callers using fixed-window, sliding-window, or token-bucket algorithms.
9. **Secrets Masking in Logs (`LogRedaction` / Enrichers)**: Strips passwords, tokens, and connection strings before writing logs to disk.

## 3. API Design, Routing & Serialization
1. **Minimal APIs & Route Groups (`MapGroup`)**: Lets you build lightweight, high-speed internal endpoints (like health checks or lookup endpoints) with shared prefixes and filters.
2. **Endpoint Filters (`IEndpointFilter`)**: Runs reusable validation, logging, or audit logic right before and after endpoint execution.
3. **Built-in OpenAPI Generation (`AddOpenApi`)**: Generates `/openapi/v1.json` natively in .NET 10 without heavy third-party reflection overhead.
4. **Scalar API Reference (`MapScalarApiReference`)**: Provides a modern, interactive UI for testing REST endpoints and inspecting schemas in Development.
5. **API Versioning (`Asp.Versioning`)**: Supports side-by-side `v1` and `v2` endpoints so you can evolve APIs without breaking existing clients.
6. **System.Text.Json Source Generators**: Pre-compiles JSON serialization at build time for faster throughput and lower memory allocation.
7. **Strict JSON Deserialization (`JsonUnmappedMemberHandling.Disallow`)**: Rejects payloads containing unexpected or misspelled fields instead of silently ignoring them.
8. **Typed Results (`Results<Ok<T>, BadRequest, NotFound>`)**: Enforces compile-time return type safety and accurate OpenAPI status codes.
9. **Problem Details (`AddProblemDetails`)**: Standardizes all 4xx/5xx API errors into RFC 9457 JSON objects (`type`, `title`, `status`, `detail`, `traceId`).

## 4. Resilience, HTTP & External Integrations (WCF / REST)
1. **IHttpClientFactory & Typed Clients**: Manages connection pooling and DNS rotation cleanly when calling external REST or GIS services.
2. **Standard Resilience Handler (`Microsoft.Extensions.Http.Resilience`)**: Adds automatic retries with exponential backoff, circuit breakers, and timeouts to outbound calls.
3. **CoreWCF Middleware (`UseServiceModel`)**: Hosts enterprise SOAP endpoints (`/OPAOService.svc`) side-by-side with REST APIs in the same ASP.NET Core process.
4. **WCF `ClientCredentials` & `EndpointBehavior`**: Attaches WS-Security usernames/passwords (`TransportWithMessageCredential`) and custom SOAP headers cleanly to outbound `TransactionClient` calls.
5. **Keyed Dependency Injection (`AddKeyedScoped`)**: Registers multiple implementations of the same interface (e.g., standard `Transaction.svc` vs. `/gis` endpoint) cleanly by key.
6. **Scoped Lifetime Management (`AddScoped`)**: Ensures per-request resources like Oracle connections and WCF clients are created and disposed cleanly per HTTP/SOAP call.

## 5. Real-Time, Background Work & Performance
1. **SignalR (`MapHub`)**: Pushes real-time UI notifications (such as long-running iasWorld batch results or error alerts) directly to your React frontend over WebSockets.
2. **Background Services (`BackgroundService` / `IHostedService`)**: Runs scheduled sync jobs, queue processors, or cleanup tasks inside your server process.
3. **System.Threading.Channels**: Creates high-throughput, thread-safe in-memory producer/consumer queues between API controllers and background workers.
4. **Output Caching (`AddOutputCache`)**: Caches expensive read-only database or lookup responses on the server with tag-based cache invalidation.
5. **HybridCache (`AddHybridCache`)**: Combines fast in-memory L1 caching with distributed L2 caching (Redis/SQL) while preventing cache stampedes.
6. **Response Compression (`AddResponseCompression`)**: Compresses large JSON and XML responses using Brotli or Gzip to speed up network transfers.
7. **Static Assets Optimization (`MapStaticAssets`)**: Serves your compiled React SPA files with automatic fingerprinting, ETags, and pre-compression in .NET 10.
8. **SPA Fallback Routing (`MapFallbackToFile`)**: Routes client-side React Router URLs cleanly to `index.html` without interfering with `/api` or `.svc` routes.

## 6. Observability, Diagnostics & Error Handling
1. **Global Exception Handler (`IExceptionHandler`)**: Catches unhandled exceptions centrally, logs structured context, and returns safe ProblemDetails responses.
2. **Health Checks (`AddHealthChecks` & `MapHealthChecks`)**: Monitors Oracle DB connectivity, iasWorld endpoint reachability, and disk space for IIS monitoring tools.
3. **OpenTelemetry Integration**: Exports distributed traces, metrics, and correlation IDs across REST, CoreWCF, and Oracle database calls.
4. **W3C Activity / TraceIdentifier**: Automatically attaches a unique `traceId` to every request so you can correlate React UI errors with server logs.
5. **HTTP Logging Middleware (`AddHttpLogging`)**: Selectively logs incoming/outgoing request headers, status codes, and bodies for troubleshooting.
6. **Structured Logging (`ILogger<T>` + `[LoggerMessage]`)**: Uses compile-time source-generated logging methods for zero-allocation, searchable JSON logs.
7. **Developer Exception Page (`UseDeveloperExceptionPage`)**: Displays full stack traces, query strings, and headers during local debugging.

## 7. Middleware, Data & Testing
1. **Custom Middleware (`IMiddleware`)**: Intercepts requests to inject custom audit headers, tenant/jurisdiction context, or timing metrics.
2. **Forwarded Headers Middleware (`UseForwardedHeaders`)**: Preserves the real client IP address and HTTPS scheme when running behind an IIS reverse proxy or load balancer.
3. **Request Timeouts (`AddRequestTimeouts`)**: Cancels slow requests via `CancellationToken` so hung Oracle queries or SOAP calls don't exhaust IIS worker threads.
4. **File Providers (`IFileProvider`)**: Reads embedded templates (like XML transaction templates or printable PDFs) safely without fragile relative file paths.
5. **WebApplicationFactory<TProgram>**: Spins up your entire ASP.NET Core + CoreWCF server in memory for fast, automated integration testing in xUnit/NUnit.

## 8. CoreWCF & Outbound SOAP Enhancements
1. **CoreWCF Server-Side Message Inspectors (`IDispatchMessageInspector`)**: Captures and logs raw incoming SOAP envelopes from DocuWare or external workflows before deserialization—invaluable when debugging malformed XML payloads.
2. **CoreWCF `IErrorHandler`**: Converts unhandled C# exceptions inside `/OPAOService.svc` into clean, structured SOAP Faults (or guaranteed `BaseTransactionResponse` failures) without leaking stack traces in Production.
3. **WCF Channel Pooling / Factory Caching**: `ChannelFactory<T>` is expensive to construct on every request. Caching a single `ChannelFactory<ITransaction>` (as a Singleton) and calling `.CreateChannel()` per request dramatically reduces latency and memory overhead on iasWorld calls.

## 9. Oracle Database & Data Access
1. **Dapper (`QueryFirstOrDefaultAsync` / `ExecuteAsync`)**: Pairs cleanly with your existing `Oracle.ManagedDataAccess.Core` connection to eliminate boilerplate `OracleDataReader` mapping code and prevent SQL injection with strongly typed parameters.
2. **Oracle Connection Pooling & CommandTimeout Tuning**: Setting explicit `Min Pool Size`, `Max Pool Size`, and `Connection Timeout` in your `OracleConnectionSettings` prevents IIS thread starvation during peak assessment batches.
3. **Database Health Check (`AspNetCore.HealthChecks.Oracle`)**: Extends `/healthz` so it verifies live Oracle database connectivity and iasWorld endpoint reachability before IIS routes traffic.

## 10. Assessment Transaction Safety & Auditing
1. **Idempotency Keys (Duplicate Transaction Guard)**: Prevents DocuWare workflow retries or double-clicks from submitting duplicate `CAMA_RES` valuation updates for the same `ParcelId` + `TaxYear` within a short window.
2. **Audit Trail Interceptor / Table**: Records who (`WHO`), when (`WEN`), the before/after valuation numbers (`RevisedLand`, `RevisedBldg`, `RevisedTot`), and the raw iasWorld `TransactionId` returned on every `SUCCESS` or `FAILURE`.

## 11. Security & IIS Production Hardening
1. **IIS `web.config` Request Limits & Timeout Alignment**: Aligning `maxAllowedContentLength` and `requestTimeout` in `web.config` with Kestrel's `MaxRequestBodySize` prevents IIS from cutting off large batch XML payloads before they reach CoreWCF.
2. **Security Response Headers Middleware**: Adds `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, and `Content-Security-Policy` headers on all REST and SPA responses.

## 12. Shared `/authenticate` + CoreWCF Token Guard
1. **Shared `IAuthService` & `ITokenService`**: Both your REST controller (`POST /api/auth/authenticate`) and your CoreWCF endpoint (`Authenticate(...)`) inject the same `IAuthService` to validate user credentials (via SQLite/Argon2) and generate a signed JWT token.
2. **REST Endpoint Protection (`AddJwtBearer` + `[Authorize]`)**: Standard ASP.NET Core JWT middleware validates the `Authorization: Bearer <token>` header before hitting any protected REST controller, automatically rejecting missing or expired tokens with `401 Unauthorized`.
3. **CoreWCF Pre-Execution Token Guard (`IDispatchMessageInspector` / Middleware)**: Intercepts incoming CoreWCF SOAP requests before `OPAOService` is invoked. For any operation other than `Authenticate`, it reads and validates the JWT from the HTTP `Authorization: Bearer <token>` header (or SOAP header) using `ITokenService`—if the token is missing, malformed, or expired, it immediately short-circuits the request with a structured failure response (`StatusCode = FAILURE` / SOAP Fault) without ever hitting `OPAOService`, `TaxService`, Oracle, or iasWorld.
