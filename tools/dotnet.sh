#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_CLI_HOME="$ROOT/.tools/dotnet-home"
export NUGET_PACKAGES="$ROOT/.tools/nuget"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false
if [ -x "$ROOT/.tools/dotnet/dotnet" ]; then
    exec "$ROOT/.tools/dotnet/dotnet" "$@"
fi
exec dotnet "$@"
