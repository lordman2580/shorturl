-- 007_seed_demo_user.sql
-- Seed the demo user shown by the frontend "demo user" sign-in button.
--
-- Identity is keyed by (provider="dev", subject="demo") so a subsequent
-- POST /auth/dev/sign-in with body { "userId": "demo", ... } upserts onto
-- this row instead of creating a new one. The fixed UUID lets tests assert
-- on a stable id; DemoUserConstants in ShortUrl.Domain mirrors these values.
--
-- ON CONFLICT keeps the script idempotent for any environment where DbUp's
-- schemaversions table has been reset but the row still exists.

INSERT INTO users (id, provider, subject, email, role_id) VALUES (
    '00000000-0000-0000-0000-000000000010',
    'dev',
    'demo',
    'demo@shorturl.local',
    '00000000-0000-0000-0000-000000000002'  -- free_user
)
ON CONFLICT (provider, subject) DO NOTHING;
