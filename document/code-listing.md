---
author: Yell Huang
date: 2026-04-29
version: 1.20
---

# Code Listing

P1 完成後所有程式檔案及其職責（2026-04-29 更新：Auth AllowDevSignIn flag + demo user seed）。

## Domain

| 檔案 | 職責 |
|---|---|
| `Entities/ShortLink.cs` | 短網址主資料：Code / OriginalUrl / OwnerId / IsCustom / ExpiresAt |
| `Entities/ClickEvent.cs` | 點擊事件：ShortLinkId / OccurredAt / Ip / UserAgent / Referer |
| `Entities/User.cs` | OAuth 使用者：Provider / Subject / Email / RoleId |
| `Entities/Role.cs` | 角色：Id / Name / DisplayName |
| `ValueObjects/ShortCode.cs` | Base62 編碼短碼，含格式驗證與 `FromBase62(long)` 編碼 |
| `ValueObjects/OriginalUrl.cs` | URL：scheme + 長度驗證 |
| `Enums/UserRole.cs` | Admin = 1 / FreeUser = 2 / PaidUser = 3 |
| `Constants/RoleConstants.cs` | 三角色固定 UUID + name ↔ enum 對應 helper |
| `Constants/DemoUserConstants.cs` | Demo user 固定 UUID + provider/subject/email 常數（對齊 DbUp `007_seed_demo_user.sql`） |
| `Errors/DomainErrors.cs` | 集中 domain error code 字串 |

## Application

| 檔案 | 職責 |
|---|---|
| `Common/Result.cs` | `Result` / `Result<T>` value type with implicit conversion |
| `Common/Error.cs` | `Error(Code, Message, Type)` + factory methods |
| `Common/DuplicateShortCodeException.cs` | repository 攔 PG `23505` 後丟出，service 捕捉轉 `Result.Conflict` |
| `Abstractions/Persistence/IDbConnectionFactory.cs` | 建 open Npgsql connection |
| `Abstractions/Persistence/IUnitOfWork.cs` | 包 connection + transaction，新增 `EnsureConnectionAsync` |
| `Abstractions/Persistence/IShortLinkRepository.cs` | Get/Add/Delete/CountByOwner |
| `Abstractions/Persistence/IClickEventRepository.cs` | BulkInsert / CountByShortLink |
| `Abstractions/Persistence/IUserRepository.cs` | OAuth upsert + GetById |
| `Abstractions/Persistence/IRoleRepository.cs` | GetById / GetByName |
| `Abstractions/Caching/IShortLinkCache.cs` | Get/Set/Remove，value 用 `CachedShortLink(Id, OriginalUrl)` record |
| `Abstractions/Messaging/IClickEventQueue.cs` | TryEnqueue / ReadAllAsync / DroppedCount |
| `Abstractions/RateLimiting/ICreateShortLinkRateLimiter.cs` | CheckAndConsumeAsync 按角色限速 |
| `Abstractions/Security/ICurrentUserContext.cs` | 從 JWT 取 UserId / Role / Email |
| `Abstractions/Security/IJwtTokenGenerator.cs` | Generate(userId, email, role) → JwtTokenResult |
| `Abstractions/Security/ISecretProtector.cs` | AES-GCM Protect / Unprotect |
| `Abstractions/ShortCodeGenerator/IShortCodeGenerator.cs` | Generate(uow, ct) → ShortCode |
| `Abstractions/Time/IDateTimeProvider.cs` | UtcNow（可注入測試） |
| `ShortLinks/Create/{Command,Result,Validator,IService,Service}.cs` | POST /api/links use case：Domain VO 驗證 + UoW tx + cache prime；FluentValidation rules |
| `ShortLinks/Redirect/{IService,Service}.cs` | GET /{code} use case：cache-aside + click 排隊；過期 NotFound |
| `ShortLinks/Stats/{IService,Service}.cs` | owner check + Admin bypass + 三段時間窗 sequential 查詢 |
| `ShortLinks/Delete/{IService,Service}.cs` | DELETE 流程：owner / Admin → DELETE → invalidate cache |
| `Users/SignIn/{Command,Result,IService,Service}.cs` | OAuth callback：UserRepository.UpsertAsync + JwtTokenGenerator |
| `DependencyInjection/ApplicationServiceCollectionExtensions.cs` | `AddApplication()` 註冊所有 service + FluentValidation |

## Infrastructure

