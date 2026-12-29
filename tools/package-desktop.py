"""Build a self-contained preview on the target OS."""
import argparse
import hashlib
import json
import platform
import plistlib
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
TOOLS = ROOT / "tools"
VERSION = ET.parse(ROOT / "Directory.Build.props").findtext(".//Version")
FILES = {
    "guide/Start.txt": "Guided Practice.txt",
    "workspace.txt": "Start Here.txt",
    "glossary.txt": "Glossary.txt",
    "collectors.txt": "Collectors.txt",
    "purchasing.txt": "Purchasing.txt",
    "profitability.txt": "Gallery Profitability.txt",
    "print-finance.txt": "Financial History.txt",
    "gallery-frame.txt": "Gallery Order.txt",
    "copy-history.txt": "Saved Copies.txt",
    "price-review.txt": "Review CSV.txt",
    "supplier-sources.md": "Supplier research.md",
    "suppliers.txt": "Supplier changes.txt",
    "materials.txt": "Material Costs.txt",
    "price-sample.csv": "price-sample.csv",
    "price-mismatch.csv": "price-mismatch.csv",
}


def run(*args, **options):
    subprocess.run(args, check=True, **options)


def prepare(root, source, rid):
    guide = root / "Guide"
    guide.mkdir(parents=True)
    for name, target in FILES.items():
        shutil.copyfile(DOCS / name, root / target)
    for path in (DOCS / "guide").glob("*.md"):
        shutil.copyfile(path, guide / path.name)
    (guide / "Current-step.txt").write_text("Offline | No current checkpoint. Ask the operator.\n")
    for name in ("LICENSE", "NOTICE"):
        shutil.copyfile(ROOT / name, root / name)
    shutil.copytree(DOCS / "licenses", root / "licenses")
    run(sys.executable, TOOLS / "print-guide.py", root / "Walkthrough.pdf")

    # RID-specific restore adds targets to lock files. Keep those in scratch.
    for name in ("Core", "Desktop", "GuideMcp", "docs/guide"):
        shutil.copytree(ROOT / name, source / name, ignore=shutil.ignore_patterns("bin", "obj"))
    for name in ("Directory.Build.props", "docs/glossary.txt", "docs/price-sample.csv", "docs/price-mismatch.csv"):
        shutil.copyfile(ROOT / name, source / name)
    # A resident build process can hold the scratch directory open on Windows.
    for project, folder in (("Desktop", "app"), ("GuideMcp", "mcp")):
        run("dotnet", "publish", project, "--disable-build-servers", "-p:UsedAvaloniaProducts=",
            "-c", "Release", "-r", rid, "--self-contained",
            "true", "-p:DebugType=None", "-p:DebugSymbols=false", "-o", root / folder, cwd=source)
    run(sys.executable, TOOLS / "collect-notices.py", root, rid)
    if rid.startswith("osx"):
        # Keep managed assemblies inside the executable. macOS treats loose
        # DLLs under Contents/MacOS as separate unsigned executable code.
        run("dotnet", "publish", "Desktop", "--disable-build-servers", "-c", "Release",
            "-r", rid, "--self-contained", "true", "-p:PublishSingleFile=true",
            "-p:DebugType=None", "-p:DebugSymbols=false", "-o", root / "single", cwd=source)
        (root / "app").rename(source / "unbundled")
        (root / "single").rename(root / "app")


def bundle_mac(root):
    bundle = root / "PictureFrame Studio.app"
    contents = bundle / "Contents"
    (contents / "Resources").mkdir(parents=True)
    binaries = contents / "MacOS"
    (root / "app").rename(binaries)
    version = VERSION.split("-")[0]
    (contents / "Info.plist").write_bytes(plistlib.dumps(dict(
        CFBundleName="PictureFrame Studio", CFBundleExecutable="PictureFrame.Studio",
        CFBundleIdentifier="io.github.beriniwlew.pictureframe-studio",
        CFBundlePackageType="APPL", CFBundleVersion=version,
        CFBundleShortVersionString=version, NSHighResolutionCapable=True)))
    # Preserve upstream signatures. Only unsigned libraries need a local seal.
    for library in [*binaries.glob("*.dylib"), *binaries.glob("createdump")]:
        if subprocess.run(["codesign", "--display", library], stderr=subprocess.DEVNULL).returncode:
            run("codesign", "--timestamp=none", "--sign", "-", library)
        run("codesign", "--verify", "--strict", library)
    run("codesign", "--force", "--timestamp=none", "--sign", "-", bundle)
    run("codesign", "--verify", "--deep", "--strict", bundle)


