#!/usr/bin/env bash
# Offline type-check for the mod sources.
# It compiles the mod against local API stubs, not against the real game
# assemblies. A green result proves the sources are syntactically valid and
# internally consistent; it does not replace an in-game NML compile.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OUT="$ROOT/tools/compile-check/bin"

if ! command -v mcs >/dev/null 2>&1; then
  echo "mcs not found. Install Mono (mono-mcs) first." >&2
  exit 1
fi

mkdir -p "$OUT"
mcs -target:library -langversion:Latest \
  -out:"$OUT/DivineGodMod.dll" \
  "$ROOT/tools/compile-check/stubs.cs" \
  "$ROOT"/DivineGodMod/*.cs

echo "compile-check OK: $OUT/DivineGodMod.dll"
