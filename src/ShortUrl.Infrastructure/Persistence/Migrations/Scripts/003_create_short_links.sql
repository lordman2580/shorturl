-- 003_create_short_links.sql
-- Main short URL records.

CREATE TABLE IF NOT EXISTS short_links (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL UNIQUE,
    original_url TEXT NOT NULL,
    owner_id UUID NULL REFERENCES users(id) ON DELETE SET NULL,
    is_custom BOOLEAN NOT NULL DEFAULT FALSE,
    expires_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_short_links_owner
    ON short_links(owner_id) WHERE owner_id IS NOT NULL;
CREATE INDEX IF NOT EXISTS ix_short_links_expires
    ON short_links(expires_at) WHERE expires_at IS NOT NULL;
