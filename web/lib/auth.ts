import type { AuthState, AuthTokens, AuthUser, DemoUser } from "./types";

const STORAGE_KEY = "shorturl-auth";

function apiBaseUrl(): string {
  return process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/$/, "") || "http://localhost:5125";
}

/** Hydrate auth state from localStorage on first client render. */
export function loadAuth(): AuthState {
  if (typeof window === "undefined") return { user: null, tokens: null };
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return { user: null, tokens: null };
    const parsed = JSON.parse(raw) as AuthState;
    if (!parsed.tokens || !parsed.user) return { user: null, tokens: null };
    return parsed;
  } catch {
    return { user: null, tokens: null };
  }
}

export function saveAuth(state: AuthState): void {
  if (typeof window === "undefined") return;
  try {
    if (state.user && state.tokens) {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
    } else {
      window.localStorage.removeItem(STORAGE_KEY);
    }
  } catch {
    /* private mode — fail silently */
  }
}

/** Helper to attach Bearer auth on outgoing requests. */
export function authHeader(state: AuthState | null): Record<string, string> {
  if (!state?.tokens?.accessToken) return {};
  return { Authorization: `Bearer ${state.tokens.accessToken}` };
}

// ---------- backend calls ----------

type DevSignInResponse = {
  accessToken: string;
  expiresAt: string;
  role: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  userSubject: string;
  userEmail: string;
};

/**
 * POST /auth/dev/sign-in (Development only). Mints fresh access + refresh
 * for the supplied demo user and returns a fully-populated AuthState.
 *
 * Throws on network / non-2xx so the modal can show a friendly error; the
 * caller is the modal "demo user" tab and is allowed to surface the error.
 */
export async function devSignIn(profile: DemoUser): Promise<AuthState> {
  const resp = await fetch(`${apiBaseUrl()}/auth/dev/sign-in`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      userId: profile.id,
      displayName: profile.name,
      email: profile.mail,
      role: profile.role ?? "free_user",
    }),
  });
  if (!resp.ok) {
    const text = await resp.text().catch(() => "");
    throw new Error(`dev sign-in failed: ${resp.status} ${text}`);
  }
  const body = (await resp.json()) as DevSignInResponse;

  const user: AuthUser = {
    id: profile.id,
    name: profile.name,
    mail: body.userEmail || profile.mail,
    avatar: profile.avatar,
    subject: body.userSubject,
    role: body.role,
  };
  const tokens: AuthTokens = {
    accessToken: body.accessToken,
    accessExpiresAt: body.expiresAt,
    refreshToken: body.refreshToken,
    refreshExpiresAt: body.refreshTokenExpiresAt,
  };
  return { user, tokens };
}

/**
 * POST /auth/logout — fire-and-forget; we always wipe local state regardless of
 * the server response (logout-on-error is the safer default).
 */
export async function signOutAndForget(state: AuthState | null): Promise<void> {
  const refreshToken = state?.tokens?.refreshToken;
  if (refreshToken) {
    try {
      await fetch(`${apiBaseUrl()}/auth/logout`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ refreshToken }),
      });
    } catch {
      /* network error is OK — local clear still wins */
    }
  }
  saveAuth({ user: null, tokens: null });
}
