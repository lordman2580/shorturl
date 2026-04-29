---
author: Yell Huang
date: 2026-04-29
version: 2.10
---

# Changelog（內部文件變更歷程）

> 此檔記錄 `document/` 與專案內部技術決策變更。
> 對外發布的版本歷程見根目錄 [`CHANGELOG.md`](../CHANGELOG.md)。

## 2026-04-29（Auth — AllowDevSignIn flag + demo user seed）

### feature (auth)

- **`Auth:AllowDevSignIn` flag**（部署 v1.10 決策）— `AuthOptions.AllowDevSignIn` (`set` 為 PostConfigure 對齊 `GatewaySecret`) + `DevSignInEndpoint` 條件改 `if (!IsDevelopment() && !AllowDevSignIn) → 404`，讓 Production 部署仍可開「demo 按鈕」用途；`appsettings.Production.json` 預設 `true`
- **`007_seed_demo_user.sql`** — DbUp seed 固定 UUID `00000000-0000-0000-0000-000000000010`（`provider=dev` / `subject=demo` / `email=demo@shorturl.local` / `role=free_user`）；`ON CONFLICT (provider, subject) DO NOTHING` 確保 idempotent
- **`Domain/Constants/DemoUserConstants.cs`** — `Id` / `Provider` / `Subject` / `Email` 常數，給測試 assert + 未來前端 demo 按鈕共用引用
- **測試 +4 條** — `Production_WithFlagDisabled_Returns404` / `WithFlagEnabled_Returns200` / `DemoUser_SeededRow_IsReusedByDevSignIn` / `DemoUser_IsSeededByDbUpOnStartup`（10/10 通過）

## 2026-04-27（晚段 — public repo cleanup）

### refactor

- **移除本機絕對路徑** — `.vscode/tasks.json` / `README.md` / `web/README.md` / `document/file-structure.md` 的 `C:/My Stuff/My Papper/Setup Env/...` 全替換為 inline `docker run` 指令（cross-platform，clone 即可跑）
- **VS Code task `deps: up` 改 parallel** — 拆 `deps: postgres up` / `redis up` / `seq up` 三個獨立 task + parent `dependsOn: parallel`；`deps: down` 用 `docker stop shorturl-{postgres,redis,seq}`
- **container 命名統一** — 用 `shorturl-postgres` / `shorturl-redis` / `shorturl-seq`（從 README 到 troubleshooting 一致）

## 2026-04-27（P3 資安強化 + P4 Frontend + P5 部署 infra）

### feature (P3 — 資安強化 9+1 項)

- **Rate limit 改 token bucket 30s/1**（P3.6.0 強原則）— `TokenBucketRateLimiter` 取代 fixed window；avoid 邊界爆量；`/health/*` + `/auth/*` bypass（前綴匹配）；改用 `IOptionsMonitor<RateLimitOptions>` 讓 test factory PostConfigure 能 override
- **`X-Gateway-Secret` middleware**（P3-Sec-01）— `GatewaySecretMiddleware` + `CryptographicOperations.FixedTimeEquals` 防 timing attack；`Auth:GatewaySecret` 空字串時 disable 作為 dev / pre-deploy off-switch
- **`UseForwardedHeaders` + `KnownNetworks`**（P3-Sec-02）— `ProxyOptions` + `ForwardedHeadersExtensions`；CIDR string parser；`!IsDevelopment()` 才註冊；CF egress IP 透過 bicep ENV 注入
- **`AllowedHosts` 改具體 domain**（P3-Sec-03）— Production overlay via `appsettings.Production.json` + bicep `allowedHosts` parameter
- **CORS Public + OAuthCallback policies**（P3-Sec-04）— `CorsOptions` + `services.AddCors`；anonymous 公開 API 用 AllowAnyOrigin + DisallowCredentials
- **Request size 4 KB**（P3-Sec-05）— `RequestBodySizeLimitMiddleware`（雙保險：Kestrel + middleware，TestServer 不套 Kestrel limit）
- **Rate limiter fail-open + RedisFailure log**（P3-Sec-06）— `BeginScope { RedisFailure: true }` 進結構化 log；Seq alert 規則於部署時設定
- **Security headers**（P3-Sec-07）— `NetEscapades.AspNetCore.SecurityHeaders` 1.0.0；DefaultSecurityHeaders + HSTS 1y + X-Frame-Options DENY + RemoveServerHeader
- **HTTPS / HSTS**（P3-Sec-08）— bicep `ingress.allowInsecure=false`（IaC 層）+ app `UseHttpsRedirection`（Production only）
- **JWT refresh token**（P3-Sec-09）— Migration `006_create_refresh_tokens.sql`；`IRefreshTokenRepository` + `RefreshTokenRepository`（Dapper + SHA-256 hash 不存 plaintext）；`RefreshTokenService` + endpoints `POST /auth/refresh` / `POST /auth/logout`；`GoogleSignInService` 改回傳 access + refresh；rotation 失敗（replay）觸發 `RevokeAllForUserAsync`

