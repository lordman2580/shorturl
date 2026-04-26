# Contributing

Thanks for your interest! This project is intentionally small and individually
maintained. Bug reports and PRs are welcome.

## Development workflow

1. Fork → create a feature branch from `main`:
   ```
   feature/<topic>   # new feature
   fix/<topic>       # bug fix
   docs/<topic>      # docs only
   chore/<topic>     # tooling / refactor
   ```
2. Run `dotnet format` and `dotnet test` locally.
3. Open a PR to `main`. CI must pass (build, test, format check, CodeQL).

## Commit messages — Conventional Commits

Format: `<type>(<scope>): <subject>`

| type | use case |
|---|---|
| `feat` | new feature |
| `fix` | bug fix |
| `refactor` | refactor (no behavior change) |
| `perf` | performance |
| `test` | test only |
| `docs` | documentation |
| `build` | build / packaging |
| `ci` | CI/CD config |
| `chore` | misc |
| `style` | pure formatting |

**Scope** examples: `domain`, `app`, `infra`, `api`, `edge`, `db`, `auth`, `cache`, `ratelimit`, `deploy`.

Example:

```
feat(auth): add Google OAuth2 callback endpoint
fix(cache): correct redis cooldown timer reset
docs(plan): bump architecture doc to v1.50
```

## Code style

- C# 13 with `Nullable` enabled and `TreatWarningsAsErrors`.
- Follow `.editorconfig`.
- No `.Result`, `.Wait()`, or `async void` (event handlers excepted).
- All async methods accept `CancellationToken`.
- All SQL is parameterized.
- Endpoint methods stay ≤ 5 lines (delegate to a service).

## What we won't accept

- PRs containing plaintext secrets (use User Secrets / `enc:` provider).
- PRs that violate the acceptance criteria in the architecture plan.
- New functionality without tests.
- Splitting `HybridShortLinkCache` or `RedisCreateShortLinkRateLimiter` into
  multiple implementations — the design intent is one class with conditional
  dispatch.

## License

By contributing, you agree your work will be released under the [MIT License](LICENSE).
