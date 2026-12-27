#!/usr/bin/env bash
# Copies the Unity WebGL build (unity/Builds/WebGL) into web/, which GitHub Pages serves.
# Build first in Unity (File > Build Profiles > Web, output unity/Builds/WebGL), then run this.
set -euo pipefail
cd "$(dirname "$0")/.."
src=unity/Builds/WebGL
[ -f "$src/index.html" ] || { echo "No build found in $src" >&2; exit 1; }
rm -rf web
mkdir web
cp -r "$src"/. web/
touch web/.nojekyll
# The build's own number: phones keep the big files until it changes (sw.js).
version=$(cat web/Build/* | sha1sum | cut -c1-10)
sed -i "s/BUILD_VERSION/$version/" web/index.html
echo "web/ updated: $(du -sh web | cut -f1), build $version"
