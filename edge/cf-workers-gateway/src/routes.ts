import { Hono } from 'hono';
import type { Env, AuthenticatedClaims } from './types';
import { verifyBearerToken } from './auth';
import { rateLimitByIp } from './rate-limit';

type Variables = {
  claims: AuthenticatedClaims | null;
};

export function buildApp() {
  const app = new Hono<{ Bindings: Env; Variables: Variables }>();

  app.use('*', async (c, next) => {
    const ip = c.req.header('CF-Connecting-IP') ?? null;
    const allowed = await rateLimitByIp(ip);
    if (!allowed) {
      return c.json({ title: 'Too Many Requests' }, 429);
    }

    const claims = await verifyBearerToken(c.req.header('Authorization') ?? null, c.env);
    c.set('claims', claims);
    await next();
  });

  app.get('/health', (c) => c.json({ status: 'ok' }));

  // Anonymous: redirect by short code — proxy to origin
  app.get('/:code{[A-Za-z0-9]+}', (c) => proxyToOrigin(c.req.raw, c.env, c.get('claims')));

  // /api/* and /auth/* — full proxy
  app.all('/api/*', (c) => proxyToOrigin(c.req.raw, c.env, c.get('claims')));
  app.all('/auth/*', (c) => proxyToOrigin(c.req.raw, c.env, c.get('claims')));

  app.notFound((c) => c.json({ title: 'Not Found' }, 404));
  return app;
}

async function proxyToOrigin(req: Request, env: Env, _claims: AuthenticatedClaims | null): Promise<Response> {
  const url = new URL(req.url);
  const target = new URL(url.pathname + url.search, env.ORIGIN_URL);

  const headers = new Headers(req.headers);
  if (env.GATEWAY_SHARED_SECRET) {
    headers.set('X-Gateway-Secret', env.GATEWAY_SHARED_SECRET);
  }

  const init: RequestInit = {
    method: req.method,
    headers,
    redirect: 'manual',
    body: req.method === 'GET' || req.method === 'HEAD' ? undefined : req.body,
  };
  return fetch(target.toString(), init);
}
