# PayLedger API container image.
# Build from the REPO ROOT (so Docker can see all the projects):
#   docker build -f src/PayLedger.Api/Dockerfile -t payledger-api .

# ---------- Stage 1: build (has the full .NET SDK) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Copy only the project files first and restore NuGet packages.
# Docker caches this layer, so packages are only downloaded again when a .csproj changes.
COPY src/PayLedger.Domain/PayLedger.Domain.csproj                 src/PayLedger.Domain/
COPY src/PayLedger.Application/PayLedger.Application.csproj       src/PayLedger.Application/
COPY src/PayLedger.Infrastructure/PayLedger.Infrastructure.csproj src/PayLedger.Infrastructure/
COPY src/PayLedger.Api/PayLedger.Api.csproj                       src/PayLedger.Api/
RUN dotnet restore src/PayLedger.Api/PayLedger.Api.csproj

# Now copy the source code and publish a Release build.
COPY src/ src/
RUN dotnet publish src/PayLedger.Api/PayLedger.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# ---------- Stage 2: run (small runtime image, no SDK, no source code) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# Listen on plain HTTP inside the container. HTTPS is handled in front of it
# (by Azure App Service in the cloud).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Don't run as root (the image ships a non-root "app" user).
USER $APP_UID

ENTRYPOINT ["dotnet", "PayLedger.Api.dll"]
