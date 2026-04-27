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
reject direct-from-internet traffic. The origin-side validation lands in
P3.6.1 (see Obsidian Repo `ShortUrl/13-Checkpoint-P3.md`).

## Develop

```bash
cd edge/cf-workers-gateway
npm install
npm run dev          # wrangler dev (local CF Worker simulation, hits localhost origin)
npm run typecheck    # tsc --noEmit
```

## Deploy to production

### Prerequisites
- Cloudflare account (free tier OK)
- `wrangler login` once (`npx wrangler login`)
- Origin already deployed — you need its FQDN from `bicep` output (`originFqdn`)

### Step 1 — Update `wrangler.toml`

Edit the `[env.production.vars]` block:

```toml
[env.production.vars]
ORIGIN_URL = "https://shorturl-api.<env-id>.<region>.azurecontainerapps.io"
JWT_ISSUER = "shorturl-api"
JWT_AUDIENCE = "shorturl-web"
```

> `JWT_ISSUER` / `JWT_AUDIENCE` must match the values used when signing JWTs at origin
> (`Auth:Issuer` / `Auth:Audience` in the bicep parameters).

### Step 2 — Set secrets (production env)

```bash
# JWT signing key — MUST be the same base64 string as origin's Auth:SigningKey
npm run secret:put:prod JWT_SIGNING_KEY

# Gateway shared secret — MUST be the same string as bicep's `gatewaySecret` parameter
# (and origin reads it as `Auth:GatewaySecret`)
npm run secret:put:prod GATEWAY_SHARED_SECRET
```

Each command opens a hidden prompt — paste the value, hit enter.

> **Mismatched values silently break things**:
> - JWT signing key mismatch → all authenticated requests get 401 from origin
> - Gateway secret mismatch → all proxied requests get 403 from origin (after P3.6.1 lands)

### Step 3 — Deploy

```bash
npm run deploy:prod
```

Wrangler prints the deployed URL like
`https://shorturl-gateway-prod.<your-account>.workers.dev`. That's your **public entry point**.

### Step 4 — Verify

```bash
GATEWAY=https://shorturl-gateway-prod.<your-account>.workers.dev

# Should reply { "status": "ok" }
curl $GATEWAY/health

# Should hit origin and return 200 / 503 depending on backing services
curl $GATEWAY/health/live

# Direct origin should be unreachable without GATEWAY_SHARED_SECRET (after P3.6.1)
curl https://shorturl-api.<env>.<region>.azurecontainerapps.io/health/live  # currently still works; locked down in P3.6.1
```

### Step 5 — Custom domain (P3.5)

Once verified, attach a custom domain via the Cloudflare dashboard:
**Workers & Pages → shorturl-gateway-prod → Settings → Triggers → Custom Domains**.
Add `shorturl.<your-domain>`. CF handles DNS + TLS automatically (must be a CF-managed domain).

Full DNS walkthrough: Obsidian Repo `ShortUrl/13-Checkpoint-P3.md` §P3.5.

## Optional: redirect cache (KV)

GET /{code} hot path can hit Workers KV before reaching origin:

```bash
wrangler kv:namespace create SHORTLINK_KV --env production
# Copy the returned `id` into wrangler.toml under [[env.production.kv_namespaces]]
npm run deploy:prod
```

KV TTL defaults to 5 minutes (`REDIRECT_TTL_SECONDS` in `src/cache.ts`).
Short links are immutable so the only freshness concern is `DELETE`,
bounded by the TTL.

## Manage / inspect

```bash
# Tail logs (live)
wrangler tail --env production

# List secrets (names only — values stay sealed)
wrangler secret list --env production

# Rotate a secret
npm run secret:put:prod JWT_SIGNING_KEY    # also rotate at origin in lockstep

# Roll back a release
wrangler rollback --env production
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

## Related

- [Origin deployment guide](../../docs/deploy-azure.md) — Azure Container Apps + Neon + Upstash
- [Bicep parameter reference](../../deploy/azure/README.md)
- Obsidian Repo `ShortUrl/06-CF-Gateway.md` — gateway design doc
- Obsidian Repo `ShortUrl/13-Checkpoint-P3.md` — full deployment checkpoint