| 檔案 | 職責 |
|---|---|
| `Persistence/NpgsqlDbConnectionFactory.cs` | 建 Npgsql open connection |
| `Persistence/DapperUnitOfWork.cs` | UoW 實作（lazy connection + tx + EnsureConnectionAsync） |
| `Persistence/Repositories/ShortLinkRepository.cs` | Dapper SQL；INSERT catch `23505` → `DuplicateShortCodeException` |
| `Persistence/Repositories/ClickEventRepository.cs` | Bulk insert via PostgreSQL `unnest()` 六並行陣列單次 round-trip |
| `Persistence/Repositories/UserRepository.cs` | `INSERT ... ON CONFLICT DO UPDATE`，既有 user 不改 role |
| `Persistence/Repositories/RoleRepository.cs` | GetById / GetByName |
| `Persistence/Migrations/DbUpRunner.cs` | 啟動執行 migration（embedded SQL scripts） |
| `Persistence/Migrations/Scripts/001~007_*.sql` | 7 個 schema/seed script（001 roles seed / 002 users / 003 short_links / 004 click_events / 005 sequence / 006 refresh_tokens / 007 demo user seed） |
| `Caching/HybridShortLinkCache.cs` | **單一**實作 L1 (IMemoryCache) + L2 (Redis JSON)；30s cooldown 降級 |
| `Caching/CacheKeys.cs` | Cache key formatter |
| `BackgroundJobs/ChannelClickEventQueue.cs` | bounded `Channel<ClickEvent>` + DropOldest + dropped 計數 |
| `BackgroundJobs/ClickEventFlushService.cs` | BackgroundService：BatchSize/FlushInterval 雙觸發 + shutdown drain |
| `RateLimiting/RedisCreateShortLinkRateLimiter.cs` | Lua atomic INCR+EXPIRE；Admin bypass；fail-open on Redis outage |
| `ShortCodeGeneration/Base62ShortCodeGenerator.cs` | `SELECT nextval('short_link_seq')` + Base62 |
| `Security/AesSecretProtector.cs` | AES-GCM 對稱加密 |
| `Security/EncryptedConfigurationProvider.cs` | 攔截 `enc:` 值解密 |
| `Security/EncryptedConfigurationSource.cs` | ConfigurationBuilder 擴充方法 |
| `Security/SecretsStartupValidator.cs` | 啟動時偵測 placeholder 殘留 |
| `Security/JwtTokenGenerator.cs` | HS256 簽 JWT（sub/role/email claims） |
| `Time/SystemDateTimeProvider.cs` | `DateTimeOffset.UtcNow` |
| `Options/{Database,Redis,Cache,ClickFlush,Secrets,Auth,RateLimit}Options.cs` | 7 個 IOptions（含 DataAnnotations 驗證） |
| `DependencyInjection/InfrastructureServiceCollectionExtensions.cs` | `AddInfrastructure(config)` 註冊全部 |

## Api

| 檔案 | 職責 |
|---|---|
| `Endpoints/IEndpoint.cs` | endpoint 介面（`MapEndpoint(IEndpointRouteBuilder)`） |
| `Endpoints/EndpointExtensions.cs` | 自動掃描 + `MapEndpoints()` |
| `Endpoints/ResultExtensions.cs` | `Result<T>` → `IResult` / `ProblemDetails` 映射 |
| `Endpoints/Health/HealthEndpoint.cs` | `/health` `/health/live` `/health/ready` |
| `Endpoints/ShortLinks/CreateShortLinkEndpoint.cs` | `POST /api/links`（驗證 + rate limit filter） |
| `Endpoints/ShortLinks/RedirectEndpoint.cs` | `GET /{code}`（302） |
| `Endpoints/ShortLinks/GetStatsEndpoint.cs` | `GET /api/links/{code}/stats`（須認證） |
| `Endpoints/ShortLinks/DeleteShortLinkEndpoint.cs` | `DELETE /api/links/{code}`（owner / Admin → 204） |
| `Endpoints/Auth/GoogleSignInLoginEndpoint.cs` | `/auth/google/login`：Challenge Google scheme + RedirectUri callback |
| `Endpoints/Auth/GoogleSignInCallbackEndpoint.cs` | `/auth/google/callback`：cookie scheme authenticate → upsert → 簽 JWT |
| `Endpoints/Auth/MeEndpoint.cs` | `/auth/me` 回當前 user info |
| `Filters/ValidationFilter.cs` | FluentValidation IEndpointFilter |
| `Filters/CreateLinkRateLimitFilter.cs` | 角色化 rate limit filter（429 + Retry-After） |
| `Middleware/GlobalExceptionMiddleware.cs` | NIE → 501 / 其他 → 500 ProblemDetails |
| `Authorization/HttpCurrentUserContext.cs` | 從 `HttpContext.User` 取 sub/role/email |
| `Configuration/ConfigurationBuilderExtensions.cs` | `AddEncryptedConfiguration()` |
| `Startup/HostStartupExtensions.cs` | `RunMigrationsAsync()` |
| `DependencyInjection/ApiServiceCollectionExtensions.cs` | `AddApi(config)`：endpoints + auth + policies |
| `Program.cs` | 30 行內：DI 註冊 + middleware + endpoints + run |

