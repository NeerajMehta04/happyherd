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
# A friendlier browser-tab title than the Unity default.
sed -i "s#<title>Unity Web Player | Happy Herd</title>#<title>Happy Herd</title>#" web/index.html
touch web/.nojekyll
echo "web/ updated: $(du -sh web | cut -f1)"
