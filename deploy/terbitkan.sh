#!/usr/bin/env bash
# Build rilis lalu restart layanan. Jalankan dari akar repo: bash deploy/terbitkan.sh
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet test tests/Rajawali.Tests --nologo -v q
dotnet publish src/Rajawali.Web -c Release -o publish --nologo -v q
dotnet publish/Rajawali.Web.dll migrate
sudo systemctl restart rajawali-web
sleep 2
curl -fsS -o /dev/null -w "rajawali-web: %{http_code}\n" http://127.0.0.1:3960/login
