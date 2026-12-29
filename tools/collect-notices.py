"""Collect notices from the packages actually selected by the desktop publish."""
import json
import os
from pathlib import Path
import shutil
import sys

import reportlab

root = Path(sys.argv[1])
cache = Path(os.environ.get("NUGET_PACKAGES") or Path.home() / ".nuget/packages")
out = root / "licenses"
rid = sys.argv[2]
native = {"osx": "macos", "win": "win32", "linux": "linux"}[rid.split("-")[0]]
runtime = json.loads((root / "app/PictureFrame.Studio.runtimeconfig.json").read_text())
version = runtime["runtimeOptions"]["includedFrameworks"][0]["version"]
required = {
    "harfbuzzsharp": ["LICENSE.txt"],
    "harfbuzzsharp.nativeassets." + native: ["LICENSE.txt", "THIRD-PARTY-NOTICES.txt"],
    "skiasharp": ["LICENSE.txt", "THIRD-PARTY-NOTICES.txt"],
    "skiasharp.nativeassets." + native: ["LICENSE.txt", "THIRD-PARTY-NOTICES.txt"],
    "sqlite": ["LICENSE.txt"],
    "microsoft.extensions.dependencyinjection.abstractions": ["THIRD-PARTY-NOTICES.TXT"],
    "microsoft.extensions.logging.abstractions": ["THIRD-PARTY-NOTICES.TXT"],
}


def check(path):
    if not path.is_file() or not path.stat().st_size:
        raise SystemExit(f"Missing notice: {path}")


def copy(source, folder):
    check(source)
    folder.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, folder / source.name)


for notice in ("LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT"):
    copy(cache / ("microsoft.netcore.app.runtime." + rid) / version / notice, out / "dotnet")
if native == "win32":
    required["avalonia.angle.windows.natives"] = ["LICENSE"]

for name in ("LICENSE", "NOTICE", "licenses/desktop.md", "licenses/avalonia.txt",
             "licenses/inter.txt", "licenses/microcom.txt", "licenses/dbus.txt",
             "licenses/Apache-2.0.txt", "licenses/guide.md", "licenses/job-storage.md",
             "licenses/dotnet/LICENSE.TXT", "licenses/dotnet/THIRD-PARTY-NOTICES.TXT"):
    check(root / name)

copy(Path(reportlab.__file__).parent / "fonts/bitstream-vera-license.txt", out / "guide-font")
found = set()
for manifest in ("app/PictureFrame.Studio.deps.json", "mcp/GuideMcp.deps.json"):
    for key, info in json.loads((root / manifest).read_text())["libraries"].items():
        package, version = key.lower().split("/")
        if info["type"] != "package" or package not in required:
            continue
        if version in ("", ".", ".."):
            raise SystemExit(f"Invalid package version: {version}")
        for name in required[package]:
            copy(cache / package / version / name, out / "nuget" / package / version)
        found.add(package)
if found != required.keys():
    raise SystemExit(f"Review changed desktop dependencies: {sorted(required.keys() - found)}")
