# PayLedger

A digital wallet and payments app built with **.NET 10**: create wallets, top up, send money between wallets, and see a full ledger history. I built it to practise the skills used in payments and fintech engineering: safe money handling, secure APIs, automated testing, containers and CI.

![PayLedger wallets screen](web-complete/screenshot-wallets.png)

## Features

- Register and sign in (JWT authentication)
- Open several wallets, top up, and send money between wallets
- Full transaction history with paging
- Transfers are **idempotent**: a retried request never pays twice
- Webhooks signed with HMAC so receivers can verify them
- Rate limiting and security headers on the API
- Secrets loaded from **Azure Key Vault** (User Secrets for local development)

## Tech stack

| Area | Choice |
|---|---|
| Language / runtime | C#, .NET 10 |
| API | ASP.NET Core REST API (`/api/v1`, ProblemDetails errors) |
| Web UI | Blazor Web App (Interactive Server) |
| Data | SQL Server, Entity Framework Core 10 |
| Architecture | Onion: Domain, Application, Infrastructure, then Api and Web |
| Money | Stored as integer cents, never floating point |
| Security | JWT, rate limiting, security headers, HMAC webhooks, Azure Key Vault |
| Tests | xUnit unit tests, integration tests with WebApplicationFactory and Testcontainers, bUnit component tests |
| Containers | Docker and Docker Compose |
| CI | GitHub Actions builds and pushes images to GitHub Container Registry |

## Architecture

```
Blazor Web  ──HTTP + JWT──▶  REST API  ──▶  Application  ──▶  Domain
                                │                               ▲
                                └──────▶  Infrastructure (EF Core, SQL Server, Key Vault)
```

The Domain layer has no dependencies. Everything points inward.

## Tests

- 52 tests for the API and domain (unit and integration against a real SQL Server container)
- 29 tests for the web app (formatting helpers and shared components)

```
dotnet test
```

## Run it yourself

You need Docker. From the repo root:

```
copy .env.example .env      # then set the three secrets inside
docker compose up --build
```

- Web app: http://localhost:8081
- API health: http://localhost:8080/health
- API docs (Development): http://localhost:8080/scalar

## CI

Every push to `main` triggers a GitHub Actions workflow that builds the API and Web Docker images and publishes them to `ghcr.io`.

## Roadmap

- Host on Azure (Azure SQL free tier, Container Apps, secrets in Key Vault)
- Azure DevOps pipeline: build, test, deploy on every push
- Uptime monitoring

## Project layout

```
src/
  PayLedger.Domain/          entities and money rules
  PayLedger.Application/     use cases
  PayLedger.Infrastructure/  EF Core, SQL Server, Key Vault
  PayLedger.Api/             REST API
  PayLedger.Web/             Blazor UI
tests/                       unit, integration and component tests
```
