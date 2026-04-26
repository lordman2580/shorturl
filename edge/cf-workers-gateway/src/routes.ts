import { Hono, type Context, type Next } from 'hono';
import type { Env, AuthenticatedClaims } from './types';
import { verifyBearerToken } from './auth';
import { rateLimitByIp } from './rate-limit';
import { tryServeFromKv, cacheRedirect } from './cache';

type Variables = {
  claims: AuthenticatedClaims | null;
  clientIp: string | null;
};

type AppContext = Context<{ Bindings: Env; Variables: Variables }>;

export function buildApp() {
  const app = new Hono<{ Bindings: Env; Variables: Variables }>();

  // ---- Global rate limit + claim resolution -------------------------------
  // We verify the JWT once per request (best-effort) and stash it so route
  // handlers can decide whether anonymous is acceptable. /health bypasses
  // the rate limit so orchestrator probes never get 429.
  app.use('*', async (c, next) => {
    const ip = c.req.header('CF-Connecting-IP') ?? null;
    c.set('clientIp', ip);

    if (c.req.path !== '/health') {
      const decision = rateLimitByIp(ip);
      if (!decision.allowed) {
        return new Response(
          JSON.stringify({
            type: 'https://tools.ietf.org/html/rfc6585#section-4',
            title: 'Too Many Requests',
            status: 429,
            detail: 'Edge rate limit exceeded.',
          }),
          {
            status: 429,
            headers: {
              'Content-Type': 'application/problem+json',
              'Retry-After': decision.retryAfterSeconds.toString(),
            },
          },
        );
      }
    }

    const claims = await verifyBearerToken(c.req.header('Authorization') ?? null, c.env);
    c.set('claims', claims);
    await next();
  });

  // ---- Public ------------------------------------------------------------
  app.get('/health', (c) => c.json({ status: 'ok', service: 'shorturl-gateway' }));

  // Anonymous redirect; KV fast-path if bound, otherwise proxy origin.
  app.get('/:code{[A-Za-z0-9]{1,16}}', async (c) => {
    const code = c.req.param('code');
    const cached = await tryServeFromKv(c.env.SHORTLINK_KV, code);
    if (cached) return cached;

    const originResp = await proxyToOrigin(c.req.raw, c.env);
    // Fire-and-forget cache write; never block the response on it.
    if (c.env.SHORTLINK_KV) {
      c.executionCtx.waitUntil(cacheRedirect(c.env.SHORTLINK_KV, code, originResp.clone()));
    }
    return originResp;
  });

  // POST /api/links — anonymous OR auth, both allowed (origin enforces quota).
  app.post('/api/links', (c) => proxyToOrigin(c.req.raw, c.env));

  // /auth/* — OAuth round-trip + /auth/me; cookies must be set on origin so
  // we just proxy. /auth/google/login is anonymous (initiates challenge);
  // /auth/me requires JWT but origin enforces it (we'd have to round-trip
  // the WWW-Authenticate header and adding a 401 short-circuit doesn't
  // save much given /auth/* are infrequent flows).
  app.all('/auth/*', (c) => proxyToOrigin(c.req.raw, c.env));

  // ---- Protected (JWT required at the edge) -------------------------------
  // For these we *short-circuit at the edge* with a 401 so a flood of
  // unauthenticated requests doesn't reach origin.
  app.get('/api/links/:code/stats', requireAuth, (c) => proxyToOrigin(c.req.raw, c.env));
  app.delete('/api/links/:code', requireAuth, (c) => proxyToOrigin(c.req.raw, c.env));

  app.notFound((c) =>
    c.json(
      {
        type: 'https://tools.ietf.org/html/rfc7231#section-6.5.4',
        title: 'Not Found',
        status: 404,
        instance: c.req.path,
      },
      404,
    ),
  );

  return app;
}

async function requireAuth(c: AppContext, next: Next): Promise<Response | void> {
  const claims = c.get('claims');
  if (!claims) {
    return new Response(
      JSON.stringify({
        type: 'https://tools.ietf.org/html/rfc7235#section-3.1',
        title: 'Unauthorized',
        status: 401,
        detail: 'Missing or invalid Bearer token.',
      }),
      {
        status: 401,
        headers: {
          'Content-Type': 'application/problem+json',
          'WWW-Authenticate': 'Bearer realm="shorturl"',
        },
      },
    );
  }
  await next();
}

async function proxyToOrigin(req: Request, env: Env): Promise<Response> {
  const url = new URL(req.url);
  const target = new URL(url.pathname + url.search, env.ORIGIN_URL);

  const headers = new Headers(req.headers);
  if (env.GATEWAY_SHARED_SECRET) {
    headers.set('X-Gateway-Secret', env.GATEWAY_SHARED_SECRET);
  }
  // Strip Cloudflare-internal headers that origin doesn't need.
  headers.delete('CF-Connecting-IP');
  headers.delete('CF-IPCountry');
  headers.delete('CF-Ray');
  headers.delete('CF-Visitor');

  const init: RequestInit = {
    method: req.method,
    headers,
    redirect: 'manual',
    body: req.method === 'GET' || req.method === 'HEAD' ? undefined : req.body,
  };
  return fetch(target.toString(), init);
}
