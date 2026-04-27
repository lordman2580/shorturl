# Deployment

ShortUrl supports three environments:

| Environment | Role | Notes |
|---|---|---|
| Local | full stack | `dotnet run` + Setup Env compose files (Postgres / Redis / Seq) |
| Azure Container Apps | origin (.NET API) | free tier; pairs with Neon Postgres + Upstash Redis for $0 cost |
| Cloudflare Workers | API gateway | JWT verify + rate limit + `X-Gateway-Secret` injection; proxies to ACA origin |

## Quick links

| Task | Doc |
|---|---|
| Deploy origin to Azure | [`docs/deploy-azure.md`](../docs/deploy-azure.md) (operator guide) |
| Bicep parameter reference | [`deploy/azure/README.md`](azure/README.md) |
| Deploy gateway to CF | [`edge/cf-workers-gateway/README.md`](../edge/cf-workers-gateway/README.md) |
| Secrets (local dev) | [`docs/secrets-setup.md`](../docs/secrets-setup.md) |
| OAuth setup | [`docs/auth-setup.md`](../docs/auth-setup.md) |
| Custom domain / DNS | [`docs/custom-domain-setup.md`](../docs/custom-domain-setup.md) |
| CI/CD setup (GitHub Actions) | [`docs/cicd-setup.md`](../docs/cicd-setup.md) |

## Deployment order (first-time)

1. **External services** — Neon Postgres + Upstash Redis (Step 1 of `deploy-azure.md`)
2. **Generate secrets** — JWT signing key, gateway secret, AES master key (Step 3)
3. **Build & push image** — Docker build → `ghcr.io` / Docker Hub / ACR (Step 2)
4. **Deploy origin** — bicep apply, capture `originFqdn` (Step 5)
5. **Deploy gateway** — wire `ORIGIN_URL` + secrets, `wrangler deploy` (Step 6)
6. **Verify** — health endpoints + gateway path (Step 7)
7. **Custom domain** — point DNS to CF Workers (P3.5)
8. **Security hardening** — implement P3.6 items in app code

> Steps 1-7 reach a working public deployment. Step 8 hardens it; until those land, the
> deployment runs with placeholder defaults — fine for staging / dev probing, **not safe to
> publicly announce**.
