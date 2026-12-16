#!/usr/bin/env bash
set -euo pipefail
dir=$(cd "$(dirname "$0")" && pwd)
root=$(bash "$dir/setup.sh")
export DOTNET_ROOT="$root"
export DOTNET_CLI_HOME="${E2N_CACHE_DIR:-/workspace/.e2n}/cli"
export NUGET_PACKAGES="$DOTNET_CLI_HOME/packages"
export NUGET_HTTP_CACHE_PATH="$DOTNET_CLI_HOME/http"
export NUGET_PLUGINS_CACHE_PATH="$DOTNET_CLI_HOME/plugins"
export TMPDIR="$DOTNET_CLI_HOME/tmp"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
for path in "$DOTNET_CLI_HOME" "$DOTNET_CLI_HOME/home" "$NUGET_PACKAGES" "$NUGET_HTTP_CACHE_PATH" "$NUGET_PLUGINS_CACHE_PATH" "$TMPDIR"; do
    mkdir -p "$path"
    [[ -w $path ]]
done
exec env HOME="$DOTNET_CLI_HOME/home" "$root/dotnet" "$@"
