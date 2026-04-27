-- P3-Sec-09: short-lived access tokens (15 min) + long-lived rotating refresh tokens (30 days).
--
-- Stores SHA-256 of the plaintext token (never plaintext) so a DB leak doesn't
-- yield usable tokens. ValidateAndRotate revokes the consumed row and inserts
-- a fresh one (plaintext returned only at issuance). Replay of an already-
-- revoked token triggers RevokeAllForUser (defence against token theft).
CREATE TABLE refresh_tokens (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  token_hash TEXT NOT NULL UNIQUE,
  issued_at TIMESTAMPTZ NOT NULL DEFAULT now(),
  expires_at TIMESTAMPTZ NOT NULL,
  revoked_at TIMESTAMPTZ NULL
);

CREATE INDEX ix_refresh_tokens_user ON refresh_tokens(user_id);
CREATE INDEX ix_refresh_tokens_active ON refresh_tokens(expires_at)
  WHERE revoked_at IS NULL;
