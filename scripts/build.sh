#!/usr/bin/env bash
# YuheiAI — build self-contained binaries for Linux and macOS.
# Usage: ./scripts/build.sh [all|linux|macos]
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJ="$ROOT/src/YuheiAI/YuheiAI.csproj"
TARGET="${1:-all}"

command -v dotnet >/dev/null 2>&1 || {
  echo "error: dotnet SDK not found. Install .NET 8+ from https://dot.net" >&2
  exit 1
}

publish() {
  local rid="$1"
  echo "==> publishing $rid"
  dotnet publish "$PROJ" \
    -c Release \
    -r "$rid" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:EnableCompressionInSingleFile=true \
    -p:DebugType=embedded \
    -o "$ROOT/dist/$rid"
}

case "$TARGET" in
  linux)
    publish linux-x64
    publish linux-arm64
    ;;
  macos)
    publish osx-x64
    publish osx-arm64
    ;;
  all)
    publish linux-x64
    publish linux-arm64
    publish osx-x64
    publish osx-arm64
    ;;
  *)
    echo "usage: $0 [all|linux|macos]" >&2
    exit 1
    ;;
esac

echo
echo "Done. Binaries are in $ROOT/dist/<rid>/yuhei"
