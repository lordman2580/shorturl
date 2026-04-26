---
author: Yell Huang
date: 2026-04-26
version: 1.10
---

# Packages

## .NET 9 (NuGet)

### ShortUrl.Domain
無外部依賴（純 BCL）。

### ShortUrl.Application
| Package | Version | 用途 |
|---|---|---|
| FluentValidation | 11.11.0 | request validation rules |
| FluentValidation.DependencyInjectionExtensions | 11.11.0 | `AddValidatorsFromAssembly` |
| Microsoft.Extensions.DependencyInjection.Abstractions | 9.0.0 | DI 抽象 |

### ShortUrl.Infrastructure
| Package | Version | 用途 |
|---|---|---|
| Dapper | 2.1.66 | 輕量 ORM |
| Npgsql | 9.0.2 | PostgreSQL ADO.NET 驅動 |
| dbup-postgresql | 6.0.3 | SQL-first migration runner |
| StackExchange.Redis | 2.8.22 | Redis client（cache + rate limit） |
| Microsoft.Extensions.Caching.Memory | 9.0.0 | L1 cache |
| Microsoft.Extensions.Configuration.* | 9.0.0 | configuration 抽象、binder |
| Microsoft.Extensions.Hosting.Abstractions | 9.0.0 | IHostedService |
| Microsoft.Extensions.Options | 9.0.0 | IOptions pattern |
| Microsoft.Extensions.Options.DataAnnotations | 9.0.0 | options 啟動驗證 |
| Microsoft.IdentityModel.Tokens | 8.3.0 | JWT 簽章 |
| System.IdentityModel.Tokens.Jwt | 8.3.0 | JwtSecurityTokenHandler |

### ShortUrl.Api
| Package | Version | 用途 |
|---|---|---|
| Microsoft.AspNetCore.Authentication.Google | 9.0.0 | Google OAuth2 handler |
| Microsoft.AspNetCore.Authentication.JwtBearer | 9.0.0 | 自家 JWT Bearer 驗證 |
| FluentValidation.AspNetCore | 11.3.0 | endpoint filter 整合 |
| Serilog.AspNetCore | 9.0.0 | structured logging |
| Serilog.Sinks.Console | 6.0.0 | console sink |
| Microsoft.Extensions.Diagnostics.HealthChecks | 9.0.0 | `/health` |

### Test Projects
| Package | Version | 用途 |
|---|---|---|
| xunit | 2.9.2 | test framework |
| xunit.runner.visualstudio | 2.8.2 | VS test runner |
| Microsoft.NET.Test.Sdk | 17.12.0 | test SDK |
| FluentAssertions | 6.12.2 | 流暢斷言 |
| NSubstitute | 5.3.0 | mock framework |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.0 | WebApplicationFactory |
| coverlet.collector | 6.0.2 | code coverage |
| Testcontainers | 4.1.0 | P1 整合測試的容器抽象層 |
| Testcontainers.PostgreSql | 4.1.0 | P1 整合測試起 Postgres 容器 |
| Testcontainers.Redis | 4.1.0 | P1 整合測試起 Redis 容器 |

### Tooling (.config/dotnet-tools.json)
| Tool | Version | 用途 |
|---|---|---|
| Husky | 0.9.1 | git hooks（pre-commit / pre-push） |

## Cloudflare Workers (npm)

### dependencies
| Package | Version | 用途 |
|---|---|---|
| hono | ^4.6.0 | router framework |
| jose | ^5.9.0 | JWT verify (HS256) |

### devDependencies
| Package | Version | 用途 |
|---|---|---|
| @cloudflare/workers-types | ^4.20250101.0 | TypeScript types for Workers runtime |
| typescript | ^5.6.0 | TS compiler |
| wrangler | ^3.95.0 | CF Workers CLI |
