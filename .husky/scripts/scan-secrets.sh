#!/bin/sh
# Scan staged content for likely-plaintext secrets.
# Default mode  : runs `git diff --cached` and scans the added (+) lines.
# Test mode     : `scan-secrets.sh --stdin` — scans lines from stdin.
# Exit 0  : no secrets found.
# Exit 1  : at least one match printed; commit/push must be aborted.
#
# We avoid POSIX ERE backrefs (not portable across grep flavours) — instead
# the patterns just look for a quote followed by enough credential-shaped
# bytes. False positives are easier to whitelist than false negatives are
# to debug after a leak.

set -eu

PATTERN_FILE="$(mktemp -t scan-secrets.XXXXXX)"
trap 'rm -f "$PATTERN_FILE"' EXIT

cat > "$PATTERN_FILE" <<'EOF'
(^|[^A-Za-z0-9_])password[[:space:]]*=[[:space:]]*["'][A-Za-z0-9!@#$%^&*_-]{6,}
(^|[^A-Za-z0-9_])api[_-]?key[[:space:]]*[:=][[:space:]]*["'][A-Za-z0-9_-]{16,}
(^|[^A-Za-z0-9_])client[_-]?secret[[:space:]]*[:=][[:space:]]*["'][A-Za-z0-9_/+-]{16,}
Bearer[[:space:]]+eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}
AKIA[0-9A-Z]{16}
AIza[0-9A-Za-z_-]{35}
EOF

# Allow-list lines containing these markers (placeholders + safe templates +
# xUnit / NUnit data-driven fixtures + explicit `nosec` opt-in).
ALLOW_RE='__SET_VIA_USER_SECRETS__|enc:|REPLACE_ME|YOUR_SECRET|EXAMPLE_|\[InlineData|nosec'

scan_lines() {
  hits=0
  while IFS= read -r line; do
    if printf '%s' "$line" | grep -qE "$ALLOW_RE"; then
      continue
    fi
    if printf '%s' "$line" | grep -qEf "$PATTERN_FILE"; then
      printf 'BLOCKED: %s\n' "$line"
      hits=$((hits + 1))
    fi
  done
  return $hits
}

if [ "${1:-}" = "--stdin" ]; then
  output=$(scan_lines || true)
else
  diff_output=$(git diff --cached -U0 --diff-filter=ACMR -- ':!*.md' ':!*.lock' ':!Setup Env/**' 2>/dev/null || true)
  if [ -z "$diff_output" ]; then
    exit 0
  fi
  added_lines=$(printf '%s\n' "$diff_output" | grep -E '^\+[^+]' | sed 's/^+//' || true)
  output=$(printf '%s\n' "$added_lines" | scan_lines || true)
fi

if [ -n "$output" ]; then
  echo "Pre-commit secret scan failed. Move secrets to User Secrets / ENV / Key Vault."
  echo "$output" | sed 's/^/  /'
  exit 1
fi
exit 0
