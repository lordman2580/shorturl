import { jwtVerify, importJWK, type JWTPayload } from 'jose';
import type { Env, AuthenticatedClaims } from './types';

/**
 * Verifies a Bearer JWT against the same HMAC key the origin uses to sign.
 * Returns null when missing/invalid (callers decide whether anonymous is allowed).
 *
 * P0: skeleton implementation — returns null on any error.
 * P1: surface errors as structured responses for telemetry.
 */
export async function verifyBearerToken(
  authorizationHeader: string | null,
  env: Env,
): Promise<AuthenticatedClaims | null> {
  if (!authorizationHeader?.startsWith('Bearer ')) return null;
  const token = authorizationHeader.slice('Bearer '.length).trim();
  if (!token) return null;

  try {
    const keyBytes = base64ToBytes(env.JWT_SIGNING_KEY);
    const key = await importJWK(
      { kty: 'oct', k: bytesToBase64Url(keyBytes), alg: 'HS256' },
      'HS256',
    );
    const { payload } = await jwtVerify(token, key, {
      issuer: env.JWT_ISSUER,
      audience: env.JWT_AUDIENCE,
    });
    return shapeClaims(payload);
  } catch {
    return null;
  }
}

function shapeClaims(payload: JWTPayload): AuthenticatedClaims | null {
  if (!payload.sub) return null;
  const role = payload['role'];
  return {
    sub: payload.sub,
    email: typeof payload['email'] === 'string' ? (payload['email'] as string) : undefined,
    role: isRole(role) ? role : undefined,
  };
}

function isRole(v: unknown): v is AuthenticatedClaims['role'] {
  return v === 'admin' || v === 'free_user' || v === 'paid_user';
}

function base64ToBytes(b64: string): Uint8Array {
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
}

function bytesToBase64Url(bytes: Uint8Array): string {
  let bin = '';
  for (const b of bytes) bin += String.fromCharCode(b);
  return btoa(bin).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}
