# ShortUrl

A short URL service with hybrid cache, OAuth2 authentication, and role-based
rate limiting. Built with .NET 9 / Dapper / PostgreSQL / Redis. Cloudflare
Workers serves as the API Gateway in front of an Azure Container Apps origin.

## Architecture

```
[Client]
   ↓ HTTPS
[Cloudflare Workers]   ← API Gateway (TypeScript / Hono)
   • JWT verification
   • Rate limiting (per-IP)
   • CORS / security headers
   • Routing & proxy
   ↓ HTTPS
[Azure Container Apps]  ← Origin (.NET 9 / ASP.NET Core)
   • Minimal API + IEndpoint auto-discovery
   • Dapper + PostgreSQL (DbUp migrations)
   • Hybrid cache (IMemoryCache + Redis)
   • OAuth2 (Google) + JWT Bearer
   • Channel-based click event flush
```

## Tech Stack

- **.NET 9 / C# 13** — Nullable enable, TreatWarningsAsErrors
- **Dapper + Npgsql** — PostgreSQL access (no EF Core)
- **DbUp** — SQL-first migrations
- **StackExchange.Redis** — distributed cache + rate limit state
- **OAuth2 (Google) + JWT Bearer** — three roles: Admin / FreeUser / PaidUser
- **Cloudflare Workers + Hono** — API gateway (TypeScript)
- **Azure Container Apps** — origin runtime
- **Serilog + OpenTelemetry** — observability (P2)

## Quick Start (本機)

1. 啟動依賴服務：
   ```bash
   docker compose -f "C:/My Stuff/My Papper/Setup Env/postgres/docker-compose-postgres.yml" up -d
   docker compose -f "C:/My Stuff/My Papper/Setup Env/redis/docker-compose-redis.yml" up -d
   ```
2. 設定 User Secrets：見 [`docs/secrets-setup.md`](docs/secrets-setup.md)
3. 執行：
   ```bash
   dotnet run --project src/ShortUrl.Api
   ```

## Documentation

- [Secrets setup](docs/secrets-setup.md)
- [OAuth setup](docs/auth-setup.md)
- [Deploy to Azure](docs/deploy-azure.md)
- [Contributing](CONTRIBUTING.md)
- [Changelog](CHANGELOG.md)

## License

[MIT](LICENSE) © 2026 Yell Huang
