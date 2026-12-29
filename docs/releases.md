# Desktop preview builds

These are practice builds. Use fictional data only. Existing local practice
records can be reused and are unencrypted. Extract the entire archive into
a new writable folder. Keep the guide, app and companion together.

| Computer | Target | Archive | Open |
|---|---|---|---|
| Linux x64 with a graphical desktop | linux-x64 | tar.gz | PictureFrame Studio.sh |
| Windows x64 | win-x64 | ZIP | app/PictureFrame.Studio.exe |
| Mac with Apple silicon | osx-arm64 | ZIP | PictureFrame Studio.app |
| Mac with Intel processor | osx-x64 | ZIP | PictureFrame Studio.app |

The .NET runtime is included. Linux still requires desktop libraries such
as X11 and fontconfig. Older instructions mentioning Start Walkthrough.sh
refer to **Guided walkthrough** in Studio. If your system blocks the app,
stop and request a signed build. The Mac bundle has an ad hoc signature
only. Windows builds are unsigned.

## Build on the matching computer

Use the .NET 10 SDK and Python 3.13 in a virtual environment. On Mac install
the Xcode command line tools. Run from a clean checkout with no prior dist
outputs. Substitute the target from the table in the last command.

```sh
python -m pip install reportlab==5.2.0
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
python tools/package-desktop.py linux-x64
```

The archive and SHA-256 file appear in dist. The script publishes from a
scratch copy so runtime-specific restore leaves source lock files alone.
It collects dependency notices, extracts the archive, checks the target
and runs the companion protocol checks on fictional data. On Mac it also
verifies the extracted bundle signature. The Linux folder command remains
`sh tools/package-guide.sh /absolute/path/to/new-folder`.

## Prepare a release

1. Set Version in Directory.Build.props in a reviewed change. Desktop
   checks run on pull requests. Artifacts expire after seven days.
2. After merge, run Desktop checks manually on main. Record and verify the
   exact commit and all four results. Download all four artifacts from that
   run and unpack the outer Actions ZIPs. Use only trusted main builds.
3. Compare each archive against its adjacent checksum using sha256sum,
   shasum -a 256 or Get-FileHash -Algorithm SHA256. A checksum alone
   does not authenticate the publisher. Review the bundled license files.
4. Test each archive on its target desktop without a development SDK.
   Launch, open the sample directory, save and reopen a fictional estimate,
   check the PDF, then enable and reset a guided checkpoint. Record OS,
   architecture, commit, hash, results and any security prompts.
5. Before general distribution arrange Developer ID signing and notarization
   on Mac and Authenticode signing on Windows. Keep keys out of pull request
   workflows. Repackage, recalculate hashes and repeat device checks after
   signing. Account for the optional companion executable too.
6. With maintainer approval, prepare a **draft prerelease** at that exact
   commit with the matching v-prefixed version, four archives, four
   checksums, limitations and test results. Review before publishing.
   The workflow has read-only repository access and creates no release.