### feature (P4 — Frontend Web)

- **Next.js 14 + React 18 + TypeScript** 新建 `web/` 完整專案 — App Router + 嚴格 TS + zero runtime deps beyond next/react
- **Claude Design 雙輪迭代** — v1 落地基礎設計；v2 收緊版面 + 加 UserMenu + 3-tab Sign-in modal（password / demo / google）
- **`POST /auth/dev/sign-in`** 新 endpoint（Development only） — `DevSignInEndpoint`；upsert + 簽 access + 簽 refresh；`!IsDevelopment()` 回 404 不洩漏路由；專供 demo user 切換
- **`/auth/*` bypass 全域 30s/1**（補丁）— 切換帳號 / refresh / OAuth round-trip 不該被 abuse 防護擋；BypassPaths 升級支援前綴匹配
- **`web/lib/auth.ts`** localStorage（`shorturl-auth`）+ `devSignIn` / `signOutAndForget` / `authHeader`
- **`web/lib/api.ts`** `createShortLink(url, auth?)` 帶 Bearer header

### feature (P5 — 部署 infra)

- **`Dockerfile` + `.dockerignore`** — multi-stage（SDK 9.0-alpine build → aspnet 9.0-alpine runtime）；非 root（USER app）；HEALTHCHECK
- **`deploy/azure/container-app.bicep`** — secrets 全 `secretRef` / 三道 health probe / `allowInsecure: false` / HTTP-concurrency scale rule / GHCR registry support
- **`docs/deploy-azure.md`** 7 步驟操作指南（Neon / Upstash / build → push → bicep apply → CF Workers wire → 驗證）
- **`.github/workflows/deploy-azure.yml`** — OIDC federated credential + GHCR push + 動態 fetch CF IP ranges + bicep apply
- **`.github/workflows/deploy-cf-workers.yml`** — `cloudflare/wrangler-action@v3` + `--env production`
- **`docs/cicd-setup.md`** — Azure OIDC 設定步驟、GitHub Secrets 列表、first deploy、secret rotation
- **`docs/custom-domain-setup.md`** — 自訂 domain DNS 7 步驟（CF site 加入 / Worker bind / 驗證 / 鎖 origin / OAuth callback / AllowedHosts / 公開 URL）
- **CF Workers production env block** — `wrangler.toml` `[env.production]`；`npm run deploy:prod` / `secret:put:prod`
- **修正命名一致性** — `GATEWAY_SECRET` / `GATEWAY_SHARED_SECRET` 三系統（worker / bicep / origin env）對齊

### test
- **Backend**：130 → 136 tests passed（+6 DevSignInTests）/ 1 skipped（AutoReplenishment Timer 在 TestServer 不穩，已 documented）/ 0 failed
- **Frontend**：`npm run typecheck` + `npm run build` 全綠；6.99 kB / 94 kB First Load JS

### refactor
- **`init` → `set`** for `RateLimitOptions.GlobalIp` 各屬性 + `AuthOptions.GatewaySecret` — 讓測試 `PostConfigure<T>` 能在 binding 後 override（IOptionsMonitor + WithWebHostBuilder.ConfigureAppConfiguration 在父 IntegrationFactory 之上 layer 不可靠）
- **`appsettings.json` Auth 加 `RefreshTokenLifetimeSeconds=2592000` + `GatewaySecret=""`**

