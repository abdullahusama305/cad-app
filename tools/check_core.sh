#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
bash tools/dotnet.sh build tests/JoistDetailer.Specs/JoistDetailer.Specs.csproj --disable-build-servers -m:1 /p:UseSharedCompilation=false
bash tools/dotnet.sh tests/JoistDetailer.Specs/bin/Debug/net10.0/JoistDetailer.Specs.dll "$@"
