#!/bin/sh
# Use a new output folder. Never replace checked-in illustrations during tests.
set -eu
cd "$(dirname "$0")/.."
dest=${1:?Supply an unused absolute output directory}
case "$dest" in /*) ;; *) exit 2 ;; esac
[ "$(uname -s)" = Linux ] || { echo 'Use Linux to isolate practice data with XDG_DATA_HOME.' >&2; exit 2; }
umask 077
mkdir "$dest"
s="$dest/captures"
mkdir "$s" "$dest/data" "$dest/screenshots"
export XDG_DATA_HOME="$dest/data"
export PFS_WORKSHOP="$s/workshop.png" PFS_CAMPAIGN="$s/campaign.png" PFS_MOVE="$s/movement.png"
export PFS_ARTIST="$s/artist.png" PFS_SUPPLIERS="$s" PFS_HUB="$s/catalog.png" PFS_JOBS="$s"
export PFS_INTAKE="$s" PFS_PRODUCTION="$s/production.png" PFS_COUNTER="$s" PFS_PRICING="$s"
export PFS_LIBRARY="$s" PFS_PRICE_FILE="$s" PFS_PICKUP="$s" PFS_SCREENSHOT="$s/inventory.png"
export PFS_DETAILS="$s/details.png" PFS_FRAMING="$s/framing.png" PFS_DESIGN="$s/designer.png"
export PFS_DRAFTS="$s/drafts.png" PFS_MATERIALS="$s" PFS_ORDER="$s/order-check.png"
export PFS_PERFORMANCE="$s/performance.png" PFS_HOLD="$s/hold.png" PFS_CHECK="$s/inspection.png"
export PFS_COSTS="$s/costs.png"
dotnet test -c Release --no-build
for file in docs/*.png; do
    name=${file##*/}
    case "$name" in
        price-review.png) source=price-clean.png ;;
        *) source=$name ;;
    esac
    test -s "$s/$source" || { echo "Missing capture for $name" >&2; exit 1; }
    cp "$s/$source" "$dest/screenshots/$name"
done
echo "Review the fictional screenshots in $dest/screenshots"
