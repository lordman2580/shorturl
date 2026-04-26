# Deployment

ShortUrl supports three environments:

| Environment | Role | Notes |
|---|---|---|
| Local | full stack | `dotnet run` + Setup Env compose files |
| Azure Container Apps | origin (.NET API) | free tier with Neon Postgres + Upstash Redis |
| Cloudflare Workers | API Gateway | proxies to ACA origin |

See:

- [Azure deployment](azure/README.md)
- [CF Workers gateway](../edge/cf-workers-gateway/README.md)
- [Secrets setup](../docs/secrets-setup.md)
