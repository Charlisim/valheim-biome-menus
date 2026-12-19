#!/usr/bin/env bash
# Builds the mod and writes dist/BiomeFoodMenu-<version>.zip in the layout r2modman and Thunderstore expect.
set -euo pipefail
cd "$(dirname "$0")/.."

dotnet build -c Release -nologo "$@"

version=$(sed -n 's/.*"version_number": *"\([^"]*\)".*/\1/p' thunderstore/manifest.json)
stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
cp build/BiomeFoodMenu.dll thunderstore/manifest.json README.md CHANGELOG.md "$stage/"
if [ -f thunderstore/icon.png ]; then
  cp thunderstore/icon.png "$stage/"
fi

mkdir -p dist
out="dist/BiomeFoodMenu-$version.zip"
rm -f "$out"
(cd "$stage" && zip -q -r - .) > "$out"
echo "$out"
