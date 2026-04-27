---
author: Yell Huang
date: 2026-04-27
version: 2.00
---

# Architecture

ShortUrl 採 Clean Architecture 四層 + 邊緣 Gateway 雙層 + 前端 Next.js 14 (`web/`) 架構，整合 OpenTelemetry 觀測管線（P2）+ P3 資安強化 9+1 項。

## P3 / P4 後 Pipeline 順序

```
[Browser] ──▶ [Next.js 14 (web/)]
                  │ fetch /api/* (Authorization: Bearer when signed-in)
                  ▼
              [CF Workers gateway] (JWT verify / 30s/1 in-isolate / X-Gateway-Secret 注入)
                  ▼
              [.NET 9 Origin] (Azure Container Apps, ingress allowInsecure:false)
                  │  UseForwardedHeaders → SerilogRequestLogging → GlobalException →
                  │  RequestBodySizeLimit (4KB) → SecurityHeaders (HSTS/X-Frame/CSP) →
                  │  UseCors(Public) → GatewaySecretMiddleware → UseRateLimiter
                  │  (TokenBucket 30s/1, /auth/* + /health/* bypass) → UseHttpsRedirection
                  │  → Authn → Authz → Endpoints
                  ▼
              [Postgres (Neon)] + [Redis (Upstash)] + [Seq (OTLP)]
```

## 系統架構

```mermaid
graph TB
    subgraph Edge["Cloudflare Workers (Gateway, P3)"]
        E1[Hono Router]
        E2[JWT Verify - jose]
        E3[Per-IP Rate Limit]
        E4[Origin Proxy]
    end

    subgraph Origin["Azure Container Apps (Origin)"]
        subgraph Api["ShortUrl.Api"]
            A1[Minimal API Endpoints]
            A2[IEndpoint Auto-Discovery]
            A3[OAuth2 + JWT Bearer]
            A4[Rate-Limit Filter Role-Based]
            A5[AddRateLimiter Global IP Fixed Window]
            A6[ProblemDetails RFC 7807 + traceId]
            A7[Health Checks live/ready]
        end

        subgraph App["ShortUrl.Application"]
            P1[Use Case Services]
            P2[Result Pattern]
            P3[Abstractions / Interfaces]
        end

        subgraph Domain["ShortUrl.Domain"]
            D1[Entities + ValueObjects]
            D2[Pure BCL only]
        end

        subgraph Infra["ShortUrl.Infrastructure"]
            I1[Dapper + Npgsql]
            I2[DbUp Migrations]
            I3[Hybrid Cache Memory + Redis]
            I4[Channel Click Queue]
            I5[AES-GCM Secret Protector]
            I6[Redis Rate Limiter Lua INCR+EXPIRE]
        end
    end

    subgraph External["External Services"]
        X1[(PostgreSQL)]
        X2[(Redis)]
        X3[Google OAuth2]
        X4[(Seq OTLP)]
    end

    Client[Client] --> Edge
    Edge --> Origin
    Api --> App
    App --> Domain
    Infra --> App
    Infra --> Domain
    Api -.uses.-> Infra
    I1 --> X1
    I3 --> X2
    I6 --> X2
    A3 --> X3
    Api -.OTLP traces+logs.-> X4
    Infra -.Npgsql ActivitySource.-> X4
```

## 依賴方向

- `Api` → `Application` → `Domain`
- `Infrastructure` → `Application` / `Domain`
- `Domain` 純 BCL，零外部 PackageReference

## 兩層 Rate Limit

| 層 | 工具 | Window | 適用 |
|---|---|---|---|
| **Global IP**（外層） | ASP.NET Core `AddRateLimiter` PartitionedRateLimiter | 60 s / 100 req | 每個 endpoint 都套；擋 abuse |
| **角色化 Per-Feature**（內層） | `RedisCreateShortLinkRateLimiter` (Lua INCR+EXPIRE) | Admin ∞ / PaidUser 5 min / FreeUser 1 h / Anon 1 h | 只套 `POST /api/links`；跨 instance 一致 |

Anonymous 撞兩層；FreeUser/PaidUser/Admin 在角色層走自己 quota。

## 三角色

| Role | UUID | Create Quota |
|---|---|---|
| `admin` | `00000000-0000-0000-0000-000000000001` | 無限（bypass） |
| `free_user` | `...000002` | 1 / hour |
| `paid_user` | `...000003` | 1 / 5 min |

## Cache 策略

`HybridShortLinkCache` 單一實作：L1 = `IMemoryCache`，L2 = Redis（JSON 序列化 `CachedShortLink(Id, OriginalUrl)`）。Redis 失敗自動 cooldown 30 秒，降級為 memory-only。

## Observability 管線（P2）

```mermaid
graph LR
    subgraph App
        S[ASP.NET Core] -->|ActivitySource| OT[OpenTelemetry SDK]
        H[HttpClient] -->|ActivitySource| OT
        N[Npgsql] -->|ActivitySource| OT
        L[Serilog Logger] -->|Sink| OL[Serilog.Sinks.OpenTelemetry]
    end
    OT -->|OTLP HTTP traces| Seq[(Seq)]
    OL -->|OTLP HTTP logs| Seq
```

所有 unhandled exception → `GlobalExceptionMiddleware` → RFC 7807 ProblemDetails 含 `traceId`（Activity.Current.Id）。Seq 內可用 traceId 串連 log+trace。

## Health Checks

| Path | Tags | 內容 |
|---|---|---|
| `/health` | (all) | 全部 + `entries` 細節 |
| `/health/live` | none | 純存活，無依賴 |
| `/health/ready` | `ready` | Postgres + Redis 連線檢查 |

JSON response 含每個 check 的 `status` / `duration` / `description` / `tags`。
