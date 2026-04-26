# ShortUrl Gateway (Cloudflare Workers)

API Gateway for ShortUrl. Sits in front of the .NET origin and handles JWT
verification, per-IP rate limiting, RFC 7807 error shaping, and an optional
KV-backed redirect cache.

## What's at the edge vs origin

| Concern | Edge (this Worker) | Origin (.NET) |
|---|---|---|
| JWT verification (signature, issuer, audience) | ✅ jose HS256 | ✅ JwtBearer (re-validated) |
| Per-IP rate limit (abuse protection) | ✅ in-isolate fixed window | ✅ ASP.NET Core AddRateLimiter (defence in depth) |
| Per-feature/role rate limit | — | ✅ Redis Lua INCR+EXPIRE |
| Routing / proxy | ✅ Hono | — |
| OAuth round-trip + cookie | — | ✅ (cookies must be set on origin) |
| Short-link redirect cache | ✅ optional KV | ✅ in-process L1+L2 |
| Database / business logic | ❌ | ✅ |

The Worker is **not** a business-logic layer. It does not query the database
or generate short codes — it's a thin filter in front of origin.

## Routes

| Pattern | Auth | Behaviour |
|---|---|---|
| `GET /health` | none | Worker replies `{status:"ok"}`; bypasses rate limit |
| `GET /{code}` | anonymous | KV hit → 302 direct; miss → proxy origin, cache 302 to KV |
| `POST /api/links` | anonymous OK | Proxy; origin enforces role / IP quota |
| `GET /api/links/{code}/stats` | required | 401 at edge if no JWT, otherwise proxy |
| `DELETE /api/links/{code}` | required | 401 at edge if no JWT, otherwise proxy |
| `GET /auth/google/login` | none | Proxy (initiates OAuth challenge) |
| `GET /auth/google/callback` | none | Proxy (origin sets cookie) |
| `GET /auth/me` | required | Origin enforces; we just proxy |

All proxied requests get an `X-Gateway-Secret` header so the origin can
reject direct-from-internet traffic.

## Develop

```bash
cd edge/cf-workers-gateway
npm install
npm run dev          # wrangler dev (local CF Worker simulation)
npm run typecheck    # tsc --noEmit
```

## Configure secrets

```bash
wrangler secret put JWT_SIGNING_KEY        # base64 32 bytes (same as origin Auth:SigningKey)
wrangler secret put GATEWAY_SHARED_SECRET  # any random string; must match origin's expected value
```

## Enable the redirect cache (optional)

```bash
wrangler kv:namespace create SHORTLINK_KV
# Copy the returned `id` and paste into wrangler.toml under [[kv_namespaces]]
wrangler deploy
```

KV TTL defaults to 5 minutes (`REDIRECT_TTL_SECONDS` in `src/cache.ts`).
Short links are immutable so the only freshness concern is `DELETE`,
bounded by the TTL.

## Deploy

```bash
npm run deploy
```

## Limitations

- **In-isolate rate limit**: each Worker isolate keeps its own bucket Map.
  The effective quota is `limit × isolateCount`. For accurate global limits
  you need either a Durable Object or `env.RATE_LIMITER` (Workers Paid).
  The interface in `src/rate-limit.ts` is intentionally narrow so swapping
  the implementation is mechanical.
- **No state on free tier**: KV is the only persistence available; Durable
  Objects require paid plan.
- **Cookie-bearing flows**: `/auth/*` is a transparent proxy; the edge does
  not interpret cookies.