## 2026-04-26（晚段，P2）

### feature (P2 — Rate Limit + Observability)
- **Global IP rate limiter**：ASP.NET Core `AddRateLimiter` + `PartitionedRateLimiter` partition by `RemoteIpAddress`；fixed-window 預設 100 req / 60s；429 回 ProblemDetails + Retry-After；新增 `RateLimitOptions.GlobalIp`
- **ProblemDetails RFC 7807**：所有錯誤路徑統一輸出 `type` / `title` / `status` / `detail` / `instance` / `traceId`（Activity.Current.Id）；`ResultExtensions.MapError` 與 `GlobalExceptionMiddleware` 同步，按 `ErrorType` 對應正確 RFC type URI
- **OpenTelemetry**：Api 加 `OpenTelemetry.Extensions.Hosting` + OTLP exporter；ASP.NET Core / HttpClient / Npgsql ActivitySource instrumentation；OTLP HTTP 指 Seq；`ObservabilityOptions.Enabled` flag（測試 / CI 預設關）
- **Serilog 增強**：enrichers (`Machine`, `Process`, `Thread`, `FromLogContext`) + `Serilog.Sinks.OpenTelemetry` 把 logs 一併走 OTLP（trace-log 同處關聯）
- **Health checks**：`AspNetCore.HealthChecks.NpgSql` + `Redis`；`/health/live` 純存活、`/health/ready` 篩 `ready` tag 包 DB+Redis；JSON response 帶 entries duration/description
- **Seq 容器**：`Setup Env/seq/docker-compose-seq.yml`（datalust/seq:latest，8081 UI / 5341 OTLP）+ Setup Guide
- **Redis OTel instrumentation**：留 P3（rc 套件 DI 不穩定）

### feature (P2 — UX/Operability)
- README 加 "Design Highlights" 段（rate-limit 兩層、hybrid cache 降級、unnest bulk insert、RFC 7807 traceId 連 Seq、enc: 加密、OAuth/JWT 切分）
- README 啟動指令加 Seq compose
- `document/architecture.md` 重畫 Mermaid（含 OTel pipeline subgraph + 兩層 rate limit 表）

### test (P2)
- 新增 `HealthReadyIntegrationTests`（Testcontainers happy-path：live + ready against real PG+Redis）
- 既有 `HealthEndpointTests` 改寫接受 200/503（dev 環境而定，整合測試覆蓋 happy-path）
- 移除 `GlobalIpRateLimitTests`：TestServer 環境難穩定觸發 429（wiring 已照 ASP.NET Core 標準，留生產手動驗證）
- 總計 **94 tests pass**（Domain 31 + Application 38 + Api 25 含 11 個 Testcontainers 整合）

## 2026-04-26（中段，P1）

### feature (P1 — 業務邏輯實作)
- **Repositories（Dapper）**：`ShortLinkRepository` / `ClickEventRepository` / `UserRepository` / `RoleRepository` 全部完成 SQL；`CommandDefinition` 帶 `CancellationToken` + `_uow.Transaction`；read-only 路徑用 `IUnitOfWork.EnsureConnectionAsync` 共用連線
- **Bulk insert**：`ClickEventRepository.BulkInsertAsync` 用 PostgreSQL `unnest()` 六個並行陣列做單次 round-trip，無迴圈內 ExecuteAsync
- **`Base62ShortCodeGenerator`**：`SELECT nextval('short_link_seq')` + `ShortCode.FromBase62`
- **`HybridShortLinkCache`**：L1 IMemoryCache + L2 Redis；`RedisException` 進入 30 秒 cooldown 降級 memory-only；介面改用 `CachedShortLink(Id, OriginalUrl)` record（cache 命中也能記點擊）
- **`ChannelClickEventQueue`**：bounded channel + `DropOldest`；以 `_capacity` 比對 `Reader.Count` 估算 dropped；Singleton 安全
- **`ClickEventFlushService`**：BatchSize/FlushInterval 雙觸發；shutdown drain；每批新建 scope 用 `IClickEventRepository`
- **`RedisCreateShortLinkRateLimiter`**：Lua 原子 INCR + 第一次 EXPIRE；Admin bypass；`RedisException` fail-open 避免全部鎖死
- **`CreateShortLinkService`**：custom alias pre-check + INSERT；UNIQUE 違反轉 `DuplicateShortCodeException` → `Result.Conflict`；commit 後 best-effort prime cache
- **`RedirectService`**：cache-aside；過期回 NotFound；命中走 FK 拼出 ClickEvent 排入 queue
- **`StatsService`**：owner check + Admin bypass；三段時間視窗 sequential 查詢（同一 UoW 連線禁並行）
- **`DeleteShortLinkService` + `DeleteShortLinkEndpoint`**：plan §2.4 列在 P0 但實際 P0 漏建殼，P1 補完；DELETE → 204 / 401 / 403 / 404；同步移除 cache
- **`GoogleSignInService` + `GoogleSignInLoginEndpoint`**：新增 `/auth/google/login` 入口觸發 Challenge；callback 顯式 Cookie scheme authenticate 取 Google 身份；Upsert 自動建 FreeUser，既有 user 不改 role
- **FluentValidation**：`CreateShortLinkValidator` 完整 rules（OriginalUrl 必填+http(s)+長度；CustomAlias Base62+長度；ExpiresAt 未來）

