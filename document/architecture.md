---
author: Yell Huang
date: 2026-04-26
version: 1.00
---

# Architecture

ShortUrl 採 Clean Architecture 四層 + 邊緣 Gateway 雙層架構。

## 系統架構

```mermaid
graph TB
    subgraph Edge["Cloudflare Workers (Gateway)"]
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
            A4[Rate-Limit Filter]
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
            I3[Hybrid Cache - Memory + Redis]
            I4[Channel Click Queue]
            I5[AES-GCM Secret Protector]
            I6[Redis Rate Limiter]
        end
    end

    subgraph External["External Services"]
        X1[(PostgreSQL)]
        X2[(Redis)]
        X3[Google OAuth2]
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
```

## 依賴方向

- `Api` → `Application` → `Domain`
- `Infrastructure` → `Application` / `Domain`
- `Domain` 純 BCL，零外部 PackageReference

## 三角色 + Rate Limit

| Role | UUID | Quota |
|---|---|---|
| `admin` | `00000000-0000-0000-0000-000000000001` | 無限 |
| `free_user` | `...000002` | 1 / hour |
| `paid_user` | `...000003` | 1 / 5 min |

Rate limit state 走 Redis（Lua INCR + EXPIRE），跨 instance 一致。

## Cache 策略

`HybridShortLinkCache` 單一實作：L1 = `IMemoryCache`，L2 = Redis。Redis 失敗自動 cooldown 30 秒，降級為 memory-only。
