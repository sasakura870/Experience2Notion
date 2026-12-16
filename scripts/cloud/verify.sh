#!/usr/bin/env bash
set -euo pipefail
dir=$(cd "$(dirname "$0")" && pwd)
library=$(cd "$dir/../.." && pwd)
app="$(dirname "$library")/Experience2Notion_App"
version=$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))["version"])' "$dir/sdk-version.json")
status() {
    for repo in "$library" "$app"; do
        echo "$(basename "$repo") $(git -C "$repo" rev-parse HEAD)"
        git -C "$repo" status --short --branch
    done
}
trap status EXIT
status
for repo in "$library" "$app"; do
    cd "$repo"
    echo "Standard PATH: $(command -v dotnet || echo missing)"
    if command -v dotnet >/dev/null; then
        dotnet --list-sdks || echo "SDK list unavailable"
        dotnet --version || echo "Standard SDK unavailable"
    fi
done
run() { bash "$dir/dotnet.sh" "$@"; }
for repo in "$library" "$app"; do
    cd "$repo"
    echo "Launcher: $repo"
    selected=$(run --version)
    echo "SDK $selected"
    [[ $selected == "$version" ]]
    run nuget locals all --list
    run restore
    run build --configuration Release --no-restore
    run test "$(basename "$repo").UnitTests" --configuration Release --no-build -- RunConfiguration.TreatNoTestsAsError=true
done
