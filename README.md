# PictureFrame Studio

**Which copy did we promise, where is it, and can we hand it over?**

PictureFrame Studio is an open-source desktop prototype for independent
galleries and frame shops. It follows individual numbered prints and customer
artwork through estimates, workshop checks and pickup. Our goal is for a shop
to run it on its own computer without a subscription, online store or AI account.

**Practice only.** Use invented data. Local files are unencrypted. Studio
doesn't process payments. Prices and dimensions are examples. Never use
them to quote a customer or cut materials.

![A practice work order with grouped charges](docs/counter-order.png)

## Follow one job

River brings in a watercolor. The workshop finds dust under the glazing.
Can the next person tell why pickup must wait, even after payment?

1. [Read the six steps](docs/transaction.txt) or [see the inspection screen](docs/production.png).
2. Follow the failed inspection through rework. Try a wrong claim at pickup.
3. [Tell us what your shop would do differently](https://github.com/beriniwlew/pictureframe-studio-community/issues/new?template=workflow.yml).
   Invent a case and describe one action Studio should prevent.

You can review this example without installing anything. There is no public
installer yet. Developers can [run from source with the .NET 10 SDK](CONTRIBUTING.md#build-and-test-from-source).
Pull request builds are unreviewed test artifacts.

[Get help](SUPPORT.md) · [Browse exercises](WALKTHROUGHS.md) · [Report a security issue privately](SECURITY.md)

[Build and contribute](CONTRIBUTING.md) · [Open-source direction and service model](docs/open-source.md) · [License](LICENSE)

[Desktop previews and release checklist](docs/releases.md) · Linux, Windows and Mac

[Tenant access and administration design](docs/tenant-access.md)

## Customer directory · v0.38

Open Studio and press **Ctrl+4**. Compare Aspen D01 and
D04. Start a new estimate from a profile to carry its reference into job
review. The selection remains optional. Only acceptance links a job.
[Try the directory](docs/workspace.txt) · [Glossary](docs/glossary.txt)

## License

Copyright © 2026 Berin Iwlew. Original PictureFrame Studio source code,
documentation and examples are licensed under the [Apache License, Version 2.0](LICENSE)
(`Apache-2.0`). See [NOTICE](NOTICE) for attribution.

Third-party materials retain their own terms. See the [desktop](docs/licenses/desktop.md), [storage](docs/licenses/job-storage.md)
and [companion](docs/licenses/guide.md) notices. This software license grants
no rights to customer records, gallery data or artwork supplied by others.
