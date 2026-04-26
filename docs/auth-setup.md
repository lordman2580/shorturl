---
author: Yell Huang
date: 2026-04-26
version: 1.00
---

# Auth Setup — Google OAuth2 + JWT

## 1. 建立 Google OAuth Client

1. 進 [Google Cloud Console](https://console.cloud.google.com/)
2. 建立新專案（或選既有專案）
3. APIs & Services → Credentials → Create Credentials → OAuth Client ID
4. Application type: **Web application**
5. Authorized redirect URIs：
   - `https://localhost:5001/auth/google/callback`（本機 HTTPS）
   - `https://shorturl.example.com/auth/google/callback`（production）
6. 取得 `Client ID` 與 `Client Secret`

## 2. 設定 User Secrets

```bash
cd src/ShortUrl.Api

dotnet user-secrets set "Auth:GoogleClientId" "<google client id>"
dotnet user-secrets set "Auth:GoogleClientSecret" "<google client secret>"
dotnet user-secrets set "Auth:Issuer" "shorturl-api"
dotnet user-secrets set "Auth:Audience" "shorturl-web"
dotnet user-secrets set "Auth:SigningKey" "<base64 32 bytes>"
```

## 3. 三角色（Migration 預先 seed）

| Role | UUID | Quota |
|---|---|---|
| `admin` | `00000000-0000-0000-0000-000000000001` | 無限 |
| `free_user` | `00000000-0000-0000-0000-000000000002` | 1/hour |
| `paid_user` | `00000000-0000-0000-0000-000000000003` | 1/5min |

> Google 登入 → 自動建立為 `free_user`（既存 user 重登不改 role，避免被降級）。
>
> 將特定 user 升級為 admin 走 SQL：
>
> ```sql
> UPDATE users SET role_id = '00000000-0000-0000-0000-000000000001' WHERE email = 'you@example.com';
> ```

## 4. 流程

```
Browser
  1) GET /auth/google/login
     → 302 to Google consent
  2) Google callback /auth/google/callback
     → UserRepository.UpsertAsync(provider, subject, email, defaultRole=FreeUser)
     → JwtTokenGenerator.Generate(userId, role)
     → 回 { accessToken, expiresAt, role }
  3) 後續打 API: Authorization: Bearer <jwt>
```

## 5. JWT claims

- `sub` — `users.id` (Guid)
- `email` — Google 提供的 email
- `role` — `admin` / `free_user` / `paid_user`
- `iss` — `Auth:Issuer`
- `aud` — `Auth:Audience`
- `exp` — 1 小時
