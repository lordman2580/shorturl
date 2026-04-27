---
author: Yell Huang
date: 2026-04-27
version: 2.00
---

# Deploy to Azure Container Apps

End-to-end guide for deploying the **origin** (.NET API) tier to Azure Container Apps,
using **Neon** (free Postgres) and **Upstash** (free Redis) for $0 hosting cost.

> Bicep parameter reference → [`deploy/azure/README.md`](../deploy/azure/README.md).
> Architecture overview → Obsidian Repo `ShortUrl/00-總覽.md`.

## Architecture

```
[Browser]
    │ HTTPS
    ▼
[Cloudflare Workers]   (gateway: JWT verify, rate limit, X-Gateway-Secret injection)
    │ HTTPS
    ▼
[Azure Container Apps] (origin: ShortUrl.Api, allowInsecure: false)
    ├─ Postgres → Neon free tier (Postgres protocol, SSL required)
    └─ Redis    → Upstash free tier (Redis protocol, TLS)
```

## Cost target

| Service | Tier | Free quota |
|---|---|---|
| Azure Container Apps | Consumption | 180,000 vCPU-sec + 360,000 GiB-sec / month |
| Neon (Postgres) | Free | 10 GB storage, 100 hr compute / month |
| Upstash (Redis) | Free | 10K commands / day, 256 MB |
| Cloudflare Workers | Free | 100K requests / day |

For demo / low-traffic personal use, total cost = **$0/month**.

## Prerequisites

