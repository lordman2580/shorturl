# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] - 2026-04-26

### Added

- Solution skeleton: 4 source projects (`Domain` / `Application` / `Infrastructure` / `Api`) + 3 test projects.
- `Directory.Build.props` enforcing C# 13 / Nullable enable / `TreatWarningsAsErrors`.
- DI registration entry points: `AddApi()` / `AddApplication()` / `AddInfrastructure()`.
- `IEndpoint` auto-discovery with assembly scanning.
- Encrypted configuration provider with AES-GCM (`enc:` value support).
- `SecretsStartupValidator` to fail-fast on placeholder leaks.
- DbUp migration runner with five SQL scripts (roles seed + users + short_links + click_events + sequence).
- Three role seed: `admin` / `free_user` / `paid_user` with fixed UUIDs.
- Application abstractions for repositories, cache, queue, rate limiter, and current user context.
- Hybrid cache (`HybridShortLinkCache`) skeleton — single class for L1+L2.
- Redis-backed rate limiter (`RedisCreateShortLinkRateLimiter`) skeleton.
- OAuth2 (Google) + JWT Bearer authentication wiring.
- `Cloudflare Workers Gateway` skeleton (TypeScript / Hono).
- Azure Container Apps deployment skeleton (`bicep`).
- Git, Husky, GitHub Actions (CI + CodeQL + Dependabot) configured.
- Documentation: README / LICENSE / CONTRIBUTING / `docs/secrets-setup.md` / `docs/auth-setup.md` / `docs/deploy-azure.md`.

### Notes

- P0 ships only the framework; all business logic methods throw `NotImplementedException("P1")`.
- Smoke test: `GET /health` returns 200; business endpoints return 501 by design.

[Unreleased]: https://github.com/lordman2580/shorturl/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/lordman2580/shorturl/releases/tag/v0.1.0
