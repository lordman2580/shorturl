/**
 * P0 placeholder for per-IP rate limiting.
 *
 * P3: implement with Cloudflare's Rate Limiting API or a Durable Object.
 * For now this is a no-op so the gateway can be deployed end-to-end.
 */
export async function rateLimitByIp(_ip: string | null): Promise<boolean> {
  return true;
}
