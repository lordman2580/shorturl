# Azure Container Apps deployment (skeleton)

> P0 ships only a placeholder bicep file. Full pipeline lands in P3.

## Prerequisites

- Azure CLI 2.60+ logged in (`az login`)
- Resource group `shorturl-rg` created
- Container registry (ACR or Docker Hub) with image
- External Postgres (Neon free tier recommended) + Redis (Upstash free tier)

## Apply (P3)

```bash
az deployment group create \
  --resource-group shorturl-rg \
  --template-file container-app.bicep \
  --parameters image=<registry>/shorturl-api:latest
```

## Secrets

Inject as Container Apps secrets, then bind to env vars in the bicep template:

- `Database__ConnectionString`
- `Redis__ConnectionString`
- `Auth__GoogleClientId`
- `Auth__GoogleClientSecret`
- `Auth__SigningKey`
- `SHORTURL_SECRET_KEY`

See [`docs/deploy-azure.md`](../../docs/deploy-azure.md) for full guide.
