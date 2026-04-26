---
author: Yell Huang
date: 2026-04-26
version: 1.10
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
│   │   ├── Constants/                         # RoleConstants（固定 UUID）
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
│       ├── Program.cs                         # 30 行內，零業務
│       └── appsettings*.json                  # placeholders only
└── tests/
    ├── ShortUrl.Domain.Tests/                 # ShortCode / OriginalUrl / RoleConstants
    ├── ShortUrl.Application.Tests/            # Result + Validators + 全部 Service unit tests
    └── ShortUrl.Api.Tests/                    # WebApplicationFactory smoke + Husky hook + Testcontainers integration
        └── Integration/                       # IntegrationFactory + RateLimit / Flow integration tests
```

> 外部服務 docker-compose 不放專案內，統一在 `C:/My Stuff/My Papper/Setup Env/{postgres,redis}/`。
