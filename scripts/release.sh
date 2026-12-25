#!/usr/bin/env bash
# Publishes master's version as a GitHub release, unless it has one. With --dry-run it only builds the files.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
version="$(dotnet msbuild src/Nyx.TShock/Nyx.TShock.csproj -getProperty:Version)"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Version '$version' isn't <major>.<minor>.<patch>." >&2; exit 1; }
tag="v$version"

# curl, since the self-hosted runners have no gh.
api() { curl -sS --retry 3 -H "Authorization: Bearer $GH_TOKEN" -H "Accept: application/vnd.github+json" "$@"; }

if [ "${1:-}" != --dry-run ]; then
    status="$(api -o /dev/null -w '%{http_code}' "$GITHUB_API_URL/repos/$GITHUB_REPOSITORY/git/ref/tags/$tag")"
    case "$status" in
        200) echo "$tag is already released."; exit 0 ;;
        404) ;;
        *) echo "Asking for $tag answered $status." >&2; exit 1 ;;
    esac
fi

rm -rf artifacts
mkdir artifacts
dotnet restore src/Nyx.TShock/Nyx.TShock.csproj --locked-mode
dotnet build src/Nyx.TShock/Nyx.TShock.csproj -c Release --no-restore
cp src/Nyx.TShock/bin/Release/net9.0/Nyx.TShock.dll LICENSE artifacts/
(cd artifacts && sha256sum Nyx.TShock.dll > Nyx.TShock.dll.sha256)
git archive --format=tar.gz --prefix="nyx-plugins-tshock-$version/" \
    -o "artifacts/nyx-plugins-tshock-$version-source.tar.gz" HEAD
cat artifacts/Nyx.TShock.dll.sha256
[ "${1:-}" != --dry-run ] || exit 0

field() { python3 -c 'import json, sys; print(json.load(sys.stdin)[sys.argv[1]])' "$1"; }

# A draft until every file is on it, so nobody finds a release with files missing.
body="$(python3 -c '
import json, sys
tag, commit, sha = sys.argv[1:]
print(json.dumps({"tag_name": tag, "target_commitish": commit, "name": tag, "draft": True,
    "body": f"`Nyx.TShock.dll` SHA-256: `{sha}`\n\nGPL-3.0-or-later. The source it was built from is attached."}))
' "$tag" "$GITHUB_SHA" "$(cut -d' ' -f1 artifacts/Nyx.TShock.dll.sha256)")"
release="$(api --fail-with-body -X POST -d "$body" "$GITHUB_API_URL/repos/$GITHUB_REPOSITORY/releases")"
id="$(field id <<< "$release")"
upload="$(field upload_url <<< "$release")"
for file in artifacts/*; do
    api --fail-with-body -o /dev/null -X POST -H "Content-Type: application/octet-stream" \
        --data-binary "@$file" "${upload%%\{*}?name=$(basename "$file")"
done
api --fail-with-body -o /dev/null -X PATCH -d '{"draft": false}' "$GITHUB_API_URL/repos/$GITHUB_REPOSITORY/releases/$id"
echo "Released $tag."