- Azure CLI 2.60+ (`az --version`)
- Azure subscription with permissions to create resource groups
- GitHub account (for `ghcr.io` image registry — alternative: Docker Hub / ACR)
- Neon account (<https://neon.tech>)
- Upstash account (<https://upstash.com>)

## Step 1 — Provision external services

### 1a. Neon Postgres

1. Create project at <https://console.neon.tech/>
2. Region: pick **same region** as your Azure deployment (e.g. `aws-us-east-1` ↔ `eastus`) for low latency
3. Create database `shorturl`
4. Copy the connection string (already includes `sslmode=require`):

   ```
   postgresql://<user>:<password>@ep-xxx.<region>.aws.neon.tech/shorturl?sslmode=require
   ```

5. Convert to Npgsql format for the app:

   ```
   Host=ep-xxx.<region>.aws.neon.tech;Database=shorturl;Username=<user>;Password=<password>;SslMode=Require
   ```

### 1b. Upstash Redis

1. Create database at <https://console.upstash.com/>
2. Region: same hint as Neon
3. Type: **Regional** (Global is paid)
4. Get the **Redis** connection details (not REST API)
5. Build StackExchange.Redis connection string:

   ```
   <host>.upstash.io:6379,password=<password>,ssl=True,abortConnect=False
   ```

> `abortConnect=False` is important — without it, the app will crash on startup if Upstash blips during initial connection.

## Step 2 — Build & push image

### Option A: GitHub Container Registry (recommended for open source)

```bash
# 1. Create a PAT with `write:packages` scope at github.com/settings/tokens
echo $GITHUB_PAT | docker login ghcr.io -u <github-username> --password-stdin

# 2. Build (run from repo root)
docker build -t ghcr.io/<github-username>/shorturl-api:v1.0.0 .

# 3. Push
docker push ghcr.io/<github-username>/shorturl-api:v1.0.0
```

> The `Dockerfile` lives at the repo root. Build context = repo root (`.`), so all `src/*` projects are visible.

### Option B: Docker Hub (public)

```bash
docker login
docker build -t <dockerhub-user>/shorturl-api:v1.0.0 .
docker push <dockerhub-user>/shorturl-api:v1.0.0
```

### Option C: Azure Container Registry (paid)

```bash
az acr create -g shorturl-rg -n shorturlacr --sku Basic
az acr login -n shorturlacr
docker build -t shorturlacr.azurecr.io/shorturl-api:v1.0.0 .
docker push shorturlacr.azurecr.io/shorturl-api:v1.0.0
```

## Step 3 — Generate secrets

Run on a trusted machine (do not commit output anywhere):

```bash
# JWT signing key (HS256, 32 bytes)
openssl rand -base64 32

# Gateway shared secret (for X-Gateway-Secret)
openssl rand -base64 32

# Encrypted Configuration master key
openssl rand -base64 32
```

> The **JWT signing key** and **Gateway secret** must be **identical** to the values configured in CF Workers (`wrangler secret put`).

## Step 4 — Get Cloudflare egress IP ranges (P3-Sec-02)

```bash
curl -s https://www.cloudflare.com/ips-v4/ | tr '\n' ',' | sed 's/,$//'
curl -s https://www.cloudflare.com/ips-v6/ | tr '\n' ',' | sed 's/,$//'
```

These go into the bicep `cfIpRangesV4` / `cfIpRangesV6` parameters.
**Required** in Production for `UseForwardedHeaders` to extract real client IPs;
without this, the global IP rate limiter sees CF egress IPs and applies a single quota
to the entire Internet.

## Step 5 — Create resource group & deploy

```bash
# 5a. Resource group
az group create -n shorturl-rg -l eastus

# 5b. Build a parameters.json file (gitignored)
cat > parameters.json <<EOF
{
  "\$schema": "https://schema.management.azure.com/schemas/2019-04-01/deploymentParameters.json#",
  "contentVersion": "1.0.0.0",
  "parameters": {
    "image":                    { "value": "ghcr.io/<github-username>/shorturl-api:v1.0.0" },
    "registryServer":           { "value": "ghcr.io" },
    "registryUsername":         { "value": "<github-username>" },
    "registryPassword":         { "value": "<github-pat>" },
    "databaseConnectionString": { "value": "Host=ep-xxx.neon.tech;..." },
    "redisConnectionString":    { "value": "<upstash-host>:6379,password=...,ssl=True,abortConnect=False" },
    "jwtSigningKey":            { "value": "<base64-32-bytes>" },
    "googleClientId":           { "value": "xxxx.apps.googleusercontent.com" },
    "googleClientSecret":       { "value": "GOCSPX-..." },
    "gatewaySecret":            { "value": "<base64-32-bytes>" },
    "secretKey":                { "value": "<base64-32-bytes>" },
    "allowedHosts":             { "value": "shorturl.yell.dev" },
    "cfIpRangesV4":             { "value": "173.245.48.0/20,103.21.244.0/22,..." },
    "cfIpRangesV6":             { "value": "2400:cb00::/32,..." }
  }
}
EOF

# 5c. Deploy
az deployment group create \
  --resource-group shorturl-rg \
  --template-file deploy/azure/container-app.bicep \
  --parameters @parameters.json
```

The deployment outputs `originFqdn` and `originUrl` — copy those for Step 6.

## Step 6 — Wire CF Workers to the new origin

Edit `edge/cf-workers-gateway/wrangler.toml`:

```toml
[vars]
ORIGIN_URL = "https://shorturl-api.<env-id>.<region>.azurecontainerapps.io"
JWT_ISSUER = "shorturl-api"
JWT_AUDIENCE = "shorturl-web"
```

Set the secrets (must match what's in the bicep parameters):

```bash
cd edge/cf-workers-gateway
npm run secret:put:prod JWT_SIGNING_KEY        # paste the same base64 as bicep jwtSigningKey
npm run secret:put:prod GATEWAY_SHARED_SECRET  # paste the same base64 as bicep gatewaySecret
```

> The Worker code reads `env.GATEWAY_SHARED_SECRET` (see `src/types.ts`) — name **must** be exactly that.
> The bicep parameter is `gatewaySecret` and the origin reads it as `Auth:GatewaySecret`. They're three
> different names for the **same value** in three systems.

Deploy:

```bash
npm run deploy:prod
```

## Step 7 — Verify deployment

```bash
ORIGIN=https://shorturl-api.<env-id>.<region>.azurecontainerapps.io

# 1. Liveness probe — should be 200 even before DB is reachable
curl -i $ORIGIN/health/live

# 2. Readiness probe — should be 200 once DB+Redis connected
curl -i $ORIGIN/health/ready

# 3. Direct origin access without X-Gateway-Secret should fail (P3-Sec-01)
curl -i $ORIGIN/api/links
# Expected: 403 Forbidden once P3.6.1 is implemented

# 4. Through CF gateway should succeed
GATEWAY=https://<your-domain-or-workers-dev>
curl -i $GATEWAY/health/live
```

## Rollback

Container Apps keeps revision history. Roll back to previous revision:

```bash
# List revisions
az containerapp revision list -n shorturl-api -g shorturl-rg -o table

# Set traffic to a specific revision
az containerapp ingress traffic set \
  -n shorturl-api -g shorturl-rg \
  --revision-weight <revision-name>=100
```

Or just redeploy with an older `image` tag.

## Monitoring

| Need | Where |
|---|---|
| Live logs | `az containerapp logs show -n shorturl-api -g shorturl-rg --follow` |
| Metrics | Azure portal → Container Apps → Metrics blade |
| Application logs (Serilog) | Seq sink (see `docs/observability.md`) |
| Distributed tracing | OTLP → Seq |

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| App keeps restarting (startup probe fails) | DbUp migrations failing | Check `az containerapp logs show`. Verify Postgres connection string + that Neon allows your egress IP |
| 503 from `/health/ready` | Redis unreachable | Verify Upstash connection string format (`abortConnect=False` set?) |
| 403 from origin via gateway | `gatewaySecret` mismatch between Azure & CF Workers | Re-set both with the same value |
| Same global rate-limit quota for everyone | `UseForwardedHeaders` / `KnownNetworks` not configured (P3-Sec-02) | Set `cfIpRangesV4` / `cfIpRangesV6` in parameters.json |
| Short URLs return `https://shorturl-api.xxx.azurecontainerapps.io/abc` instead of public domain | Same as above — ASP.NET sees CF egress IP, not real Host | Same fix |

## CI/CD

Manual deployment as above is fine for first-time bring-up. For continuous deployment via
GitHub Actions:

- Workflow: [`.github/workflows/deploy-azure.yml`](../.github/workflows/deploy-azure.yml)
- Trigger: push tag `v*` (or manual dispatch)
- Setup guide: [`docs/cicd-setup.md`](cicd-setup.md) — Azure OIDC federated credential, GitHub Secrets, first run, rollback

## Related docs

- [Bicep parameter reference](../deploy/azure/README.md)
- [Secrets setup (local dev)](secrets-setup.md)
- [OAuth setup](auth-setup.md)
- Obsidian Repo `ShortUrl/13-Checkpoint-P3.md` — full deployment checkpoint
- Obsidian Repo `ShortUrl/91-資安盤點.md` — security audit + P3-Sec items
