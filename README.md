# What's New in .NET 10 – code samples

One solution, one Minimal API project per lesson. Every project runs on its own port and has a
`.http` file with the requests used in the lesson, top to bottom.

```bash
dotnet build WhatsNewInDotNet10.slnx
```

Requirements: .NET 10 SDK (`dotnet --version` → 10.0.x), Visual Studio 2026 / Rider / VS Code.
Shared settings (net10.0, nullable, implicit usings) live in `Directory.Build.props`; the SDK is pinned in `global.json`.
Both are under **Solution Items** in Visual Studio.

| Lesson | Folder | Port | Run |
|---|---|---|---|
| Upgrading to .NET 10 | `samples/upgrade` | – | Dockerfile, CI and central package management samples |
| File-based apps | `scripts` | – | `dotnet run seed.cs`, `dotnet run check-stock.cs`, `dotnet run health.cs` |
| C# 14 | `src/CSharp14` | – | `dotnet run`, checks: `run-verify.cmd` |
| Built-in validation | `src/BuiltInValidation` | 5080 | `dotnet run` + `BuiltInValidation.http` |
| Server-Sent Events | `src/ServerSentEvents` | 5081 | `dotnet user-jwts create ...`, `dotnet run`, browse to the port |
| JSON Patch | `src/JsonPatch` | 5084 | `dotnet user-jwts create --role admin`, `dotnet run` |
| Exception handling | `src/ExceptionHandling` | 5085 | `dotnet run` + `.http` |
| EF Core 10 | `src/EfCore10` | 5086 | `dotnet user-jwts create --claim tenant_id=acme --role Admin`, `dotnet run`, checks: `run-verify.cmd` |
| Security | `src/Security` | 7001 | `dotnet dev-certs https --trust`, `dotnet run --launch-profile https`, checks: `run-verify.cmd` |

## Exercises and their solutions

The solutions are in the code, marked with an `Exercise` comment. Try the exercise first.

| Lesson | Where |
|---|---|
| Server-Sent Events | `src/ServerSentEvents/Orders/OrderFeed.cs` and `/orders/stream`: each user gets only their own orders |
| JSON Patch | `src/JsonPatch/Program.cs`: max 10 operations, no copy / move |
| File-based apps | `scripts/check-stock.cs` |

## Checking a lesson

Projects with a `run-verify.cmd` (C# 14, EF Core 10, Security, and `scripts`) run every scenario of the
lesson with `dotnet run -- --verify` and write the results to `verify.log` (for EF Core, also the generated SQL).

## Notes per project

**BuiltInValidation** – attributes on a record, `IValidatableObject` with no attributes at all,
a custom `[FutureDate]` attribute, a cross-field rule, `.DisableValidation()` on a webhook, and
`ProblemDetails` customization.

**ServerSentEvents** – the basics (`/prices`), then a realistic live stock feed (`ProductFeed`,
`PUT /products/{id}/stock` by an admin, `GET /products/stream` for signed-in users), JWT both ways
(query string via `OnMessageReceived`, or a Bearer header from Angular with `@microsoft/fetch-event-source`),
and the exercise solution `/orders/stream` (each user gets only their own orders).
Tokens: `dotnet user-jwts create --name admin1 --role admin` and `dotnet user-jwts create --name alice`.

**JsonPatch** – `Microsoft.AspNetCore.JsonPatch.SystemTextJson` with EF Core (SQLite): patch a DTO,
collect errors, validate the result, then save. The exercise limits (max 10 operations, no copy/move) are in.

**ExceptionHandling** – `AddProblemDetails` with traceId, `IExceptionHandler` mapping domain exceptions
to 404 / 409, the default 500, and the .NET 10 logging change (`SuppressDiagnosticsCallback` shown in a comment).

**EfCore10** – `LeftJoin`, named query filters (`SoftDelete` + `Tenant`) with a safe and an unsafe
recycle-bin endpoint side by side, `ExecuteUpdateAsync` with conditional setters, and complex types as JSON.
The tenant comes from the `tenant_id` claim of the JWT: `dotnet user-jwts create --claim tenant_id=acme --role Admin`.

**Security** – cookie auth with a `__Host-` cookie (Secure, HttpOnly, SameSite=Strict) answering 401/403 for API
endpoints; `/api/ping` variants showing which endpoints count as API (`DisableCookieRedirect`); `AllowCookieRedirect`,
the app-wide switch and the cookie events to restore redirects; authentication / authorization / Identity meters
with OpenTelemetry (console, or OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set); `.dev.localhost` host names and a
`shared-cookie` profile with `Cookie:Domain=dev.localhost`; an Angular interceptor in `client-angular/` and a
`fetch` version in `client-fetch/`.
