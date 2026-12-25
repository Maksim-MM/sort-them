#!/bin/bash
set -e
here="$(cd "$(dirname "$0")" && pwd)"
zip="$1"; port="${2:-8150}"; check="${3:-}"
[ -f "$zip" ] || { echo "usage: run.sh <WebGL_N_yandex.zip> [port] [check]"; exit 1; }
dir="$(mktemp -d)"
trap 'rm -rf "$dir"' EXIT
unzip -q "$zip" -d "$dir"
cp -R "$here/sdk" "$here/sdk.js" "$dir/"
[ "$check" = check ] && cp "$here/checker/debugcheck.js" "$dir/"
python3 -I - "$dir/index.html" "$here/csp_meta.html" "$check" <<'P'
import sys
page, csp, check = sys.argv[1:4]
text = open(page, encoding='utf8').read()
meta = open(csp, encoding='utf8').read().strip()
assert text.count('<head>') == 1
if check == 'check':
    meta += '<script src="/sdk/_/v2.js"></script><script src="debugcheck.js"></script>'
    meta += '<script type="text/plain" src="playgama-bridge.js"></script><script type="text/plain" src="Build/WebGL.loader.js"></script>'
open(page, 'w', encoding='utf8').write(text.replace('<head>', '<head>' + meta))
P
echo "http://127.0.0.1:$port/index.html?platform_id=yandex"
echo "http://127.0.0.1:$port/index.html?platform_id=yandex&owned=1"
cd "$dir"
python3 -m http.server "$port" --bind 127.0.0.1
