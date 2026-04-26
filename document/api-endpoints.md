---
author: Yell Huang
date: 2026-04-26
version: 1.10
---

# API Endpoints

> P1 完成。以下是實裝行為（單元 + Testcontainers 整合測試覆蓋）。

## Health

### GET /health

存活檢查。

**Response (200):**
```jsonc
{
  "status": "string"  // "ok"
}
```

`/health/live` `/health/ready` 同樣回 200，P2 才接 health check service。

---

## Short Links

### POST /api/links

建立短網址。Anonymous / 所有角色都可呼叫，rate limit 依角色（見 `architecture.md`）。

**Headers:**
- `Authorization: Bearer <jwt>`（選用，匿名時 OwnerId = null）

**Request:**
```json
{
  "originalUrl": "https://example.com/very/long/path?query=1",
  "customAlias": "my-link",
  "expiresAt": "2026-12-31T23:59:59Z"
}
```

**Response (201 Created):**
```jsonc
{
  "code": "string",          // Base62 短碼
  "originalUrl": "string",
  "createdAt": "string",     // ISO 8601 UTC
  "expiresAt": "string|null"
}
```

**Errors:**
- `400` — request validation 失敗
- `409` — `customAlias` 已被佔用
- `429` — 超過 rate limit（含 `Retry-After` header）

---

### GET /{code}

短碼重導。Anonymous 可呼叫；點擊事件 fire-and-forget 入 `Channel<ClickEvent>`。

**Response (302):**
- `Location: <originalUrl>`

**Errors:**
- `404` — 短碼不存在或已過期

---

### GET /api/links/{code}/stats

短網址點擊統計。**僅 owner 或 admin 可看**。

**Headers:**
- `Authorization: Bearer <jwt>` (required)

**Response (200):**
```jsonc
{
  "code": "string",
  "totalClicks": "number",
  "lastHourClicks": "number",
  "lastDayClicks": "number"
}
```

**Errors:**
- `401` — 未認證
- `403` — 認證但非 owner 且非 admin
- `404` — 短碼不存在

---

### DELETE /api/links/{code}

刪除自己的短網址（admin 可刪任何）。同步 invalidate cache。

**Headers:**
- `Authorization: Bearer <jwt>` (required)

**Response:** `204 No Content`

**Errors:**
- `401` — 未認證
- `403` — 非 owner 且非 admin
- `404` — 短碼不存在

---

## Auth

### GET /auth/google/login

觸發 OAuth2 challenge → 302 redirect 到 Google consent screen。
完成後 Google 會 redirect 回 `/auth/google/callback`。

### GET /auth/google/callback

OAuth2 callback。第一次登入自動建立 `free_user`。

**Response (200):**
```jsonc
{
  "accessToken": "string",   // 自家簽發 JWT
  "expiresAt": "string",
  "role": "string"           // "admin" / "free_user" / "paid_user"
}
```

### GET /auth/me

取當前登入者資訊。

**Headers:**
- `Authorization: Bearer <jwt>`

**Response (200):**
```jsonc
{
  "userId": "string",   // UUID
  "email": "string|null",
  "role": "string|null"
}
```

**Errors:**
- `401` — 未認證

---

## Cloudflare Workers Gateway

Edge 對所有 `/api/*`、`/auth/*`、`/{code}` 做 JWT verify + per-IP rate limit 後 proxy 到 origin。Origin 額外驗 `X-Gateway-Secret` header（共享 secret）以拒絕直連嘗試。
