---
author: Yell Huang
date: 2026-04-29
version: 2.10
---

# File Structure

```
ShortUrl/
├── ShortUrl.sln
├── Directory.Build.props                      # C# 13 / Nullable / TWaE 共用設定
├── .editorconfig                              # 格式規則
├── .gitignore                                 # 排除 secrets / AI 文件 / bin / obj
├── .config/
│   └── dotnet-tools.json                      # Husky 本地工具
├── .husky/                                    # Git hooks
│   ├── pre-commit                             # scan-secrets + dotnet format
│   ├── pre-push                               # dotnet build + test
│   ├── task-runner.json
│   └── scripts/
│       └── scan-secrets.sh                    # P1 secret-detection hook
├── .github/
│   ├── PULL_REQUEST_TEMPLATE.md
│   ├── dependabot.yml                         # NuGet/npm/Actions 每週掃描
│   └── workflows/
│       ├── ci.yml                             # build + test + format
│       └── codeql.yml                         # C# + JS 安全掃描
├── README.md / LICENSE / CHANGELOG.md / CONTRIBUTING.md
├── CLAUDE.md                                  # AI 規範（gitignored）
├── docs/                                      # 開發者操作指南
│   ├── secrets-setup.md
│   ├── auth-setup.md
│   └── deploy-azure.md
├── document/                                  # 專案技術文件（本資料夾）
├── deploy/
│   ├── README.md
│   └── azure/
│       ├── README.md
│       └── container-app.bicep                # ACA 部署範本（P3）
├── edge/
│   └── cf-workers-gateway/                    # CF Workers (TypeScript / Hono)
│       ├── package.json
│       ├── wrangler.toml
│       ├── tsconfig.json
│       └── src/
│           ├── index.ts
│           ├── routes.ts
│           ├── auth.ts                        # JWT verify (jose)
│           ├── rate-limit.ts
│           └── types.ts
├── src/
│   ├── ShortUrl.Domain/                       # 純 BCL，無 PackageReference
│   │   ├── Entities/                          # ShortLink / ClickEvent / User / Role
│   │   ├── ValueObjects/                      # ShortCode (Base62) / OriginalUrl
│   │   ├── Enums/                             # UserRole
│   │   ├── Constants/                         # RoleConstants（固定 UUID）/ DemoUserConstants（demo user UUID）
│   │   └── Errors/                            # DomainErrors
│   ├── ShortUrl.Application/
│   │   ├── Abstractions/
│   │   │   ├── Persistence/                   # I*Repository / IUnitOfWork / IDbConnectionFactory
│   │   │   ├── Caching/                       # IShortLinkCache
│   │   │   ├── Messaging/                     # IClickEventQueue
│   │   │   ├── RateLimiting/                  # ICreateShortLinkRateLimiter
│   │   │   ├── Security/                      # ICurrentUserContext / IJwtTokenGenerator / ISecretProtector
│   │   │   ├── ShortCodeGenerator/
│   │   │   └── Time/
│   │   ├── Common/                            # Result / Error
│   │   ├── ShortLinks/                        # Create / Redirect / Stats / Delete use cases
│   │   ├── Users/SignIn/                      # OAuth callback handler
│   │   └── DependencyInjection/               # AddApplication()
│   ├── ShortUrl.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── NpgsqlDbConnectionFactory.cs
│   │   │   ├── DapperUnitOfWork.cs
│   │   │   ├── Repositories/
│   │   │   └── Migrations/
│   │   │       ├── DbUpRunner.cs
│   │   │       └── Scripts/                   # 5 SQL 檔（含三角色 seed）
│   │   ├── Caching/                           # HybridShortLinkCache（單一實作）
│   │   ├── BackgroundJobs/                    # ChannelClickEventQueue + FlushService
│   │   ├── RateLimiting/                      # RedisCreateShortLinkRateLimiter
│   │   ├── ShortCodeGeneration/               # Base62ShortCodeGenerator
│   │   ├── Security/                          # AES-GCM + EncryptedConfig + JWT + Validator
│   │   ├── Time/
│   │   ├── Options/                           # 7 個 IOptions<T>
│   │   └── DependencyInjection/               # AddInfrastructure(config)
│   └── ShortUrl.Api/
│       ├── Endpoints/                         # IEndpoint + auto-discovery
│       │   ├── ShortLinks/                    # Create / Redirect / GetStats / Delete
│       │   ├── Auth/                          # GoogleSignInLogin / GoogleSignInCallback / Me
│       │   └── Health/
│       ├── Filters/                           # ValidationFilter / CreateLinkRateLimitFilter
│       ├── Middleware/                        # GlobalExceptionMiddleware
│       ├── Authorization/                     # HttpCurrentUserContext
│       ├── Configuration/                     # AddEncryptedConfiguration
│       ├── Startup/                           # RunMigrationsAsync extension
│       ├── DependencyInjection/               # AddApi(config)
│       ├── Middleware/                        # GlobalException / RequestBodySizeLimit / GatewaySecret / ForwardedHeadersExtensions  ← P3
│       ├── Endpoints/Auth/                    # GoogleSignIn / Refresh / Logout / Me / DevSignIn (Dev only)  ← P3.6.9 / P4
│       ├── Program.cs                         # 30 行內，零業務
│       └── appsettings*.json                  # placeholders + appsettings.Production.json overlay (P3-Sec-03/05/09)
├── tests/
│   ├── ShortUrl.Domain.Tests/                 # ShortCode / OriginalUrl / RoleConstants
│   ├── ShortUrl.Application.Tests/            # Result + Validators + Service unit tests + RefreshTokenServiceTests
│   └── ShortUrl.Api.Tests/                    # WebApplicationFactory smoke + Husky + Testcontainers integration
│       ├── Integration/                       # IntegrationFactory + Flow / RateLimit / Cors / SecurityHeaders / ForwardedHeaders / GatewaySecret / RequestSizeLimit / AllowedHosts / DevSignIn / RefreshTokenRepository
│       └── RateLimiting/                      # RedisRateLimiterFailOpenTests
├── web/                                       # P4 — Next.js 14 + React 18 + TypeScript frontend
│   ├── app/                                   # globals.css / layout.tsx / page.tsx
│   ├── components/                            # Shortener / GlyphQR / TweaksPanel / UserMenu / SignInModal
│   ├── lib/                                   # types / url / api / auth (localStorage + devSignIn + signOutAndForget)
│   ├── package.json                           # next 14.2.5 + react 18.3.1 (zero runtime deps beyond)
│   └── README.md
├── edge/cf-workers-gateway/                   # P3.1 — Cloudflare Workers gateway (Hono / TS)
├── deploy/azure/                              # P3.2 — container-app.bicep + README
├── docs/                                      # operator-facing guides
│   ├── deploy-azure.md / cicd-setup.md / custom-domain-setup.md   ← P3.2 / P3.4 / P3.5
│   └── secrets-setup.md / auth-setup.md
├── .github/workflows/                         # ci.yml / codeql.yml / sonar.yml + deploy-azure.yml / deploy-cf-workers.yml
├── Dockerfile + .dockerignore                 # P3.2 multi-stage (alpine, non-root)
└── document/                                  # 本資料夾 — 內部技術文件
```

> **外部服務** Postgres / Redis / Seq 不在 repo 內維護 compose 檔。直接 `docker run`（指令見根目錄 `README.md` Quick Start）或用 `.vscode/tasks.json` 內的 `deps: up` task。
