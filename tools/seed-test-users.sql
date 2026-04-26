-- Three deterministic test users (dev only).
-- Run once after DbUp finishes the initial migration.
-- Run via:
--   docker exec -i postgres-container psql -U postgres -d shorturl < tools/seed-test-users.sql

INSERT INTO users (id, provider, subject, email, role_id) VALUES
  ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'test', 'admin', 'admin@test.local',
   '00000000-0000-0000-0000-000000000001'),
  ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'test', 'free',  'free@test.local',
   '00000000-0000-0000-0000-000000000002'),
  ('cccccccc-cccc-cccc-cccc-cccccccccccc', 'test', 'paid',  'paid@test.local',
   '00000000-0000-0000-0000-000000000003')
ON CONFLICT (provider, subject) DO UPDATE
  SET email   = EXCLUDED.email,
      role_id = EXCLUDED.role_id;

SELECT id, provider, subject, email, role_id FROM users WHERE provider = 'test' ORDER BY role_id;
