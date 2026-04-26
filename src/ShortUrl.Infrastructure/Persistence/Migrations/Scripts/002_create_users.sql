-- 002_create_users.sql
-- Users (OAuth identities). Default role = free_user.

CREATE TABLE IF NOT EXISTS users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    provider TEXT NOT NULL,
    subject TEXT NOT NULL,
    email TEXT,
    role_id UUID NOT NULL REFERENCES roles(id)
        DEFAULT '00000000-0000-0000-0000-000000000002',
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (provider, subject)
);

CREATE INDEX IF NOT EXISTS ix_users_role ON users(role_id);
CREATE INDEX IF NOT EXISTS ix_users_email ON users(email) WHERE email IS NOT NULL;
