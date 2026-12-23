# Upgrade samples

Files used in the "Upgrading to .NET 10" lesson. Copy what you need into your own project.

- `Directory.Packages.props` – central package management with 10.0.16 packages (latest 10.0.x patch, December 2026). Check with `dotnet package list --outdated --highest-minor`
- `Dockerfile` – SDK and runtime images on 10.0 (Ubuntu 24.04), running as the non-root app user
- `ci.yml` – GitHub Actions (checkout@v7, setup-dotnet@v6) that read the SDK version from global.json
