import type { KVNamespace } from '@cloudflare/workers-types';

/**
 * Optional edge KV cache for the redirect hot path.
 *
 * When `SHORTLINK_KV` binding is configured, GET /{code} first looks in KV;
 * a hit returns 302 directly from the worker (no origin round-trip). On
 * miss we fetch the origin and, if the origin returned a 302, write the
 * Location to KV with a configurable TTL so subsequent hits short-circuit.
 *
 * KV is eventually consistent globally; that's acceptable here because:
 *   - Short links are immutable (once created, original_url is fixed)
 *   - DELETE /api/links/{code} is rare and operators tolerate brief stale
 *     redirects (TTL bounds the staleness, default 5 min)
 */

const REDIRECT_TTL_SECONDS = 300; // 5 minutes
const KEY_PREFIX = 'redir:';

export async function tryServeFromKv(
  kv: KVNamespace | undefined,
  code: string,
): Promise<Response | null> {
  if (!kv) return null;
  const cached = await kv.get(KEY_PREFIX + code);
  if (!cached) return null;
  return Response.redirect(cached, 302);
}

export async function cacheRedirect(
  kv: KVNamespace | undefined,
  code: string,
  originResponse: Response,
): Promise<void> {
  if (!kv) return;
  if (originResponse.status !== 302 && originResponse.status !== 301) return;

  const location = originResponse.headers.get('Location');
  if (!location) return;

  // Skip http(s) prefix check would be wrong: any URL the origin chose to
  // 302 to is fair game (we trust origin, edge is just a cache).
  await kv.put(KEY_PREFIX + code, location, { expirationTtl: REDIRECT_TTL_SECONDS });
}
