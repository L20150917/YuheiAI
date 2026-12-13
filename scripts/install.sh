#!/usr/bin/env bash
# YuheiAI — one-step installer for Linux and macOS.
# Builds a self-contained binary from source and links it into a directory on your PATH.
#
#   ./scripts/install.sh              -> installs to ~/.local/bin
#   PREFIX=/usr/local ./scripts/install.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PREFIX="${PREFIX:-$HOME/.local}"

OS="$(uname -s)"
ARCH="$(uname -m)"

case "$OS" in
  Linux)
    case "$ARCH" in
      x86_64|amd64) RID="linux-x64" ;;
      aarch64|arm64) RID="linux-arm64" ;;
      *) echo "error: unsupported Linux arch: $ARCH" >&2; exit 1 ;;
    esac
    ;;
  Darwin)
    case "$ARCH" in
      x86_64) RID="osx-x64" ;;
      arm64)  RID="osx-arm64" ;;
      *) echo "error: unsupported macOS arch: $ARCH" >&2; exit 1 ;;
    esac
    ;;
  *)
    echo "error: this script supports Linux and macOS only" >&2
    exit 1
    ;;
esac

echo "==> target: $RID"

command -v dotnet >/dev/null 2>&1 || {
  echo "error: dotnet SDK 8.0+ is required to build from source." >&2
  echo "       macOS : brew install --cask dotnet-sdk" >&2
  echo "       Ubuntu: sudo apt install dotnet-sdk-8.0" >&2
  exit 1
}

dotnet publish "$ROOT/src/YuheiAI/YuheiAI.csproj" \
  -c Release \
  -r "$RID" \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=embedded \
  -o "$ROOT/dist/$RID"

mkdir -p "$PREFIX/bin"
install -m 0755 "$ROOT/dist/$RID/yuhei" "$PREFIX/bin/yuhei"

echo
echo "Installed: $PREFIX/bin/yuhei"
case ":$PATH:" in
  *":$PREFIX/bin:"*) ;;
  *) echo "Add it to PATH:  export PATH=\"$PREFIX/bin:\$PATH\"" ;;
esac
echo "Try:  yuhei --help"
