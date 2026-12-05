# PayLedger API container image.
# Build from the REPO ROOT (so Docker can see all the projects):
#   docker build -f PayLedger.Api/Dockerfile -t payledger-api .

# ---------- Stage 1: build (has the full .NET SDK) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Copy only the project files first and restore NuGet packages.
# Docker caches this layer, so packages are only downloaded again when a .csproj changes.
COPY PayLedger.Domain/PayLedger.Domain.csproj                 PayLedger.Domain/
COPY PayLedger.Application/PayLedger.Application.csproj       PayLedger.Application/
COPY PayLedger.Infrastructure/PayLedger.Infrastructure.csproj PayLedger.Infrastructure/
COPY PayLedger.Api/PayLedger.Api.csproj                       PayLedger.Api/
RUN dotnet restore PayLedger.Api/PayLedger.Api.csproj

# Now copy the source code and publish a Release build.
COPY . .
RUN dotnet publish PayLedger.Api/PayLedger.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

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
