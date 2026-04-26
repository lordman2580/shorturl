---
author: Yell Huang
date: 2026-04-26
version: 1.00
---

# Coding Standards

專案內所有 PR 必須遵守。違反者由 review 退回。

## 通用

- **C# 13 / Nullable enable / TreatWarningsAsErrors**（`Directory.Build.props` 強制）
- **File-scoped namespace**（`namespace Foo;`）
- **Records** 用於 DTO / value object / immutable 資料
- **`var`** 限右側型別明確時使用
- 命名：`PascalCase`（class/method/property）、`_camelCase`（private field）、`IPascalCase`（interface）
- Magic number / string 提常數或 enum；UUID 一律走 `RoleConstants`

## async / await

- ❌ `.Result` / `.Wait()` / `GetAwaiter().GetResult()`（deadlock 風險）
- ❌ `async void`（事件處理器除外）
- ✅ Library / Framework 內 `ConfigureAwait(false)`；ASP.NET Core 應用層可省略
- ✅ `CancellationToken` 從 controller / handler 傳到底層 I/O
- I/O-bound 用 `Task`；高頻熱路徑 + 常同步完成才用 `ValueTask`
- 串流結果優先 `IAsyncEnumerable<T>`

## Dapper + PostgreSQL（重點 — 違反會直接 prod 500）

- 同一 `IUnitOfWork` / `NpgsqlConnection` **嚴禁** `Task.WhenAll` 並行查詢 → Npgsql 單連線不支援 concurrent command（runtime 拋 `A command is already in progress`）
- Handler 內多查詢一律**依序 await**；真要並行須用不同 connection
- SQL 一律參數化；動態 SQL builder 只拼 fragment，不拼值
- JSONB 欄位 INSERT/UPDATE 用 `@Param::jsonb` 顯式 cast
- 唯讀 query 投影到 record DTO（`QueryAsync<XxxDto>`），不撈 entity
- 批次操作走 `unnest(@arr)` 或 Npgsql `COPY`，**禁止**迴圈內 `ExecuteAsync`
- Repository 從 `IUnitOfWork.Connection` 取連線，不自建

## DI / Lifetime

- Singleton 不能依賴 Scoped / Transient（captive dependency）
- `HttpClient` 走 `IHttpClientFactory`（禁 `new HttpClient()`）
- `IOptions<T>` + `ValidateDataAnnotations().ValidateOnStart()`，不直接注入 `IConfiguration`

| 服務 | Lifetime |
|---|---|
| `IDbConnectionFactory` | Singleton |
| `IUnitOfWork` / Repository | Scoped |
| Application Service | Scoped |
| `IConnectionMultiplexer` | Singleton |
| `IShortLinkCache`（Hybrid） | Singleton |
| `ICreateShortLinkRateLimiter` | Singleton |
| `IClickEventQueue`（Channel） | Singleton |
| `BackgroundService` | Singleton（Hosted） |
| `IShortCodeGenerator` / `IDateTimeProvider` / `ISecretProtector` / `IJwtTokenGenerator` | Singleton |
| `ICurrentUserContext` | Scoped |

## 安全

- Secrets 走 User Secrets（dev）/ ENV / `enc:` provider；**絕不**寫死進 git
- SQL 全部參數化；驗證走 FluentValidation
- 密碼用 `PasswordHasher<T>` / Identity；不自寫雜湊
- CORS / Authorization Policy 在 `AddApi` 明確配置

## API（Minimal API + IEndpoint）

- Endpoint 內最多 **5 行**：取參數 → 呼叫 service → `result.ToHttpResult()`
- 業務邏輯在 Application Service；Endpoint 不做分支判斷（Result 映射除外）
- 新增 endpoint 實作 `IEndpoint` 即可，無需碰 Program.cs
- 業務錯誤走 `Result<T>`；系統錯誤才 throw

## Program.cs

- 30 行內、零業務邏輯
- 禁止 `app.MapGet/MapPost` lambda 含商業邏輯
- 禁止 `new XxxService()`、連線字串組裝、明文 secret

## 文件

- 非根目錄 Markdown 必含 metadata header（`author/date/version`）
- 新建 1.00 / 微調 +0.01 / 修改 +0.10 / 重大 +1.00
- 禁加 AI co-author
- 圖表優先 Mermaid（不利 git diff 的外部圖檔禁用）

## Cache 設計約束

- **單一** `HybridShortLinkCache` 實作；禁止建 `RedisShortLinkCache` / `MemoryShortLinkCache` 拆分版本
- L1 (`IMemoryCache`) + L2 (Redis) 並行，靠 `RedisUsable` 判斷式分支
- Redis 失敗自動 cooldown，不拋例外給上層

## Rate Limit 設計約束

- **單一** `RedisCreateShortLinkRateLimiter` 實作；State 必須在 Redis（多 instance 一致）
- Lua script 原子化 INCR + EXPIRE（避免 race）
- Admin bypass；其他角色按 `appsettings.json` `RateLimit` 區段配置

## 不該存在

- ❌ 專案內 `docker-compose*.yml`（外部服務一律走 `Setup Env/`）
- ❌ EF Core（本專案用 Dapper + DbUp）
- ❌ Magic UUID 字串（用 `RoleConstants`）
- ❌ 多份 README / 暫時性決策文件 / 分析草稿（用 Obsidian / Issues 替代）
