# ShortUrl Web (Next.js + TypeScript)

Frontend for ShortUrl — a single-screen, developer-focused URL shortener landing
page built with **Next.js 14 (App Router)**, **React 18**, and **TypeScript (strict)**.

Sourced from a Claude Design handoff bundle; the visual aesthetic and component
shape come from the design, the **API integration** is wired against this repo's
.NET 9 backend (`src/ShortUrl.Api`).

## Stack

- Next.js 14 (App Router, RSC) + React 18 + TypeScript strict
- `next/font` for Inter, JetBrains Mono, Newsreader (italic accent)
- Plain CSS with CSS custom properties (light/dark theming)
- Zero runtime dependencies beyond `next` / `react` / `react-dom`

## Layout

```
web/
├── app/
│   ├── globals.css          # all styles + theme tokens (light/dark)
│   ├── layout.tsx           # root layout, font loading, <html data-theme>
│   └── page.tsx             # renders <Shortener />
├── components/
│   ├── GlyphQR.tsx          # deterministic QR-style preview glyph
│   ├── Shortener.tsx        # main hero + shorten flow ("use client")
│   └── TweaksPanel.tsx      # floating tweaks panel (theme toggle)
├── lib/
│   ├── api.ts               # fetch wrapper for POST /api/links
│   ├── types.ts             # ShortLink, Theme, Phase, ShortenError
│   └── url.ts               # validation, slug, sample URLs
├── .env.local.example
├── next.config.js
├── package.json
└── tsconfig.json
```

## Run locally

```bash
cd web
cp .env.local.example .env.local      # adjust if API runs elsewhere
npm install
npm run dev                            # http://localhost:3000
```

In a separate terminal, run the backend (one-time deps + API):

```bash
docker run -d --rm --name shorturl-postgres -p 5432:5432 \
  -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=shorturl \
  postgres:16-alpine
docker run -d --rm --name shorturl-redis -p 6379:6379 redis:7-alpine
dotnet run --project src/ShortUrl.Api
```

(Or open the repo in VS Code and run task `deps: up (postgres + redis + seq)`.)

The `<Shortener />` component calls `POST /api/links` against the URL in
`NEXT_PUBLIC_API_BASE_URL` (defaults to `http://localhost:5125` — matches the
`http` profile in `src/ShortUrl.Api/Properties/launchSettings.json`).

## Build

```bash
npm run build
npm start
```

## Type check

```bash
npm run typecheck
```

## Environment variables

| Variable | Default | Purpose |
|---|---|---|
| `NEXT_PUBLIC_API_BASE_URL` | `http://localhost:5125` | Where `lib/api.ts` sends `POST /api/links`. **Must match `src/ShortUrl.Api/Properties/launchSettings.json` — the http profile listens on 5125, https on 7218.** In Production: the public CF Workers gateway URL — **NOT** the Azure origin FQDN (going direct bypasses edge protection). |

`NEXT_PUBLIC_*` is the only naming pattern that reaches the client bundle in
Next.js. Anything else stays server-side.

## Production behaviour

- Backend rate-limits anonymous IPs to **1 shorten per hour** (business layer)
  AND globally **1 request per 30 seconds** (P3.6.0). The UI surfaces both as
  a `429` with `Retry-After` and a friendly banner.
- `Auth:GatewaySecret` (P3-Sec-01) is enforced on all proxied requests in
  Production. The frontend doesn't carry the header — that's CF Workers'
  job. Make sure `NEXT_PUBLIC_API_BASE_URL` points to the gateway, not the
  origin.
- CORS: backend's `Public` policy is `AllowAnyOrigin` + `DisallowCredentials`
  so any origin can hit `/api/links` from a browser.

## Wiring details

- **Theme** is applied via `document.documentElement.dataset.theme` and
  CSS variables. Hydrated from `localStorage` (`shorturl-theme` key) or
  `prefers-color-scheme` on first paint.
- **Fonts** are loaded via `next/font/google` and exposed as CSS variables
  (`--font-inter`, `--font-mono`, `--font-serif`).
- **`GlyphQR`** renders a stylised, deterministic preview only — the real QR
  encoding happens at the backend (or wire `qrcode` here before shipping).
- **The shorten animation** runs concurrently with the `fetch` call. If the
  network is fast, the user sees the full crunch; if it's slow, the animation
  finishes and we wait for the API response. Total wait is `max(animation, api)`.

## Related docs

- Obsidian Repo `ShortUrl/08-Frontend-Web.md` — design spec and API contract
- Obsidian Repo `ShortUrl/14-Checkpoint-P4.md` — implementation checkpoint
- Obsidian Repo `ShortUrl/15-Checkpoint-P5.md` — deployment (Cloudflare Pages / Vercel)
