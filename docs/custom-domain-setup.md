---
author: Yell Huang
date: 2026-04-27
version: 1.00
---

# Custom domain + DNS setup

How to attach a custom domain (e.g. `shorturl.example.com`) to the deployed gateway,
so users see a clean URL and the Azure origin stays hidden.

## Architecture after this is done

```
[User] https://shorturl.example.com  ─┐
                                      │  (CF DNS proxy → Worker route)
                                      ▼
                              [Cloudflare Workers gateway]
                                      │  (still proxies internally)
                                      ▼
                              https://shorturl-api.<env>.<region>.azurecontainerapps.io
                                      ↑
                              ⚠ This URL is NEVER announced publicly.
                              X-Gateway-Secret blocks direct access (P3.6.1)
```

## Prerequisites

- A domain you own (e.g. bought from Namecheap / Google Domains / etc.)
- Cloudflare account (same one used for Workers deploy)
- Gateway already deployed (`shorturl-gateway-prod.<your-account>.workers.dev` reachable)

## Step 1 — Add domain to Cloudflare

If your domain isn't already on Cloudflare:

1. Cloudflare dashboard → **Add a Site** → enter domain → free plan
2. CF gives you 2 nameservers (e.g. `clay.ns.cloudflare.com`, `nora.ns.cloudflare.com`)
3. At your registrar (Namecheap / Google Domains / etc.) → change nameservers to the CF ones
4. Wait for propagation (5 min – 24 hr; usually quick)

CF dashboard will show **Active** when ready.

## Step 2 — Attach Worker to subdomain

In Cloudflare dashboard:

1. **Workers & Pages** → **shorturl-gateway-prod** → **Settings** → **Triggers**
2. Click **Add Custom Domain**
3. Enter `shorturl.<your-domain>` (e.g. `shorturl.yell.dev`)
4. Click **Add Custom Domain**

Cloudflare automatically:
- Creates the DNS record (`AAAA shorturl.<domain> 100::`, proxied)
- Provisions a TLS certificate
- Routes traffic to the Worker

**Why a subdomain not the apex**: apex (root) records on CF require a paid plan for Worker
attachment. Subdomain is free.

## Step 3 — Verify

```bash
DOMAIN=shorturl.yell.dev

# DNS resolves
dig $DOMAIN +short
# Expect a Cloudflare anycast IP (104.x.x.x or similar)

# TLS works (CF auto-provisioned cert)
curl -I https://$DOMAIN/health
# Expect 200 with { "status": "ok" }

# Worker is actually reached (not just CF default page)
curl https://$DOMAIN/health
# Expect: { "status": "ok" } (from src/index.ts)
```

## Step 4 — Lock down direct origin access

The Azure origin URL (`shorturl-api.xxx.azurecontainerapps.io`) is still publicly resolvable
by default. Once **P3.6.1 (`X-Gateway-Secret` middleware)** is implemented, direct origin
requests get **403 Forbidden** unless they carry the secret. CF Workers injects this header
automatically; attackers calling the FQDN directly cannot.

**Until P3.6.1 lands**, treat the origin URL as a soft secret:
- ❌ Don't put it in public docs or README
- ❌ Don't reference it from a public CF page rule
- ✅ Reference only from internal docs / code that don't go to a public repo

After P3.6.1 the origin URL stops being security-sensitive — it just won't accept traffic
without the gateway secret.

## Step 5 — Update OAuth callback URL (if Google login is enabled)

The Google OAuth client must list every callback URL that handles the redirect. After
attaching the custom domain, add the new path:

1. <https://console.cloud.google.com/apis/credentials> → click the OAuth 2.0 Client
2. Under **Authorized redirect URIs**, add:
   - `https://shorturl.yell.dev/signin-google`
3. Save

> Do **not** remove the workers.dev URL yet — keep it for fallback testing for a release or two.

## Step 6 — Update bicep `allowedHosts` parameter

P3-Sec-03 requires `AllowedHosts` to list the public domain explicitly:

```bash
# Re-run deployment with the new domain
az deployment group create \
  --resource-group shorturl-rg \
  --template-file deploy/azure/container-app.bicep \
  --parameters @parameters.json \
  --parameters allowedHosts='shorturl.yell.dev'
```

Or update the GitHub repository variable `ALLOWED_HOSTS` and re-tag for redeploy.

## Step 7 — Update CHANGELOG / README with public URL

Once stable, the public URL can go in the project README's Quick Start section:

```markdown
## Try it
Public demo: <https://shorturl.yell.dev>
```

But never include the Azure origin FQDN.

## Multiple domains / staging

To run a staging gateway on `staging.shorturl.<domain>`:

1. Create a second Worker via a `[env.staging]` block in `wrangler.toml`
2. Attach `staging.shorturl.<domain>` to the staging Worker (Step 2 again)
3. Point staging at a separate Azure origin (separate `azure-deploy` workflow run with different env)

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `dig` returns no answer | Nameservers not yet pointing to CF | Wait for registrar propagation; retry in 5–30 min |
| Browser shows "Bad Gateway" | Worker not deployed yet | Check `wrangler deployments list --env production` |
| TLS error | CF cert not yet issued | Wait 1–2 minutes after attaching custom domain; CF auto-provisions |
| 400 Bad Host | `AllowedHosts` doesn't include new domain (P3-Sec-03) | Update bicep `allowedHosts` and redeploy origin |
| Google OAuth 400 redirect_uri_mismatch | Step 5 not done | Add new callback URL to Google OAuth client |

## Related

- [CF Workers gateway README](../edge/cf-workers-gateway/README.md)
- [Origin deployment](deploy-azure.md)
- [CI/CD setup](cicd-setup.md)
- Obsidian Repo `ShortUrl/13-Checkpoint-P3.md` — P3.5 + P3-Sec items
