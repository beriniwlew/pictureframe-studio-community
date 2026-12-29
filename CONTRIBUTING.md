# Working on PictureFrame Studio

Start with the [README](README.md), [Apache 2.0 project license](LICENSE) and
[design decisions](docs/decisions.md). Use fictional data in examples,
screenshots, tests and reports. Keep customer information, real work orders,
supplier files, local databases, credentials and private configuration out
of submissions.

## Your first contribution

Start with a [fictional shop problem](SUPPORT.md), a wording correction or a reproducible bug. Check existing issues first. Discuss new workflows and dependencies before writing a large change.

Fork this project, branch from current main and open a focused pull request. Explain the staff task, what changed, how you tested and what remains unverified. Include a fictional example of a mistake the software must prevent. Review any AI-generated changes yourself. Preserve LICENSE, NOTICE and third-party terms.

Main requires pull requests and resolved review conversations. The sole maintainer can merge without a second reviewer. Wait for the desktop checks to pass. Treat others respectfully, criticize the workflow and keep personal details out of the discussion.

## Build and test from source

Install the .NET 10 SDK and run these commands from the source root.
The first restore needs the pinned NuGet packages or a populated local cache.

```sh
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet run --project Desktop -c Release --no-build
```

Use Ctrl+4 to inspect the fictional directory and F1 to look up terms.
Use a fresh test account on your operating system to avoid opening earlier
practice records. The tests use temporary folders and headless UI checks.
Report the OS, display scale, steps, expected result and actual result for
desktop issues. Distinguish manual desktop checks from headless results.

## Making a change

- Keep domain rules in Core and device, storage and UI concerns outside it.
- Add tests for successful and rejected actions. Preserve earlier saved
  records and verify what happens after closing and reopening the app.
- Update the glossary for new staff terms and explain significant choices
  in the decision log.
- Contribute only material you have permission to share. Identify external
  code, fonts, artwork and dependencies and include their notices.
- Use the [private security route](SECURITY.md) for suspected vulnerabilities. Keep
  private records and reproduction secrets out of public discussions.

## Optional tooling

Desktop/Frames contains the rendered fictional profiles and corner samples.
The optional render-samples.mjs and render-corners.mjs scripts require a
separately supplied compatible renderer. Building and testing the desktop
application uses the included samples. Regenerating those samples is a
separate maintainer task. The optional Linux guide packaging script also
uses Python, ReportLab and its fonts.

See the [desktop](docs/licenses/desktop.md), [storage](docs/licenses/job-storage.md) and
[companion](docs/licenses/guide.md) notices. Review distribution-specific
notices before shipping a runtime or other dependencies.

## Reproduce the documentation images

On Linux, after the Release build, run
`sh tools/capture-docs.sh /tmp/studio-docs-review` with an unused absolute
path. The script runs the headless test suite with isolated practice data.
Review the resulting screenshots before copying any into docs. Dates, fonts
and platform rendering can change pixels. The script leaves tracked files
alone. For a source review, also compare the frame PNGs against the original
renderer where available. See [the release checks](docs/open-source.md).
