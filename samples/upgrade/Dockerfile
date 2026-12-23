# 10.0 tags are Ubuntu 24.04 (new in .NET 10; no Debian images).
# Smaller alternative: mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled (no shell, non-root by default).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Products.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# run as the non-root "app" user that the .NET images include
USER $APP_UID
ENTRYPOINT ["dotnet", "Products.Api.dll"]
