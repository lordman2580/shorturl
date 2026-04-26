/**
 * Per-IP rate limiter for the gateway.
 *
 * Strategy: in-isolate fixed window. Each IP keeps a (count, resetAt) bucket
 * inside a module-scoped Map. Cheap, no external dependencies, works on
 * Cloudflare's free plan (Workers Rate Limiting binding requires Paid).
 *
 * Trade-offs (documented in README):
 *   - Each Worker isolate has its own Map → quota is per-isolate, not global.
 *     Multiple isolates on the same colo will each enforce the limit
 *     independently, so effective quota is `limit × isolateCount`.
 *   - Map is wiped when the isolate is recycled (deploy / scale event).
 *   - For accurate global limits move to a Durable Object or
 *     env.RATE_LIMITER (Workers Paid). The interface is intentionally narrow
 *     so swapping is mechanical.
 */

export type RateLimitOptions = {
  /** Max requests allowed per IP per window. */
  limit: number;
  /** Window length in seconds. */
  windowSeconds: number;
};

export const DEFAULT_LIMIT: RateLimitOptions = {
  limit: 100,
  windowSeconds: 60,
};

type Bucket = { count: number; resetAt: number };

const buckets = new Map<string, Bucket>();

export type RateLimitDecision = {
  allowed: boolean;
  /** Seconds until the bucket resets — surfaced as Retry-After when blocked. */
  retryAfterSeconds: number;
};

export function rateLimitByIp(
  ip: string | null,
  opts: RateLimitOptions = DEFAULT_LIMIT,
  now: number = Date.now(),
): RateLimitDecision {
  // Without an IP we can't partition; fail open so smoke checks still work.
  if (!ip) {
    return { allowed: true, retryAfterSeconds: 0 };
  }

  const existing = buckets.get(ip);
  const windowMs = opts.windowSeconds * 1000;

  if (!existing || now >= existing.resetAt) {
    buckets.set(ip, { count: 1, resetAt: now + windowMs });
    return { allowed: true, retryAfterSeconds: 0 };
  }

  existing.count += 1;
  if (existing.count > opts.limit) {
    const retry = Math.max(1, Math.ceil((existing.resetAt - now) / 1000));
    return { allowed: false, retryAfterSeconds: retry };
  }
  return { allowed: true, retryAfterSeconds: 0 };
}

/** Test-only: clear all buckets. Not exported via barrel. */
export function _resetForTests() {
  buckets.clear();
}
