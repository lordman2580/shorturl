---
author: Yell Huang
date: 2026-04-26
version: 1.10
---

# Secrets Setup

本專案 **嚴禁** 將連線字串、JWT 簽章金鑰、OAuth Client Secret 等機敏資訊以明文進 git。
請依下列流程設定。

## 1. User Secrets（本機開發用）

`appsettings.json` 中對應欄位是 placeholder（`__SET_VIA_USER_SECRETS__`），啟動時若殘留會 `Environment.FailFast`。本機開發必須先設定 User Secrets。

```bash
cd src/ShortUrl.Api

dotnet user-secrets init

dotnet user-secrets set "Database:ConnectionString" \
  "Host=localhost;Port=5432;Database=shorturl;Username=postgres;Password=postgres"

dotnet user-secrets set "Redis:ConnectionString" "localhost:6379"

dotnet user-secrets set "Auth:SigningKey" "<base64 32 bytes>"
dotnet user-secrets set "Auth:GoogleClientId" "<google client id>"
dotnet user-secrets set "Auth:GoogleClientSecret" "<google client secret>"
```

產生 base64 32 bytes：

```bash
# bash / WSL
openssl rand -base64 32

# PowerShell
[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Maximum 256 }))
```

## 2. EncryptedConfigurationProvider（`enc:` value）

若你需要將某個值以加密形式 commit 進 `appsettings.json`，可前置 `enc:`：

```jsonc
{
  "Auth": {
    "GoogleClientSecret": "enc:base64ciphertext..."
  }
}
```

啟動時 `EncryptedConfigurationProvider` 會用 `SHORTURL_SECRET_KEY` 環境變數（base64 32 bytes）解密。

```bash
# bash / WSL
export SHORTURL_SECRET_KEY="<base64 32 bytes>"

# PowerShell
$env:SHORTURL_SECRET_KEY = "<base64 32 bytes>"
```

> 通常本機開發走 User Secrets 即可，`enc:` 適用於 CI / 共享環境需要 commit 加密值的場景。

## 3. Production（Azure Container Apps）

- 連線字串、Client Secret 走 Azure Key Vault reference 注入為環境變數
- `SHORTURL_SECRET_KEY` 走 Container Apps secret
- `appsettings.json` 永遠不含真實值

## 4. 啟動驗證

`SecretsStartupValidator`（`IHostedService`）在啟動時掃描所有 `IOptions<T>`，若發現 `__SET_VIA_USER_SECRETS__` 殘留會立即終止程序，避免 prod 帶 placeholder 上線。

## 5. 本機啟動指令注意事項

User Secrets **僅在 Development 環境自動載入**。`dotnet run` 預設讀 `Properties/launchSettings.json`，其中已設 `ASPNETCORE_ENVIRONMENT=Development`。

### ⚠️ 陷阱：`--no-launch-profile`

```bash
# ❌ 錯誤：略過 launchSettings → 環境預設 Production → 不載 User Secrets
#    → DbUp / 各 Options 拿到的是 placeholder「__SET_VIA_USER_SECRETS__」
#    → NpgsqlConnectionStringBuilder 解析失敗 / SecretsStartupValidator FailFast
dotnet run --project src/ShortUrl.Api --no-launch-profile

# ✅ 正確（任一）：
dotnet run --project src/ShortUrl.Api                                    # 走 launchSettings
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/ShortUrl.Api --no-launch-profile
```

### 推薦的本機啟動

```bash
# bash / WSL
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/ShortUrl.Api

# PowerShell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/ShortUrl.Api
```

> 出現「Format of the initialization string does not conform to specification starting at index 0」時，第一順位檢查環境變數，第二順位檢查 User Secrets 是否已 set。
