#!/usr/bin/env bash
# Rilis RAJAWALI ke server: test → publish → migrate → ganti versi → restart → cek kesehatan.
# Bila /healthz tidak sehat dalam 30 detik, versi sebelumnya dipulihkan otomatis (rollback).
#
# Dipakai job "deploy" GitHub Actions (runner self-hosted di server ini) dan bisa dijalankan manual
# dari akar repo:  bash deploy/terbitkan.sh
#
# Variabel opsional:
#   DEPLOY_DIR  folder yang dijalankan systemd      (bawaan /home/restart/rajawali/publish)
#   ENV_FILE    berkas rahasia (DATABASE_URL, dll.) (bawaan /home/restart/rajawali/.env)
#   SERVICE     unit systemd aplikasi               (bawaan rajawali-web)
#   HEALTH_URL  alamat cek kesehatan                (bawaan http://127.0.0.1:3960/healthz)
#   SKIP_TESTS=1  lewati unit test (CI sudah menjalankannya)
set -euo pipefail

SRC="$(cd "$(dirname "$0")/.." && pwd)"
TARGET="${DEPLOY_DIR:-/home/restart/rajawali/publish}"
ENV_FILE="${ENV_FILE:-/home/restart/rajawali/.env}"
SERVICE="${SERVICE:-rajawali-web}"
HEALTH_URL="${HEALTH_URL:-http://127.0.0.1:3960/healthz}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

cd "$SRC"
VERSI="$(git rev-parse --short HEAD 2>/dev/null || echo manual)"
echo "▶ Rilis $VERSI dari $SRC ke $TARGET"

if [ "${SKIP_TESTS:-0}" != 1 ]; then
  dotnet test tests/Rajawali.Tests -c Release --nologo -v q
fi

BUILD="$(mktemp -d)"
trap 'rm -rf "$BUILD"' EXIT
dotnet publish src/Rajawali.Web -c Release -o "$BUILD" --nologo -v q
echo "$VERSI" > "$BUILD/VERSION"

# Skema dari commit yang sedang dirilis (db/schema.sql di $SRC), idempoten.
set -a; . "$ENV_FILE"; set +a
Logging__LogLevel__Default=Warning dotnet "$BUILD/Rajawali.Web.dll" migrate

PREV="${TARGET}.prev"
rm -rf "$PREV"
if [ -d "$TARGET" ]; then cp -a "$TARGET" "$PREV"; fi
mkdir -p "$TARGET"
rsync -a --delete "$BUILD/" "$TARGET/"
sudo -n systemctl restart "$SERVICE"

for _ in $(seq 1 30); do
  if curl -fs -o /dev/null "$HEALTH_URL"; then
    echo "✓ $SERVICE sehat — versi $(cat "$TARGET/VERSION")"
    exit 0
  fi
  sleep 1
done

echo "✗ $HEALTH_URL tidak sehat setelah 30 detik — memulihkan versi sebelumnya" >&2
if [ -d "$PREV" ]; then
  rsync -a --delete "$PREV/" "$TARGET/"
  sudo -n systemctl restart "$SERVICE"
  sleep 3
  curl -fs -o /dev/null "$HEALTH_URL" && echo "↩ rollback berhasil — versi $(cat "$TARGET/VERSION" 2>/dev/null || echo lama)" >&2
fi
exit 1