def launchers(root):
    for name, arg in (("PictureFrame Studio", ""), ("Saved Copies", " --copies"),
                      ("Start Walkthrough", " --guided"), ("Material Costs", " --materials")):
        path = root / (name + ".sh")
        path.write_text('#!/bin/sh\nset -eu\ncd "$(dirname "$0")"\nexec ./app/PictureFrame.Studio' + arg + '\n')
        path.chmod(0o755)


def verify(root, rid):
    app = root / ("PictureFrame Studio.app/Contents/MacOS" if rid.startswith("osx") else "app")
    for folder, name in ((app, "PictureFrame.Studio"), (root / "mcp", "GuideMcp")):
        if name == "PictureFrame.Studio" and rid.startswith("osx"):
            arch = "arm64" if rid.endswith("arm64") else "x86_64"
            run("lipo", folder / name, "-verify_arch", arch)
            continue
        manifest = json.loads((folder / (name + ".deps.json")).read_bytes())
        if not manifest["runtimeTarget"]["name"].endswith("/" + rid):
            raise RuntimeError("Unexpected target for " + name)
        exe = folder / (name + ".exe" if rid == "win-x64" else name)
        if not exe.is_file() or (rid != "win-x64" and not exe.stat().st_mode & 0o111):
            raise RuntimeError(f"Missing executable: {exe}")
    suffix = {"win": ".dll", "osx": ".dylib", "linux": ".so"}[rid.split("-")[0]]
    sqlite = "e_sqlite3" if rid == "win-x64" else "libe_sqlite3"
    for library in ("libSkiaSharp", "libHarfBuzzSharp", sqlite):
        if not (app / (library + suffix)).stat().st_size:
            raise RuntimeError(f"Empty native library: {library}")
    for name in ("LICENSE", "NOTICE", "Walkthrough.pdf", "Start Here.txt", "Guide/Current-step.txt",
                 "licenses/dotnet/THIRD-PARTY-NOTICES.TXT"):
        if not (root / name).stat().st_size:
            raise RuntimeError(f"Empty file: {name}")
    run(sys.executable, TOOLS / "check-guide-mcp.py", root, timeout=60)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("rid", choices=["linux-x64", "win-x64", "osx-arm64", "osx-x64"])
    parser.add_argument("--folder", type=Path, help="Create an unpacked practice folder instead")
    args = parser.parse_args()
    os_name = {"darwin": "osx", "linux": "linux", "win32": "win"}[sys.platform]
    arch = {"amd64": "x64", "x86_64": "x64", "arm64": "arm64"}[platform.machine().lower()]
    if args.rid != f"{os_name}-{arch}":
        parser.error("Build on the requested architecture and OS")
    if args.folder and (not args.folder.is_absolute() or args.folder.exists()):
        parser.error("Supply an unused absolute folder path")
    out = args.folder.parent if args.folder else ROOT / "dist"
    out.mkdir(exist_ok=True)
    name = f"PictureFrame-Studio-{VERSION}-{args.rid}"
    with tempfile.TemporaryDirectory(dir=out) as temp:
        scratch = Path(temp)
        root = scratch / name
        prepare(root, scratch / "src", args.rid)
        if os_name == "osx":
            bundle_mac(root)
        if os_name == "linux":
            launchers(root)
        if args.folder:
            verify(root, args.rid)
            root.rename(args.folder)
            return
        if os_name == "osx":
            archive = scratch / (name + ".zip")
            run("ditto", "-c", "-k", "--keepParent", root, archive)
            run("ditto", "-x", "-k", archive, scratch / "check")
            run("codesign", "--verify", "--deep", "--strict", scratch / "check" / name / "PictureFrame Studio.app")
        else:
            fmt = "gztar" if os_name == "linux" else "zip"
            archive = Path(shutil.make_archive(str(root), fmt, scratch, name))
            shutil.unpack_archive(archive, scratch / "check")
        verify(scratch / "check" / name, args.rid)
        with archive.open("rb") as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        with (out / archive.name).open("xb") as target, archive.open("rb") as stream:
            shutil.copyfileobj(stream, target)
        with (out / (archive.name + ".sha256")).open("x", newline="\n") as checksum:
            checksum.write(f"{digest}  {archive.name}\n")


if __name__ == "__main__":
    main()
