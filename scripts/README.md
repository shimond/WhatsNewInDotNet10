# File-based apps

Run any of these with `dotnet run <file>.cs` (needs the .NET 10 SDK; `#:include` needs SDK 10.0.300 or later).

| File | What it does |
|---|---|
| `seed.cs` | Seeds the Products API (`src/EfCore10`) with fake products (`#:package Bogus`), Bearer token from `PRODUCTS_TOKEN` |
| `check-stock.cs` | Exercise solution: prints products under a threshold, exit code 1 when there are any (also a shebang script) |
| `health.cs` | A Minimal API in one file (`#:sdk Microsoft.NET.Sdk.Web`), with `health.run.json` and `appsettings.json` |
| `health-aot.cs` | The same API kept native-AOT friendly: a record + `JsonSerializerContext` |
| `ci/stock-check.yml` | Bonus: run check-stock.cs as a GitHub Actions step |
| `run-verify.cmd` | Runs every scenario of the lesson and writes `verify.log` |

Token for the scripts (the tenant comes from the `tenant_id` claim, never from a header):

    dotnet user-jwts create --project ../src/EfCore10 --claim tenant_id=acme --output token
    set PRODUCTS_TOKEN=<the token>

Start the API with a throw-away database: `dotnet run --project ../src/EfCore10 -- --in-memory`.

Note: the course's `Directory.Build.props` and `global.json` in the parent folder also apply
to these scripts (net10.0, nullable, implicit usings, LangVersion latest).
To turn one into a project: `dotnet project convert seed.cs`.
