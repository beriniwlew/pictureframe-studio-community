#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
dest=${1:?Supply an unused absolute output directory}
notice_tool="$PWD/tools/collect-notices.py"
case "$dest" in /*) ;; *) exit 2 ;; esac
mkdir "$dest"
mkdir "$dest/Guide"
cp docs/guide/Start.txt "$dest/Guided Practice.txt"
cp docs/workspace.txt "$dest/Start Here.txt"
cp docs/glossary.txt "$dest/Glossary.txt"
cat > "$dest/PictureFrame Studio.sh" <<'RUN'
#!/bin/sh
set -eu
cd "$(dirname "$0")"
exec ./app/PictureFrame.Studio
RUN
chmod +x "$dest/PictureFrame Studio.sh"
python3 tools/print-guide.py "$dest/Walkthrough.pdf"
cp docs/guide/*.md "$dest/Guide/"
cp LICENSE NOTICE "$dest/"
cp -R docs/licenses "$dest/"
echo 'Offline | No current checkpoint. Ask the operator.' > "$dest/Guide/Current-step.txt"
build=$(mktemp -d)
# Remove only this invocation's scratch build, including on a failed publish.
trap 'rm -rf -- "$build"' EXIT
tar --exclude=bin --exclude=obj -cf "$build/source.tar" Core Desktop GuideMcp Directory.Build.props docs/guide docs/glossary.txt docs/price-sample.csv docs/price-mismatch.csv
cp docs/price-sample.csv docs/price-mismatch.csv "$dest/"
cp docs/collectors.txt "$dest/Collectors.txt"
cp docs/purchasing.txt "$dest/Purchasing.txt"
cp docs/profitability.txt "$dest/Gallery Profitability.txt"
cp docs/print-finance.txt "$dest/Financial History.txt"
cp docs/gallery-frame.txt "$dest/Gallery Order.txt"
cp docs/copy-history.txt "$dest/Saved Copies.txt"
cat > "$dest/Saved Copies.sh" <<'RUN'
#!/bin/sh
set -eu
cd "$(dirname "$0")"
exec ./app/PictureFrame.Studio --copies
RUN
chmod +x "$dest/Saved Copies.sh"
cp docs/price-review.txt "$dest/Review CSV.txt"
cp docs/supplier-sources.md "$dest/Supplier research.md"
cp docs/suppliers.txt "$dest/Supplier changes.txt"
cp docs/materials.txt "$build/materials.txt"
cd "$build"
tar xf source.tar
for pair in Desktop/app GuideMcp/mcp; do
    dotnet publish "${pair%/*}" -c Release -r linux-x64 --self-contained true -o "$dest/${pair#*/}"
done
cat > "$dest/Start Walkthrough.sh" <<'RUN'
#!/bin/sh
set -eu
cd "$(dirname "$0")"
exec ./app/PictureFrame.Studio --guided
RUN
cat > "$dest/Material Costs.sh" <<'RUN'
#!/bin/sh
set -eu
cd "$(dirname "$0")"
exec ./app/PictureFrame.Studio --materials
RUN
cp "$build/materials.txt" "$dest/Material Costs.txt"
chmod +x "$dest/Start Walkthrough.sh" "$dest/Material Costs.sh"
runtime=$(sed -n 's/.*"version": "\([^"]*\)".*/\1/p' "$dest/app/PictureFrame.Studio.runtimeconfig.json" | head -1)
notices="${NUGET_PACKAGES:-$HOME/.nuget/packages}/microsoft.netcore.app.runtime.linux-x64/$runtime"
mkdir "$dest/licenses/dotnet"
cp "$notices/LICENSE.TXT" "$notices/THIRD-PARTY-NOTICES.TXT" "$dest/licenses/dotnet/"
python3 "$notice_tool" "$dest"
