# PictureFrame Studio · Open-source direction

On Dec 29, 2026, the owner chose to open source the desktop application.
This supersedes the earlier evaluation in the [decision log](decisions.md).
The owner selected the [Apache License, Version 2.0](../LICENSE) for original
PictureFrame Studio material. Include the [attribution notice](../NOTICE)
with releases and preserve third-party notices.

## What a gallery should be able to do

An independent gallery should be able to build, run and maintain Studio on
its own computer without a paid account, a particular storefront, an AI
assistant or a managed service. The reference build should include the
ordinary desktop workflows, documentation, tests and fictional examples.

The current prototype is for practice only. Its local records are unencrypted.
Use fictional details. It has no production authentication, tenant isolation
or managed backup service. The customer and access designs describe future work.

## How ongoing development could be funded

Keep a self-managed path available. Offer optional paid assistance where a
gallery wants someone else to do the work. These are ideas for evaluation,
with no prices, subscriptions or availability commitments.

| Optional service | What a gallery could pay for |
|---|---|
| Hosting and operations | Managed infrastructure, monitoring and maintenance |
| Backup and recovery | Scheduled encrypted copies, recovery support and restore testing |
| Multiple locations | Running synchronization between branches and helping resolve conflicts |
| Installation and migration | Setup, mapping older records, trial imports and verification |
| Updates | Tested rollout, scheduling and rollback support |
| Support and training | Staff onboarding, workflow reviews and ongoing assistance |
| Integrations | Configuration and maintenance of connections to suppliers, equipment or sales channels |

Keep data export and recovery in the design from the start. An organization
should be able to leave a managed service and retain its own records. Test
that exit path before offering hosted storage.

## Project boundaries

The desktop application, its practice companion, tests, documentation and
original examples are the intended source release. Keep the embedded Shopify
installation, private operations, gallery records, credentials and unrelated
products outside it. Preserve applicable third-party terms. The independent
[Artwork Hub](artwork-hub.md) has its own free public mission, data terms
and media permissions. The [shared core](tenant-access.md) should work
without a proprietary runtime dependency.

## Source release checks

1. Verify the Apache 2.0 text and copyright attribution. Preserve notices for
   third-party code and assets. Check every new contribution for ownership.
2. Inspect the exact tracked snapshot, documentation, test fixtures, screenshots
   and generated artwork. Review history and collaboration records separately
   before any repository visibility change.
3. Build the exported source without Git metadata or sibling repositories.
   Run locked restore, a Release build and the full test suite. See the
   [contribution guide](../CONTRIBUTING.md).
4. Check optional dependencies and their notices separately before distributing
   binaries. Review the runtime, Avalonia, fonts, graphics libraries, SQLite,
   the companion and generated PDF materials for each distribution.
5. Verify the public default branch, license, notices and build instructions
   after publication. Keep release records tied to an exact source revision.

## Dec 29 · Source inspection

All 17 PNGs under Desktop/Frames and their index matched a fresh run of the
two optional renderer tools byte for byte. The scripts use synthetic colors,
dimensions and paths. The matching result identifies the generating process.
The separate renderer source is outside this distribution. The desktop build
uses the checked-in assets directly.

All 31 documentation screenshots were generated from the fictional headless
tests in an isolated Linux data directory. See [capture instructions](../CONTRIBUTING.md).
Screenshots depict the prototype and sample data. Dates and rendering can
vary between captures. Check [desktop notices](licenses/desktop.md) and
the packaged notices independently of any source release.
