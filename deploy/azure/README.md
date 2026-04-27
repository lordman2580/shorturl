# Azure Container Apps deployment

Bicep template + parameter reference for the **origin** (.NET API) tier.

> Operator-facing step-by-step guide → [`docs/deploy-azure.md`](../../docs/deploy-azure.md).

## Files

| File | Role |
|---|---|
| [`container-app.bicep`](./container-app.bicep) | Bicep template for Container Apps environment + app |
| [`README.md`](./README.md) | Parameter reference (this file) |

## Architecture

```
[Cloudflare Workers gateway]
          │ HTTPS (allowInsecure: false at ingress)
          ▼
[Azure Container Apps]
   ├─ ShortUrl.Api container
   │   ├─ Liveness probe  → /health/live  (10s initial, 30s period)
   │   ├─ Readiness probe → /health/ready (15s initial, 10s period)
   │   └─ Startup probe   → /health/live  (5s initial, 60s budget for DbUp)
   ├─ Scale: HTTP concurrency, min=0 max=3
   └─ Resources: 0.5 vCPU, 1 GiB
```

## Parameters

### Required

| Param | Description | Example |
|---|---|---|
| `image` | Full image reference | `ghcr.io/yell/shorturl-api:v1.0.0` |
| `databaseConnectionString` | Postgres connection string | Neon: `Host=ep-xxx.neon.tech;Database=shorturl;Username=...;Password=...;SslMode=Require` |
| `redisConnectionString` | Redis connection string | Upstash: `<host>:6379,password=...,ssl=True,abortConnect=False` |
| `jwtSigningKey` | HS256 signing key (base64 32 bytes). **Same value as CF Workers `JWT_SIGNING_KEY`** | `openssl rand -base64 32` |
| `googleClientId` | Google OAuth client id | `xxxx.apps.googleusercontent.com` |
| `googleClientSecret` | Google OAuth client secret | `GOCSPX-...` |
| `gatewaySecret` | Shared secret for `X-Gateway-Secret`. **Same value as CF Workers `GATEWAY_SHARED_SECRET`** | `openssl rand -base64 32` |
| `secretKey` | AES master key for `EncryptedConfigurationProvider` (32 bytes base64) | `openssl rand -base64 32` |

### Optional (with sensible defaults)

| Param | Default | Notes |
|---|---|---|
| `location` | resource group's | Region |
| `envName` | `shorturl-env` | Container Apps environment name |
| `appName` | `shorturl-api` | Container app name |
| `minReplicas` | `0` | Scale-to-zero saves cost; first request after idle ≈ 5-15s cold start |
| `maxReplicas` | `3` | Cap to avoid runaway cost; raise if traffic grows |
| `cpu` | `0.5` | vCPU |
| `memory` | `1Gi` | RAM |
| `jwtIssuer` | `shorturl-api` | Must match CF Workers `JWT_ISSUER` |
| `jwtAudience` | `shorturl-web` | Must match CF Workers `JWT_AUDIENCE` |
| `allowedHosts` | `shorturl.example.com` | **Override per-environment.** Production must list your real domain(s). P3-Sec-03 |
| `cfIpRangesV4` | `` | Comma-separated CIDRs from <https://www.cloudflare.com/ips-v4/>. **Required in Production** for `UseForwardedHeaders` to trust CF. P3-Sec-02 |
| `cfIpRangesV6` | `` | IPv6 equivalent |

### Registry auth (optional, only for private images)

| Param | When |
|---|---|
| `registryServer` | e.g. `ghcr.io`. Empty for public Docker Hub. |
| `registryUsername` | GitHub username for ghcr.io |
| `registryPassword` | GitHub PAT with `read:packages` scope |

### Log Analytics (optional)

| Param | When |
|---|---|
| `logAnalyticsCustomerId` | Existing workspace id; empty to use default |
| `logAnalyticsSharedKey` | Required if `logAnalyticsCustomerId` set |

## Apply

```bash
az deployment group create \
  --resource-group shorturl-rg \
  --template-file container-app.bicep \
  --parameters \
      image=ghcr.io/yell/shorturl-api:v1.0.0 \
      databaseConnectionString='<neon connection string>' \
      redisConnectionString='<upstash connection string>' \
      jwtSigningKey='<base64 key>' \
      googleClientId='xxxx.apps.googleusercontent.com' \
      googleClientSecret='GOCSPX-...' \
      gatewaySecret='<base64 key>' \
      secretKey='<base64 key>' \
      allowedHosts='shorturl.yell.dev' \
      cfIpRangesV4='173.245.48.0/20,103.21.244.0/22,...'
```

> Tip: write all parameters into `parameters.json` (gitignored) and pass `--parameters @parameters.json`.

## Outputs

| Output | Use |
|---|---|
| `originFqdn` | `shorturl-api.<env-id>.<region>.azurecontainerapps.io` |
| `originUrl` | `https://<originFqdn>` — paste into CF Workers `wrangler.toml`'s `[vars] ORIGIN_URL` |
| `environmentId` | Resource id of the Container Apps environment, in case you add more apps later |

## Security checklist (P3-Sec mapping)

| Item | Implemented in this bicep |
|---|---|
| **P3-Sec-01** Origin verifies `X-Gateway-Secret` | `gatewaySecret` param → `Auth__GatewaySecret` env (app-level middleware does the validation) |
| **P3-Sec-02** `UseForwardedHeaders` + `KnownNetworks` | `cfIpRangesV4` / `cfIpRangesV6` → `ForwardedHeaders__KnownNetworks*` env |
| **P3-Sec-03** `AllowedHosts` | `allowedHosts` param → `AllowedHosts` env |
| **P3-Sec-08** HTTPS-only | `ingress.allowInsecure: false` (IaC layer; app also has `UseHttpsRedirection` as defence-in-depth) |

Other P3-Sec items (CORS, request size, security headers, JWT refresh) are wired in app code,
not infrastructure — see [[91-資安盤點]] / [[13-Checkpoint-P3]] in Obsidian for full mapping.
