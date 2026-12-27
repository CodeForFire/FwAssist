#!/usr/bin/env bash
# Builds the web app as a static site: the published app, the list of files its service
# worker keeps on the device, and the Kartenpakete made small enough for a phone's browser.
#
#   SITE_URL=https://<owner>.github.io/<repo>/ scripts/web/build.sh [out-dir]
#
# SITE_URL is where the site will be served; the Kartenpaket catalogue needs absolute https
# addresses. PACK picks the Landkreise by slug, comma-separated (default all of the catalogue).
# PACK= builds the site without any and needs no SITE_URL. VERSION names the build of a release.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
out="${1:-$root/out/web}"
pack="${PACK-all}"
if [ -n "$pack" ]; then
  site_url="${SITE_URL:?SITE_URL is required for the Kartenpakete, e.g. https://example.github.io/fwassist-app/}"
fi
# A release passes its version; any other build is told apart by its time and commit.
build="${VERSION:-$(date -u +%Y%m%d-%H%M)-$(git -C "$root" rev-parse --short HEAD)}"

rm -rf "$out"
mkdir -p "$out"
dotnet publish "$root/src/FwAssist.App.Browser" -c Release -o "$out/publish" \
  -p:Version="${VERSION:-0.0.0}" -p:InformationalVersion="$build"

site="$out/site"
mv "$out/publish/wwwroot" "$site"
rm -rf "$out/publish"

# GitHub Pages compresses by itself, and without this file it drops every folder that starts
# with an underscore, which is where the .NET runtime lives.
find "$site" -type f \( -name '*.br' -o -name '*.gz' \) -delete
touch "$site/.nojekyll"

sed -i "s/__BUILD__/$build/g" "$site/sw.js"
# The import map is the one inline script; the page's Content-Security-Policy lets it in by its hash.
python3 -I - "$site/index.html" <<'PY'
import base64, hashlib, re, sys
with open(sys.argv[1], encoding="utf-8", newline="") as f:
    page = f.read()
maps = re.findall(r'<script type="importmap">(.*?)</script>', page, re.S)
if len(maps) != 1 or page.count("__IMPORT_MAP__") != 1:
    sys.exit("index.html: expected one import map and one place for its hash")
digest = base64.b64encode(hashlib.sha256(maps[0].encode("utf-8")).digest()).decode()
with open(sys.argv[1], "w", encoding="utf-8", newline="") as f:
    f.write(page.replace("__IMPORT_MAP__", "sha256-" + digest))
PY
printf '{"build":"%s"}\n' "$build" > "$site/build.json"

# Everything the app needs to start, each file with its SHA-256, for the service worker to fetch
# and check at install.
(cd "$site" && find . -type f ! -name sw.js ! -name precache.json ! -name .nojekyll -printf '%P\n' \
  | LC_ALL=C sort | BUILD="$build" python3 -c '
import hashlib, json, os, sys
files = {}
for path in sys.stdin.read().split("\n"):
    if path:
        with open(path, "rb") as f:
            files[path] = hashlib.sha256(f.read()).hexdigest()
json.dump({"build": os.environ["BUILD"], "files": files}, sys.stdout)') > "$out/precache.json"
mv "$out/precache.json" "$site/precache.json"

if [ -n "$pack" ]; then
  python3 "$root/scripts/web/make_web_pack.py" "$pack" "$site/packs" "${site_url%/}/packs/"
fi

echo "Built $build into $site ($(du -sh "$site" | cut -f1))"
