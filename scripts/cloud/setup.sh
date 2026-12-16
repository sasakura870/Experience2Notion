#!/usr/bin/env bash
set -euo pipefail
umask 077
[[ $(uname -sm) == "Linux x86_64" ]] || { echo "linux-x64 required" >&2; exit 1; }
dir=$(cd "$(dirname "$0")" && pwd)
read -r version url hash < <(python3 - "$dir/sdk-version.json" <<'PY'
import json, sys
with open(sys.argv[1]) as file:
    sdk = json.load(file)
print(sdk["version"], sdk["url"], sdk["sha512"])
PY
)
[[ $version =~ ^10\.0\.[0-9]+$ && $hash =~ ^[0-9a-f]{128}$ ]]
[[ $url == "https://builds.dotnet.microsoft.com/dotnet/Sdk/$version/dotnet-sdk-$version-linux-x64.tar.gz" ]]
cache=${E2N_CACHE_DIR:-/workspace/.e2n}
[[ $cache == /* ]]
mkdir -p "$cache"
[[ -O $cache && ! -L $cache && -w $cache ]]
exec 9>"$cache/setup.lock"
flock -w 600 9
target="$cache/$version-$hash"
check_archive() {
    printf '%s  %s\n' "$hash" "$1/sdk.tar.gz" | sha512sum --check --status
}
inventory() {
    find . -type f -print0 | LC_ALL=C sort -z | xargs -0 sha512sum
}
if [[ -e $target || -L $target ]]; then
    # 既存の破損は勝手に上書きしない。
    (cd "$target/root" && inventory) | cmp - "$target/manifest" >&2
    echo "SDK $version cache verified" >&2
else
    stage=$(mktemp -d "$cache/.install.XXXXXXXX")
    trap 'rm -rf -- "$stage"' EXIT
    echo "SDK $version downloading" >&2
    curl -q --fail --silent --show-error --location --proto '=https' --proto-redir '=https' \
        --connect-timeout 20 --max-time 480 -o "$stage/sdk.tar.gz" "$url"
    check_archive "$stage" || { echo "SDK SHA-512 mismatch" >&2; exit 1; }
    mkdir "$stage/root"
    tar -xzf "$stage/sdk.tar.gz" -C "$stage/root"
    [[ -x $stage/root/dotnet && -d $stage/root/sdk/$version ]]
    (cd "$stage/root" && inventory) > "$stage/manifest"
    rm "$stage/sdk.tar.gz"
    mv -T "$stage" "$target"
    trap - EXIT
fi
printf '%s\n' "$target/root"
