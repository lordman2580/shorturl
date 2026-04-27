---
author: Yell Huang
date: 2026-04-27
version: 1.00
---

# CI/CD setup

GitHub Actions workflows for continuous deployment.

> ⚠ **2026-04-27**: All workflows are **manual-only** (`workflow_dispatch`).
> Auto-triggers on push / PR / tag / schedule were disabled because the GitHub
> Actions free tier (2,000 min/mo) was exhausted. Run workflows from the
> repo's **Actions** tab → pick workflow → "Run workflow". Re-enable auto
> triggers by uncommenting the `push:` / `schedule:` blocks in each yml after
> moving to a paid plan or self-hosted runners.

| Workflow | Trigger | What it does |
|---|---|---|
| [`ci.yml`](../.github/workflows/ci.yml) | manual (was push/PR) | build + test + format check + architectural rules |
| [`codeql.yml`](../.github/workflows/codeql.yml) | manual (was weekly+PR) | C# + JS/TS security scan |
| [`deploy-azure.yml`](../.github/workflows/deploy-azure.yml) | manual (was tag `v*`) | build Docker → push GHCR → bicep apply; **input `tag` required** |
| [`deploy-cf-workers.yml`](../.github/workflows/deploy-cf-workers.yml) | manual (was push main + `edge/**`) | typecheck + `wrangler deploy --env production` |

This doc focuses on the **deploy-*** workflows — the `ci.yml` / `codeql.yml` need no extra setup.

---

## 1. Azure OIDC federated credential (preferred over service principal secret)

OIDC means GitHub Actions exchanges a short-lived token with Azure AD instead of storing a service principal secret in GitHub. This is **the recommended pattern for 2024+** — no secret rotation, no secret leakage risk.

### 1a. Create an App Registration

```bash
az ad app create --display-name "shorturl-github-deploy" \
  --query "{appId: appId, id: id}"
```

Note both `appId` (= AZURE_CLIENT_ID) and `id` (object id, used in next step).

### 1b. Add federated credential

```bash
APP_OBJECT_ID="<id from 1a>"
GITHUB_ORG="<your github username or org>"
GITHUB_REPO="ShortUrl"

az ad app federated-credential create \
  --id $APP_OBJECT_ID \
  --parameters '{
    "name": "github-actions-deploy-azure",
    "issuer": "https://token.actions.githubusercontent.com",
    "subject": "repo:'$GITHUB_ORG'/'$GITHUB_REPO':ref:refs/tags/v*",
    "audiences": ["api://AzureADTokenExchange"],
    "description": "GitHub Actions deploys on v* tags"
  }'
```

> The `subject` controls which workflow context can use this credential.
> `ref:refs/tags/v*` allows any `v*` tag push from `main`.
> Tighten further to a specific environment if you have one (`environment:production`).

### 1c. Create service principal & grant Contributor on resource group

```bash
APP_ID="<appId from 1a>"
RG="shorturl-rg"

# Service principal (the actual identity Azure uses)
az ad sp create --id $APP_ID

# Resource group must already exist
az group create -n $RG -l eastus

# Grant Contributor scoped to that RG only (least privilege)
az role assignment create \
  --role "Contributor" \
  --assignee $APP_ID \
  --scope "/subscriptions/$(az account show --query id -o tsv)/resourceGroups/$RG"
```

### 1d. Capture IDs for GitHub secrets

```bash
echo "AZURE_CLIENT_ID=$APP_ID"
echo "AZURE_TENANT_ID=$(az account show --query tenantId -o tsv)"
echo "AZURE_SUBSCRIPTION_ID=$(az account show --query id -o tsv)"
echo "AZURE_RESOURCE_GROUP=$RG"
```

---

## 2. Cloudflare API token

For `deploy-cf-workers.yml`:

1. Go to <https://dash.cloudflare.com/profile/api-tokens>
2. Click **Create Token** → **Edit Cloudflare Workers** template
3. Account Resources: **Include → All accounts** (or a specific one)
4. Zone Resources: **Include → All zones from an account** (only if attaching custom domain)
5. Create → copy the token value

You also need:
- `CLOUDFLARE_ACCOUNT_ID` — find in Cloudflare dashboard right sidebar of any zone, or `https://dash.cloudflare.com/<account-id>/` URL.

