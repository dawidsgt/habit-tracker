#!/usr/bin/env bash
# Post-edit hook: runs after Claude edits a file.
# Workshop demo: run a cheap check relevant to the file type.

set -euo pipefail

payload="$(cat)"
file_path="$(printf '%s' "$payload" | python -c 'import json,sys;d=json.load(sys.stdin);print((d.get("tool_input") or {}).get("file_path",""))' 2>/dev/null || true)"

echo "[post-edit] edited: ${file_path:-<unknown>}" >&2

case "$file_path" in
  *.cs)
    # Fast syntax check - build the project that owns the file.
    if command -v dotnet >/dev/null 2>&1; then
      echo "[post-edit] dotnet build (backend)..." >&2
      (cd "$(dirname "$0")/../.." && dotnet build backend/HabitTracker.Api/HabitTracker.Api.csproj --nologo -v quiet) || exit 2
    fi
    ;;
  *.py)
    if command -v python >/dev/null 2>&1; then
      echo "[post-edit] python -m py_compile $file_path" >&2
      python -m py_compile "$file_path" || exit 2
    fi
    ;;
esac

exit 0