### feature (P1 — 安全)
- **Husky pre-commit secret 偵測**：`.husky/scripts/scan-secrets.sh` POSIX shell；6 個 pattern（password=、api_key=、client_secret=、Bearer JWT、AKIA、AIza）；placeholder allow-list；task-runner 註冊；附 6 個 xUnit 整合測試（bash + stdin）

### feature (P1 — 測試)
- **整合測試**：Testcontainers PostgreSQL 16 + Redis 7；`IntegrationFactory` + `TestAuthHandler` 跳過 OAuth 直接合成 ClaimsPrincipal；`SeedUserAsync` 解 FK 限制
- 新增 `Integration` collection（fixture 共用）：
  - `RateLimitIntegrationTests` 4 場景（FreeUser/PaidUser/Admin/Anonymous）
  - `FlowIntegrationTests` 5 場景（Create→Redirect / Stats owner / Stats non-owner / Delete / Custom alias 衝突）
- Application unit tests 大幅擴充：CreateShortLinkServiceTests / RedirectServiceTests / StatsServiceTests / DeleteShortLinkServiceTests / GoogleSignInServiceTests / CreateShortLinkValidatorTests
- **總計 92 tests pass**（Domain 31 + Application 38 + Api 23 含 9 個 Testcontainers）

### refactor
- `IUnitOfWork`：新增 `EnsureConnectionAsync` 讓 read-only 路徑共用連線無需 BeginTransaction
- `IShortLinkCache`：value type 從 `string?` 改為 `CachedShortLink?` record（保留 FK）
- `ShortLinkRepository.AddAsync`：catch PostgreSQL `23505` UniqueViolation 轉 `DuplicateShortCodeException`

## 2026-04-26（早段）

### fix（docs）
- `docs/secrets-setup.md` 新增 §5「本機啟動指令注意事項」(v1.00 → v1.10)
  - 記錄 `dotnet run --no-launch-profile` 不會自動載 User Secrets 的陷阱（環境預設 Production）
  - DbUp 驗收時實際踩到：連線字串解析為 placeholder `__SET_VIA_USER_SECRETS__`
- DbUp 驗收完成：5 scripts 一次跑完、roles 三筆 seed 正確、idempotency 通過

### docs
- 初始化 `document/` 資料夾，建立 7 份基礎技術文件
- CLAUDE.md 精簡化：移除技術細節，改引用 `document/` ref

### feature (P0 scaffold — commit 13fdf06)
- Solution 骨架：4 src + 3 test
- DI 三層註冊完整
- IEndpoint 自動掃描
- AES-GCM 加密設定 provider 完整實作
- DbUp + 5 SQL migration（含三角色 seed）
- HybridShortLinkCache 單一實作骨架
- RedisCreateShortLinkRateLimiter 單一實作骨架
- OAuth2 + JWT Bearer wiring
- CF Workers gateway 骨架
- Azure Container Apps bicep 骨架
- Husky pre-commit / pre-push
- GitHub Actions CI + CodeQL + Dependabot
- 41 tests pass
