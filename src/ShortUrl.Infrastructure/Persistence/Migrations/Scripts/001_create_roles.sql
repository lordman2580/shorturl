-- 001_create_roles.sql
-- Roles table + seed for the three fixed roles.
-- Role UUIDs are stable across all environments and match
-- ShortUrl.Domain.Constants.RoleConstants.

CREATE TABLE IF NOT EXISTS roles (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    display_name TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

INSERT INTO roles (id, name, display_name) VALUES
    ('00000000-0000-0000-0000-000000000001', 'admin',     'Administrator'),
    ('00000000-0000-0000-0000-000000000002', 'free_user', 'Free User'),
    ('00000000-0000-0000-0000-000000000003', 'paid_user', 'Paid User')
ON CONFLICT (name) DO UPDATE SET display_name = EXCLUDED.display_name;
