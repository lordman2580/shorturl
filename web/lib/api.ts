import type { AuthState, CreateShortLinkResponse, ShortenError } from "./types";
import { authHeader } from "./auth";

/**
 * Resolves the API base URL at runtime.
 *
 * - Production (Cloudflare Pages / Vercel): set `NEXT_PUBLIC_API_BASE_URL` to the
 *   public CF Workers gateway URL (NOT the Azure origin FQDN — going direct would
 *   bypass edge rate-limit / KV cache / X-Gateway-Secret).
 * - Local dev: defaults to `http://localhost:5125` to match the http profile in
 *   `src/ShortUrl.Api/Properties/launchSettings.json`. Override via `.env.local`
 *   if you launch with a different profile (e.g. https on 7218).
 */
function apiBaseUrl(): string {
  return process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/$/, "") || "http://localhost:5125";
}

export type ShortenResult =
  | { ok: true; value: CreateShortLinkResponse }
  | { ok: false; error: ShortenError };

/**
 * Calls `POST /api/links` and maps every observable failure into a typed
 * `ShortenError`. Never throws — the UI renders all paths from the result.
 *
 * `auth` is optional: passing a signed-in `AuthState` attaches a Bearer header
 * so the backend treats the call as that role (lifting Anonymous's 1/hr cap
 * into the role's quota). Anonymous (no auth) still works.
 */
export async function createShortLink(
  originalUrl: string,
  auth: AuthState | null = null,
): Promise<ShortenResult> {
  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl()}/api/links`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        ...authHeader(auth),
      },
      body: JSON.stringify({ originalUrl, customAlias: null, expiresAt: null }),
    });
  } catch (err) {
    return { ok: false, error: { kind: "network", detail: (err as Error).message } };
  }

  if (response.status === 201) {
    const value = (await response.json()) as CreateShortLinkResponse;
    return { ok: true, value };
  }

  if (response.status === 429) {
    const retryAfterHeader = response.headers.get("Retry-After");
    const retryAfterSeconds = retryAfterHeader ? Math.max(1, parseInt(retryAfterHeader, 10) || 1) : 30;
    const detail = await safeReadProblemDetail(response);
    return { ok: false, error: { kind: "rate-limited", retryAfterSeconds, detail } };
  }

  if (response.status === 400) {
    const detail = await safeReadProblemDetail(response);
    return { ok: false, error: { kind: "validation", detail: detail ?? "Invalid URL." } };
  }

  // 401 / 403 / 5xx — surface the status; we shouldn't hit 401 on POST /api/links
  // (anonymous is allowed) so it's a config drift signal.
  const detail = await safeReadProblemDetail(response);
  return {
    ok: false,
    error: { kind: "server", status: response.status, detail: detail ?? response.statusText },
  };
}

/** Best-effort RFC 7807 ProblemDetails extractor — never throws. */
async function safeReadProblemDetail(response: Response): Promise<string | undefined> {
  try {
    const ct = response.headers.get("Content-Type") ?? "";
    if (!ct.includes("json")) return undefined;
    const body = (await response.json()) as { detail?: string; title?: string };
    return body.detail ?? body.title;
  } catch {
    return undefined;
  }
}

/**
 * Strip the scheme from a full URL so the UI can display it as `host/code`.
 * Falls back to the raw URL if it isn't parseable.
 */
export function stripScheme(url: string): string {
  try {
    const u = new URL(url);
    return `${u.host}${u.pathname}`.replace(/\/$/, "");
  } catch {
    return url.replace(/^https?:\/\//, "");
  }
}
