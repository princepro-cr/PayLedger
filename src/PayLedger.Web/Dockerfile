# PayLedger Web (Blazor) container image.
# Build from the REPO ROOT:
#   docker build -f src/PayLedger.Web/Dockerfile -t payledger-web .

# ---------- Stage 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore first (cached until the .csproj changes).
COPY src/PayLedger.Web/PayLedger.Web.csproj src/PayLedger.Web/
RUN dotnet restore src/PayLedger.Web/PayLedger.Web.csproj

# Then copy the code and publish.
# No --no-restore here: Blazor's _framework/blazor.web.js is only added when restore
# runs with the components present (the cached packages make this fast).
COPY src/PayLedger.Web/ src/PayLedger.Web/
RUN dotnet publish src/PayLedger.Web/PayLedger.Web.csproj -c Release -o /app /p:UseAppHost=false

# ---------- Stage 2: run ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "PayLedger.Web.dll"]
