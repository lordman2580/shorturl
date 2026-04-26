---
author: Yell Huang
date: 2026-04-26
version: 1.00
---

# Diagrams

E2E 流程圖（Mermaid）。所有業務動作都從 Edge gateway 進入。

## 1. 建立短網址（POST /api/links）

```mermaid
flowchart TB
    A[Client] --> B[CF Workers Gateway]
    B --> C{JWT verify}
    C -->|invalid / missing| D[Anonymous - OwnerId = null]
    C -->|valid| E[Authenticated - UserId + Role]
    D --> F[Proxy to Origin]
    E --> F
    F --> G[POST /api/links]
    G --> H[ValidationFilter - FluentValidation]
    H -->|invalid| I[400]
    H -->|valid| J[CreateLinkRateLimitFilter]
    J --> K{Role bucket}
    K -->|Admin| L[bypass]
    K -->|FreeUser 1/hr| M[Redis INCR check]
    K -->|PaidUser 1/5min| M
    K -->|Anonymous| M
    M -->|over limit| N[429 - Retry-After]
    L --> O[CreateShortLinkService]
    M -->|allowed| O
    O --> P[OriginalUrl.Create - validate]
    P --> Q[UoW.Begin]
    Q --> R[ShortCodeGenerator: nextval + Base62]
    R --> S[ShortLinkRepository.AddAsync]
    S --> T{unique conflict?}
    T -->|yes - custom alias| U[409]
    T -->|no| V[UoW.Commit]
    V --> W[ShortLinkCache.Set L1+L2]
    W --> X[201 Created]
```

## 2. 重導熱路徑（GET /{code}）

```mermaid
flowchart TB
    A[Client] --> B[CF Workers Gateway]
    B --> C[Proxy to Origin]
    C --> D[GET /code]
    D --> E[RedirectService.ResolveAsync]
    E --> F{L1 IMemoryCache hit?}
    F -->|yes| G[Return URL]
    F -->|no| H{Redis usable?}
    H -->|cooldown / disabled| I[Skip L2]
    H -->|connected| J[Redis GET]
    J -->|hit| K[Write back L1]
    K --> G
    J -->|miss| L[ShortLinkRepository.GetByCode]
    I --> L
    L -->|null| M[404]
    L -->|found| N[Cache.Set both layers]
    N --> G
    G --> O[ClickEventQueue.TryEnqueue - fire-and-forget]
    O --> P[302 Redirect]
```

## 3. OAuth2 登入

```mermaid
flowchart TB
    A[Browser] --> B[GET /auth/google/login]
    B --> C[302 to Google consent]
    C --> D[User consents]
    D --> E[Google -> /signin-google]
    E --> F[ASP.NET Core Google handler]
    F --> G[Cookie sign-in temporary]
    G --> H[GET /auth/google/callback]
    H --> I[GoogleSignInService.HandleAsync]
    I --> J[UserRepository.UpsertAsync<br/>provider=google, defaultRole=FreeUser]
    J --> K{New user?}
    K -->|yes| L[INSERT users with role_id = free_user]
    K -->|no| M[Keep existing role - no downgrade]
    L --> N[users.id]
    M --> N
    N --> O[JwtTokenGenerator.Generate]
    O --> P[Sign HS256 JWT - sub, role, email, iss, aud, exp 1h]
    P --> Q[Return - accessToken, expiresAt, role]
```

## 4. 點擊事件批次落地（BackgroundService）

```mermaid
flowchart TB
    A[ClickEventFlushService] --> B[await foreach IClickEventQueue.ReadAllAsync]
    B --> C[buffer.Add]
    C --> D{batch full or interval elapsed?}
    D -->|no| B
    D -->|yes| E[ClickEventRepository.BulkInsertAsync<br/>unnest array INSERT]
    E -->|success| F[buffer.Clear]
    E -->|failure| G[log + retry with backoff]
    F --> B
    G --> B
```

## 5. 環境部署矩陣

```mermaid
graph TB
    subgraph Dev[Local Dev]
        D1[dotnet run]
        D2[Setup Env/postgres]
        D3[Setup Env/redis]
    end

    subgraph Cloud[Cloud Free Tier]
        C1[CF Workers - 100k req/day]
        C2[Azure Container Apps - 180k vCPU-s/mo]
        C3[Neon Postgres - free]
        C4[Upstash Redis - free]
    end

    Browser1[Local Browser] --> D1
    D1 --> D2
    D1 --> D3

    Browser2[Public Browser] --> C1
    C1 --> C2
    C2 --> C3
    C2 --> C4
```
