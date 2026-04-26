---
author: Yell Huang
date: 2026-04-26
version: 1.00
---

# Code Listing

P0 階段所有程式檔案及其職責。**業務邏輯方法目前 throw `NotImplementedException("P1")`**；P1 才填實作。

## Domain

| 檔案 | 職責 |
|---|---|
| `Entities/ShortLink.cs` | 短網址主資料：Code / OriginalUrl / OwnerId / IsCustom / ExpiresAt |
| `Entities/ClickEvent.cs` | 點擊事件：ShortLinkId / OccurredAt / Ip / UserAgent |
| `Entities/User.cs` | OAuth 使用者：Provider / Subject / Email / RoleId |
| `Entities/Role.cs` | 角色：Id / Name / DisplayName |
| `ValueObjects/ShortCode.cs` | Base62 編碼短碼，含格式驗證與 `FromBase62(long)` 編碼 |
| `ValueObjects/OriginalUrl.cs` | URL：scheme + 長度驗證 |
| `Enums/UserRole.cs` | Admin = 1 / FreeUser = 2 / PaidUser = 3 |
| `Constants/RoleConstants.cs` | 三角色固定 UUID + name ↔ enum 對應 helper |
| `Errors/DomainErrors.cs` | 集中 domain error code 字串 |

## Application

| 檔案 | 職責 |
|---|---|
| `Common/Result.cs` | `Result` / `Result<T>` value type with implicit conversion |
| `Common/Error.cs` | `Error(Code, Message, Type)` + factory methods |
| `Abstractions/Persistence/IDbConnectionFactory.cs` | 建 open Npgsql connection |
| `Abstractions/Persistence/IUnitOfWork.cs` | 包 connection + transaction |
| `Abstractions/Persistence/IShortLinkRepository.cs` | Get/Add/Delete/CountByOwner |
| `Abstractions/Persistence/IClickEventRepository.cs` | BulkInsert / CountByShortLink |
| `Abstractions/Persistence/IUserRepository.cs` | OAuth upsert |
| `Abstractions/Persistence/IRoleRepository.cs` | GetById / GetByName |
| `Abstractions/Caching/IShortLinkCache.cs` | Get/Set/Remove（hybrid 單一實作） |
| `Abstractions/Messaging/IClickEventQueue.cs` | TryEnqueue / ReadAllAsync / DroppedCount |
| `Abstractions/RateLimiting/ICreateShortLinkRateLimiter.cs` | CheckAndConsumeAsync 按角色限速 |
| `Abstractions/Security/ICurrentUserContext.cs` | 從 JWT 取 UserId / Role |
| `Abstractions/Security/IJwtTokenGenerator.cs` | Generate(userId, email, role) |
| `Abstractions/Security/ISecretProtector.cs` | AES-GCM Protect / Unprotect |
| `Abstractions/ShortCodeGenerator/IShortCodeGenerator.cs` | Generate(uow, ct) → ShortCode |
| `Abstractions/Time/IDateTimeProvider.cs` | UtcNow（可注入測試） |
| `ShortLinks/Create/{Command,Result,Validator,IService,Service}.cs` | POST /api/links use case |
| `ShortLinks/Redirect/{IService,Service}.cs` | GET /{code} use case |
| `ShortLinks/Stats/{IService,Service}.cs` | GET /api/links/{code}/stats use case |
| `Users/SignIn/{Command,Result,IService,Service}.cs` | OAuth callback handler |
| `DependencyInjection/ApplicationServiceCollectionExtensions.cs` | `AddApplication()` 註冊所有 service + FluentValidation |

## Infrastructure

| 檔案 | 職責 |
|---|---|
| `Persistence/NpgsqlDbConnectionFactory.cs` | 建 Npgsql open connection |
| `Persistence/DapperUnitOfWork.cs` | UoW 實作（lazy connection + tx） |
| `Persistence/Repositories/{ShortLink,ClickEvent,User,Role}Repository.cs` | Dapper SQL repository（P0 NIE） |
| `Persistence/Migrations/DbUpRunner.cs` | 啟動執行 migration（embedded SQL scripts） |
| `Persistence/Migrations/Scripts/001_create_roles.sql` | roles 表 + 三角色 seed |
| `Persistence/Migrations/Scripts/002_create_users.sql` | users 表 + role_id FK |
| `Persistence/Migrations/Scripts/003_create_short_links.sql` | short_links 表 + 索引 |
| `Persistence/Migrations/Scripts/004_create_click_events.sql` | click_events 表 + 索引 |
| `Persistence/Migrations/Scripts/005_create_short_link_seq.sql` | Base62 短碼用 sequence |
| `Caching/HybridShortLinkCache.cs` | **單一**實作 L1 + L2 hybrid（IMemoryCache + Redis） |
| `Caching/CacheKeys.cs` | Cache key formatter |
| `BackgroundJobs/ChannelClickEventQueue.cs` | bounded `Channel<ClickEvent>` |
| `BackgroundJobs/ClickEventFlushService.cs` | BackgroundService 批次 flush |
| `RateLimiting/RedisCreateShortLinkRateLimiter.cs` | Redis Lua INCR + EXPIRE，跨 instance 一致 |
| `ShortCodeGeneration/Base62ShortCodeGenerator.cs` | nextval('short_link_seq') + Base62 |
| `Security/AesSecretProtector.cs` | **完整實作** AES-GCM 對稱加密 |
| `Security/EncryptedConfigurationProvider.cs` | **完整實作** 攔截 `enc:` 值解密 |
| `Security/EncryptedConfigurationSource.cs` | ConfigurationBuilder 擴充方法 |
| `Security/SecretsStartupValidator.cs` | **完整實作** 啟動時偵測 placeholder 殘留 |
| `Security/JwtTokenGenerator.cs` | **完整實作** HS256 簽 JWT |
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
| `Endpoints/Auth/GoogleSignInCallbackEndpoint.cs` | `/auth/google/callback` |
| `Endpoints/Auth/MeEndpoint.cs` | `/auth/me` 回當前 user info |
| `Filters/ValidationFilter.cs` | FluentValidation IEndpointFilter |
| `Filters/CreateLinkRateLimitFilter.cs` | 角色化 rate limit filter |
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

## Tests

| 檔案 | 職責 |
|---|---|
| `tests/ShortUrl.Domain.Tests/ValueObjects/ShortCodeTests.cs` | Base62 + 格式驗證 |
| `tests/ShortUrl.Domain.Tests/ValueObjects/OriginalUrlTests.cs` | scheme + 長度 |
| `tests/ShortUrl.Domain.Tests/Constants/RoleConstantsTests.cs` | 固定 UUID + name 對應 |
| `tests/ShortUrl.Application.Tests/Common/ResultTests.cs` | Result/Error pattern |
| `tests/ShortUrl.Api.Tests/Infrastructure/TestWebApplicationFactory.cs` | 替換網路依賴為 NSubstitute |
| `tests/ShortUrl.Api.Tests/HealthEndpointTests.cs` | `/health*` smoke |
| `tests/ShortUrl.Api.Tests/StubEndpointsTests.cs` | 501 / 401 stub 行為 |