## Edge (Cloudflare Workers)

| 檔案 | 職責 |
|---|---|
| `edge/cf-workers-gateway/src/index.ts` | Worker entry：fetch handler |
| `edge/cf-workers-gateway/src/routes.ts` | Hono router + 全域中介層 + proxy |
| `edge/cf-workers-gateway/src/auth.ts` | JWT 驗證（`jose`，HS256） |
| `edge/cf-workers-gateway/src/rate-limit.ts` | per-IP rate limit（P3 完整） |
| `edge/cf-workers-gateway/src/types.ts` | `Env` bindings 型別 |
| `edge/cf-workers-gateway/wrangler.toml` | CF Workers 部署設定 |

## Husky hooks

| 檔案 | 職責 |
|---|---|
| `.husky/pre-commit` | 觸發 Husky.NET pre-commit task group（scan-secrets + dotnet format） |
| `.husky/pre-push` | dotnet build + dotnet test |
| `.husky/task-runner.json` | 三個 task 註冊：scan-secrets / dotnet-format-staged / dotnet-build / dotnet-test |
| `.husky/scripts/scan-secrets.sh` | POSIX shell secret 偵測（password/api_key/client_secret/Bearer JWT/AKIA/AIza） |

## Tests

| 檔案 | 職責 |
|---|---|
| `tests/ShortUrl.Domain.Tests/ValueObjects/ShortCodeTests.cs` | Base62 + 格式驗證 |
| `tests/ShortUrl.Domain.Tests/ValueObjects/OriginalUrlTests.cs` | scheme + 長度 |
| `tests/ShortUrl.Domain.Tests/Constants/RoleConstantsTests.cs` | 固定 UUID + name 對應 |
| `tests/ShortUrl.Application.Tests/Common/ResultTests.cs` | Result/Error pattern |
| `tests/ShortUrl.Application.Tests/ShortLinks/Create/CreateShortLinkValidatorTests.cs` | FluentValidation rules |
| `tests/ShortUrl.Application.Tests/ShortLinks/Create/CreateShortLinkServiceTests.cs` | 4 場景：成功 / alias 衝突 / UNIQUE 違反回滾 / 無效 URL |
| `tests/ShortUrl.Application.Tests/ShortLinks/Redirect/RedirectServiceTests.cs` | 4 場景：cache hit / cache miss DB hit / unknown / expired |
| `tests/ShortUrl.Application.Tests/ShortLinks/Stats/StatsServiceTests.cs` | 4 場景：未登入 / 非擁有者 / Admin bypass / Owner sequential 查詢 |
| `tests/ShortUrl.Application.Tests/ShortLinks/Delete/DeleteShortLinkServiceTests.cs` | 5 場景：anon / owner / Admin / non-owner / unknown |
| `tests/ShortUrl.Application.Tests/Users/SignIn/GoogleSignInServiceTests.cs` | 3 場景：空 subject / 第一次登入 FreeUser / 既有 Admin 保留 role |
| `tests/ShortUrl.Api.Tests/Infrastructure/TestWebApplicationFactory.cs` | 替換網路依賴為 NSubstitute（含 IShortCodeGenerator stub 回固定 code） |
| `tests/ShortUrl.Api.Tests/HealthEndpointTests.cs` | `/health*` smoke |
| `tests/ShortUrl.Api.Tests/StubEndpointsTests.cs` | 5 場景：POST 201 / POST 400 / GET 404 / Stats 401 / Delete 401 |
| `tests/ShortUrl.Api.Tests/HuskySecretScanTests.cs` | 6 場景：clean / 4 種 tainted / placeholder allow-list（透過 bash 啟動真實腳本） |
| `tests/ShortUrl.Api.Tests/Integration/IntegrationFactory.cs` | Testcontainers PG+Redis fixture + TestAuthHandler + SeedUserAsync |
| `tests/ShortUrl.Api.Tests/Integration/IntegrationCollection.cs` | xUnit 集合定義（共用 fixture） |
| `tests/ShortUrl.Api.Tests/Integration/RateLimitIntegrationTests.cs` | 4 場景：FreeUser 429 / PaidUser 429 / Admin 連續 10 次 / Anonymous 429 |
| `tests/ShortUrl.Api.Tests/Integration/FlowIntegrationTests.cs` | 5 場景：建立→重導 / Stats owner / Stats 非擁有者 403 / Delete 後 404 / Custom alias 409 |
