#!/usr/bin/env bash
# Pre-edit hook: runs before Claude edits a file.
# Workshop demo: announce the upcoming edit and block edits to protected paths.

set -euo pipefail

# Claude Code passes the hook payload on stdin as JSON.
payload="$(cat)"

# Extract the target file path (falls back to empty string).
file_path="$(printf '%s' "$payload" | python -c 'import json,sys;d=json.load(sys.stdin);print((d.get("tool_input") or {}).get("file_path",""))' 2>/dev/null || true)"

echo "[pre-edit] about to edit: ${file_path:-<unknown>}" >&2

case "$file_path" in
  */appsettings.Production.json|*/.env)
    echo "[pre-edit] refusing to edit protected file: $file_path" >&2
    exit 2  # non-zero blocks the tool call
    ;;
esac

exit 0
