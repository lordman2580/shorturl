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
- **Serilog + OpenTelemetry** + **Seq** — structured logging + OTLP traces (P2)
- **Next.js 14 + React 18 + TypeScript** — frontend hero (`web/`)

## Design Highlights

- **Two-layer rate limiting** — global per-IP fixed window (ASP.NET Core
  `AddRateLimiter`) sits in front of every endpoint; per-feature role-based
  Redis Lua INCR+EXPIRE inside `POST /api/links` keeps multi-instance
  consistency.
- **Single-class hybrid cache** — `HybridShortLinkCache` runs L1
  (`IMemoryCache`) + L2 (Redis); on a Redis exception it enters a 30 s
  cool-down and degrades to memory-only without throwing.
- **Cache-aside with FK preserved** — cache stores
  `CachedShortLink(Id, OriginalUrl)` so cache hits can still enqueue click
  events without a DB round-trip.
- **`unnest()` bulk insert** — click events flush in a single SQL statement
  via PostgreSQL `unnest()` of six parallel arrays — no per-row
  `ExecuteAsync` loop.
- **RFC 7807 ProblemDetails** — every 4xx/5xx carries `type` URI + `title` +
  `status` + `detail` + `instance` + `traceId` (Activity.Current.Id), so an
  alert can be pivoted directly to its Seq trace.
- **Encrypted configuration** — `enc:` prefix in `appsettings.json` is
  decrypted at config-build time via AES-GCM; placeholders fail fast at
  startup if secrets are missing.
- **OAuth2 + JWT split** — Google OAuth handles first-time identity exchange
  (one-shot); subsequent API calls use a self-signed HS256 JWT with `sub` /
  `email` / `role` claims.

## Quick Start (本機)

1. 啟動依賴服務（Postgres + Redis + Seq）：
   ```bash
   docker run -d --rm --name shorturl-postgres -p 5432:5432 \
     -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=shorturl \
     postgres:16-alpine
   docker run -d --rm --name shorturl-redis -p 6379:6379 redis:7-alpine
   docker run -d --rm --name shorturl-seq -p 8081:80 -p 5341:5341 \
     -e ACCEPT_EULA=Y datalust/seq:latest
   ```
   或在 VS Code 跑 task `deps: up (postgres + redis + seq)`（`.vscode/tasks.json`）。
2. 設定 User Secrets：見 [`docs/secrets-setup.md`](docs/secrets-setup.md)
3. 執行 API：
   ```bash
   dotnet run --project src/ShortUrl.Api
   ```
4. 執行 Web：
   ```bash
   cd web
   cp .env.local.example .env.local
   npm install
   npm run dev               # http://localhost:3000
   ```
5. 觀測：Seq UI `http://localhost:8081`

## Documentation

- [Secrets setup](docs/secrets-setup.md)
- [OAuth setup](docs/auth-setup.md)
- [Deploy to Azure](docs/deploy-azure.md) · [CI/CD setup](docs/cicd-setup.md) · [Custom domain](docs/custom-domain-setup.md)
- [Web frontend](web/README.md) — Next.js 14 + React 18 + TypeScript
- [Contributing](CONTRIBUTING.md)
- [Changelog](CHANGELOG.md)

## License

[MIT](LICENSE) © 2026 Yell Huang
