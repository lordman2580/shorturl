# ShortUrl Gateway (Cloudflare Workers)

API Gateway for ShortUrl. JWT verification + rate limiting + proxy to origin.

## Develop

```bash
cd edge/cf-workers-gateway
npm install
npm run dev          # wrangler dev (local CF Worker simulation)
npm run typecheck    # tsc --noEmit
```

## Configure secrets

```bash
wrangler secret put JWT_SIGNING_KEY        # base64 32 bytes (same as origin)
wrangler secret put GATEWAY_SHARED_SECRET  # any random string
```

## Deploy

```bash
npm run deploy
```
