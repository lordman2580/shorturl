"""
Mint three role-scoped JWTs for local testing.

- Reads `Auth:SigningKey` from .NET User Secrets (UserSecretsId in csproj)
- Issues admin / free_user / paid_user tokens, each tied to a deterministic
  user UUID that matches `tools/seed-test-users.sql`.
- Pure stdlib — no `pip install` required.

Usage:
    python tools/mint-test-jwt.py            # 1 hour TTL
    python tools/mint-test-jwt.py --ttl 7200
"""

from __future__ import annotations

import argparse
import base64
import hashlib
import hmac
import json
import os
import sys
import time
import uuid
from pathlib import Path

USER_SECRETS_ID = "shorturl-api-dev-secrets"
ISSUER = "shorturl-api"
AUDIENCE = "shorturl-web"

# Deterministic UUIDs — keep in sync with tools/seed-test-users.sql.
USERS = {
    "admin":     uuid.UUID("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
    "free_user": uuid.UUID("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
    "paid_user": uuid.UUID("cccccccc-cccc-cccc-cccc-cccccccccccc"),
}


def secrets_path() -> Path:
    if os.name == "nt":
        base = Path(os.environ["APPDATA"]) / "Microsoft" / "UserSecrets"
    else:
        base = Path.home() / ".microsoft" / "usersecrets"
    return base / USER_SECRETS_ID / "secrets.json"


def load_signing_key() -> bytes:
    path = secrets_path()
    if not path.exists():
        sys.exit(f"User Secrets file not found at {path}\n"
                 f"Run: dotnet user-secrets set \"Auth:SigningKey\" \"<base64 key>\" "
                 f"--project src/ShortUrl.Api")
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    raw = data.get("Auth:SigningKey")
    if not raw:
        sys.exit("Auth:SigningKey not set in User Secrets.")
    return base64.b64decode(raw)


def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def mint(role: str, key: bytes, ttl: int) -> str:
    now = int(time.time())
    header = {"alg": "HS256", "typ": "JWT"}
    payload = {
        "sub":   str(USERS[role]),
        "role":  role,
        "email": f"{role}@test.local",
        "iss":   ISSUER,
        "aud":   AUDIENCE,
        "iat":   now,
        "nbf":   now,
        "exp":   now + ttl,
        "jti":   str(uuid.uuid4()),
    }
    h = b64url(json.dumps(header,  separators=(",", ":")).encode())
    p = b64url(json.dumps(payload, separators=(",", ":")).encode())
    sig = hmac.new(key, f"{h}.{p}".encode(), hashlib.sha256).digest()
    return f"{h}.{p}.{b64url(sig)}"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ttl", type=int, default=3600,
                        help="Token TTL in seconds (default 3600)")
    parser.add_argument("--role", choices=list(USERS.keys()),
                        help="Print ONLY this role's raw token (one line, no decoration). "
                             "Designed for piping into clipboard tools.")
    args = parser.parse_args()

    key = load_signing_key()

    if args.role:
        # Single-token mode — clean output for `| clip` / `| pbcopy` / shell substitution.
        print(mint(args.role, key, args.ttl), end="")
        return 0

    print(f"# Tokens valid for {args.ttl}s — paste into Scalar 'Authorize' panel.\n")
    for role in USERS:
        token = mint(role, key, args.ttl)
        print(f"## {role}")
        print(f"export TOKEN_{role.upper()}={token}")
        print(f"# user_id: {USERS[role]}\n")

    print("# In Scalar UI:")
    print("#   1. open http://localhost:5125/scalar/v1")
    print("#   2. click the 'Authorize' lock icon (top-right)")
    print("#   3. paste one of the tokens above (without the 'Bearer ' prefix)")
    print("#   4. all subsequent requests will carry Authorization: Bearer ...")
    print("\n# To copy a single token straight to clipboard (Windows):")
    print("#   python tools/mint-test-jwt.py --role admin | clip")
    print("# Then Ctrl+V into Scalar's Bearer Token field.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
