---
author: Yell Huang
date: 2026-04-26
version: 1.20
---

# Changelog（內部文件變更歷程）

> 此檔記錄 `document/` 與專案內部技術決策變更。
> 對外發布的版本歷程見根目錄 [`CHANGELOG.md`](../CHANGELOG.md)。

## 2026-04-26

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
