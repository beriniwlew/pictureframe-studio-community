#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
dest=${1:?Supply an unused absolute output directory}
exec python3 tools/package-desktop.py linux-x64 --folder "$dest"