---

## 3. GitHub repository secrets

In your GitHub repo: **Settings → Secrets and variables → Actions → New repository secret**.

### Required for `deploy-azure.yml`

| Secret | Value |
|---|---|
| `AZURE_CLIENT_ID` | from step 1d |
| `AZURE_TENANT_ID` | from step 1d |
| `AZURE_SUBSCRIPTION_ID` | from step 1d |
| `AZURE_RESOURCE_GROUP` | from step 1d (e.g. `shorturl-rg`) |
| `DATABASE_CONNECTION_STRING` | Neon connection string |
| `REDIS_CONNECTION_STRING` | Upstash connection string with `abortConnect=False` |
| `JWT_SIGNING_KEY` | base64 32 bytes — **same value as CF Workers `JWT_SIGNING_KEY`** |
| `GOOGLE_CLIENT_ID` | Google OAuth client id |
| `GOOGLE_CLIENT_SECRET` | Google OAuth client secret |
| `GATEWAY_SECRET` | base64 — **same value as CF Workers `GATEWAY_SHARED_SECRET`** |
| `SHORTURL_SECRET_KEY` | AES master key, base64 32 bytes |

### Required for `deploy-cf-workers.yml`

| Secret | Value |
|---|---|
| `CLOUDFLARE_API_TOKEN` | from step 2 |
| `CLOUDFLARE_ACCOUNT_ID` | from step 2 |

> Cloudflare worker secrets (`JWT_SIGNING_KEY`, `GATEWAY_SHARED_SECRET`) are **not** in GitHub —
> they're set directly on the Worker via `wrangler secret put --env production` once,
> then they live in Cloudflare's secret store.

### Optional repository variables

`Settings → Secrets and variables → Actions → Variables`:

| Variable | Default | Notes |
|---|---|---|
| `ALLOWED_HOSTS` | `shorturl.example.com` | Set to your real domain (P3-Sec-03) |

---

## 4. First deployment

### Azure (origin)

Manual dispatch (only mode currently):

1. Push your image tag locally for traceability (no auto-trigger):
   ```bash
   git tag v1.0.0
   git push origin v1.0.0
   ```
2. **Actions tab → Deploy origin to Azure → Run workflow** → enter `tag: v1.0.0` → Run.

### Cloudflare Workers (gateway)

Set CF-side secrets first (one-time):

```bash
cd edge/cf-workers-gateway
npm run secret:put:prod JWT_SIGNING_KEY        # paste same value as GitHub secret JWT_SIGNING_KEY
npm run secret:put:prod GATEWAY_SHARED_SECRET  # paste same value as GitHub secret GATEWAY_SECRET
```

Then **Actions tab → Deploy gateway to Cloudflare Workers → Run workflow** to ship.
(Auto-trigger on `edge/**` push was disabled to save Actions minutes — see top
of this doc.)

---

## 5. Manual rollback

### Azure

```bash
az containerapp revision list -n shorturl-api -g shorturl-rg -o table
az containerapp ingress traffic set \
  -n shorturl-api -g shorturl-rg \
  --revision-weight <good-revision>=100
```

### CF Workers

```bash
cd edge/cf-workers-gateway
wrangler rollback --env production
```

---

## 6. Secret rotation

When rotating `JWT_SIGNING_KEY` or `GATEWAY_SECRET`, **update both sides simultaneously**
or you'll get downtime:

1. Update the value in GitHub Secrets (Azure side)
2. Update the value in CF Workers (`npm run secret:put:prod ...`)
3. Re-trigger both deploys (manual dispatch from Actions tab — push triggers are off)

For the gateway secret specifically, expect a brief 403 window during the rollout while one
side has the new value and the other has the old. For staging, this is usually acceptable;
for production zero-downtime rotation, do a "two-secret" rollout (origin accepts both old &
new for one deploy cycle) — this is **not** implemented in P3.6.1, can be added later.

---

## Related docs

- [Origin deployment guide](deploy-azure.md) — manual `az deployment group create`
- [Bicep parameter reference](../deploy/azure/README.md)
- [CF Workers gateway](../edge/cf-workers-gateway/README.md)
