export type ShortLink = {
  /** Display form without scheme: "shorturl.example.com/abc123". */
  short: string;
  /** Original URL with scheme. */
  long: string;
  /** Server-generated code (== suffix path of `short`). */
  slug: string;
  /** Unix milliseconds. */
  createdAt?: number;
};

export type Theme = "light" | "dark";

export type Phase = "idle" | "crunching" | "done";

/** Shape returned by `POST /api/links` from ShortUrl.Api. */
export type CreateShortLinkResponse = {
  code: string;
  originalUrl: string;
  createdAt: string;
  expiresAt: string | null;
  shortUrl: string;
};

/** Returned by `lib/api.ts` on non-201 paths so the UI can react gracefully. */
export type ShortenError =
  | { kind: "rate-limited"; retryAfterSeconds: number; detail?: string }
  | { kind: "validation"; detail: string }
  | { kind: "network"; detail: string }
  | { kind: "server"; status: number; detail: string };

/** Authenticated user state held in localStorage and React state. */
export type AuthUser = {
  /** Stable id chosen by the caller — for demo users this is the avatar slug ("jl", "rk", "vn"). */
  id: string;
  /** Display name shown in the menu / header pill. */
  name: string;
  /** Email used in the dropdown subtitle. */
  mail: string;
  /** 2-letter avatar text, lowercase. */
  avatar: string;
  /** Backend-side users.id Guid. */
  subject: string;
  /** Server-issued role: "admin" / "free_user" / "paid_user". */
  role: string;
};

/** What sign-in mutators must persist alongside the user. */
export type AuthTokens = {
  accessToken: string;
  accessExpiresAt: string;
  refreshToken: string;
  refreshExpiresAt: string;
};

export type AuthState = {
  user: AuthUser | null;
  tokens: AuthTokens | null;
};

/** Demo profiles surfaced in the sign-in modal "demo user" tab. */
export type DemoUser = {
  id: string;
  name: string;
  mail: string;
  avatar: string;
  /** Optional role override; defaults to free_user. */
  role?: "admin" | "free_user" | "paid_user";
};
