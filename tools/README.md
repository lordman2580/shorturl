# Dev Tools

Small helpers for local manual testing. Not shipped to production.

## `seed-test-users.sql`

Inserts three deterministic test users (one per role) so JWTs minted by
`mint-test-jwt.py` reference real `users.id` values and don't hit the
`short_links.owner_id` FK.

```bash
docker exec -i postgres-container psql -U postgres -d shorturl < tools/seed-test-users.sql
```

| Role | UUID | provider | subject |
|---|---|---|---|
| admin     | `aaaaaaaa-...-aaaaaaaaaaaa` | `test` | `admin` |
| free_user | `bbbbbbbb-...-bbbbbbbbbbbb` | `test` | `free` |
| paid_user | `cccccccc-...-cccccccccccc` | `test` | `paid` |

Idempotent (`ON CONFLICT (provider, subject) DO UPDATE`); safe to re-run.

## `mint-test-jwt.py`

Pure-stdlib Python (no `pip install`). Reads `Auth:SigningKey` from User
Secrets and prints three role-scoped JWTs.

```bash
python tools/mint-test-jwt.py            # 1 hour TTL
python tools/mint-test-jwt.py --ttl 7200 # 2 hours
```

Output is shell-safe `export TOKEN_ADMIN=...` lines you can copy-paste.

### Use in Scalar UI

1. Start API (F5 or `dotnet run --project src/ShortUrl.Api`)
2. Open <http://localhost:5125/scalar/v1>
3. Click the 🔒 **Authorize** icon (top-right)
4. Paste the token (no `Bearer ` prefix)
5. All subsequent calls send `Authorization: Bearer ...`

### Use in curl

```bash
curl http://localhost:5125/auth/me \
  -H "Authorization: Bearer $TOKEN_ADMIN"
```
