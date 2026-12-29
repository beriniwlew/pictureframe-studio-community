# Artwork Hub · A free public catalog of artists and their work

Owner direction · Dec 29, 2026 · Working name · Proposed independent nonprofit

The first purpose is a shared public reference, much like a wiki. Anyone
can look up an artist, discover their work, add a missing entry, cite a source
or suggest a correction for free. Anyone can build an independent application
using the public catalog. No Studio subscription, gallery affiliation,
publisher invitation or artist participation is required for those activities.
The existing Studio exercises are local demonstrations. No public service
or API exists yet.

## How a public entry could grow

A collector finds a print by an artist who has never joined. They add the
artist, title, year and a source. A researcher adds a conflicting date with
a citation. A publisher supplies an edition size. The artist later confirms
the title. Readers can tell which facts have evidence, who confirmed what,
and where disagreement remains. The entry can exist even when the artist
cannot be reached.

Keep a visible revision history, source links and a way to discuss, correct
and revert edits. Distinguish a community contribution from a statement made
on behalf of an artist or publisher. Only the latter needs that authority.
Design moderation, privacy safeguards and dispute handling without a fee
or an institutional gate. Whether editing requires a free account remains open.

## Build on the catalog

The public catalog should be free to use through software as well as the
website. Proposed developer features include the following.

- A documented, versioned, read-only public API for artist search, artist
  profiles, works, originals, editions, relationships, sources and revisions.
  Give each record a stable ID and link. Preserve redirects for merged entries.
- Free, dated bulk downloads in an open format such as JSON Lines, plus a
  change feed for additions, corrections, merges and withdrawals. A developer
  should be able to build a local index without scraping pages or calling
  the service for every screen.
- Per-record source, revision, attribution and reuse information. Distinguish
  structured facts, contributed prose and individual images. Return useful
  metadata when an image is unavailable. Keep restricted files, private drafts,
  contributor contact details and gallery business records out of public feeds.
- Publish examples and a compatibility policy. Keep basic public reads simple.
  Consider fair-use limits for service stability and bulk downloads for large
  consumers. Use the same public interface for Studio and outside developers.
- Explore a contribution API after the public edit and review process works.
  Attribute changes to contributors and apply the same review and dispute rules
  as the website. A connected app gains no authority to speak for an artist.

The owner wants free public participation and third-party app development.
Choose explicit open reuse terms for catalog data and contributions before
accepting submissions. Decide attribution, redistribution, commercial use and
media licensing separately. The Studio repository license does not define
the proposed catalog terms. No license has been selected or changed here.

## First public catalog exercise

Use a fictional artist with no account. Have a community contributor add a
work, a second contributor correct a date and a third-party app display it
using the public data alone. Verify the same ID survives the correction,
the sources remain visible, a duplicate resolves to the canonical record
and the app can refresh its local copy. Withhold a restricted image and
verify that the entry remains useful. The app must need no Studio account,
private endpoint or gallery data.

## How independent galleries could use it

A gallery finds the right edition, reviews the source and records the object
in its care. A second gallery can reuse the description without either gallery
learning what the other holds. Studio should work even if a work has no
public entry.

## What belongs where

| Record | Example | Example sources or custodians |
| --- | --- | --- |
| Work | Artist, title, creation year, story and reference images | Community sources, artist or representative |
| Original, if one exists | Original medium, support and unframed dimensions with units | Artist or a documented source |
| Edition, zero or more per work | Process, material, release year, image and sheet sizes, numbered run and proof counts | Community sources, artist or publisher |
| Holding in Studio | Physical original or specific impression, observed markings, condition, location, movements, holds, framing, cost, price and sales history | Each gallery privately |

Use stable work and edition IDs. A gallery keeps its own copy ID and links it to the relevant original or edition. Record the impression class and actual inscription separately. Two editions can both have a 7/60. A declared run of 60 creates zero gallery stock. Keep customer details, internal notes and channel listings local.

## What an artist confirms

Show who supplied each claim, in what capacity, when, and which revision they confirmed. For example, “Artist confirmed the title and medium on Dec 27” leaves the print run unconfirmed. Distinguish account identity, authority to speak for a work, and a statement about a particular field. A catalog match cannot authenticate an individual object. A gallery can record conflicting physical evidence and propose a correction without editing the artist’s record.

Identify the subject of each image. A work reference, an edition image and a condition photo serve different purposes. Attach source, credit, allowed uses and any expiry to each asset. Keep condition photos private. Require explicit permission for each use, including internal display, storefront publication and printing. Withhold an image if permission is missing or withdrawn. Keep the text record usable.

## A gallery receives a correction

In Artwork details, show the saved revision beside the proposed changes, source, date and reason. Let each gallery accept, defer or dispute a change. Preserve its prior revision, observations and historical documents. Flag a disputed run size before staff use it to describe a copy. Never renumber a physical label, move stock or rewrite a sale on import. Show when the last accepted information was saved while offline.

## Trial design

The v0.8 [inventory model](../Core/Inventory.cs) puts a frame and one edition on each artwork and nests copies inside that edition. Test the separation first with a local fictional catalog and two independent gallery views. Keep existing search, copy histories and the location exercise working.

1. Give one artist three works. One has only an original, one has two print editions, and one has an original and prints. Include two 7/60 prints on different materials and an AP 7/10.
2. Have each gallery select a different 7/60 using material and size. Reuse the same local label in both galleries. Verify the chosen edition, source and revision. Each gallery should see only its own holding, price and location.
3. Correct a sheet dimension, replace a reference image with one approved only for internal viewing, and dispute a change from 60 to 50. Let one gallery accept the dimension while the other defers it. Verify independent decisions, image restrictions, unchanged inscriptions, holds and historic sales.
4. Disconnect the catalog. Find the same copy and its last recorded location. Confirm that a locally described work with no catalog link remains usable.

A fictional trial can expose confusing matches and unsafe updates. It cannot tell us whether artists will maintain records or galleries will trust them. Before building a service, learn who can confirm older editions, how representatives establish authority, how to resolve duplicate submissions and what makes corrections worth an artist’s time. Defer hosting, accounts, automatic synchronization, public listings and certificates.

## v0.9 findings · Dec 27, 2026

The [local walkthrough](../WALKTHROUGHS.md#explore-the-artwork-hub--v09) uses a separate [trial model](../Core/CatalogTrial.cs). Claude highlighted matching errors, disputed totals and internal images. The exercise requires a manual choice between two distinct materials. Matching material alone would be insufficient for similar editions. Unlinking retains the review history and clears field choices. Only Study A has fictional listing rights. The preview is text and withholds images offline. Accepting the replacement changes the colors of the same drawing.

Local tests exercised identical labels, independent decisions, an unchanged physical record, offline restrictions and switching between the two gallery views. This proves behavior within one session. Anyone running the exercise can switch galleries. There is no authentication, durable storage, actual artist submission, network, export or publication. The example uses one scripted update and a fixed disputed total. Rights withdrawal and later revisions remain untested.

Next, try an artist drafting and confirming selected facts. Check whether gallery staff can distinguish who confirmed the title from who declared a print run. Keep location counts on the inventory roadmap. Preserve the existing explorer until there is evidence for adopting this model.

## Artist trial · v0.10 · Dec 27, 2026

Claude recommended starting with a private example beside a live preview. The [artist exercise](../WALKTHROUGHS.md#try-the-artist-workspace--v010) supports one fictional artist, one draft, one optional edition and one built-in illustration. The artist confirms the title, original details, story and edition separately. An edit clears the corresponding check. Image use is a separate choice. Only the proposed card goes into the practice catalog. Switching galleries never adds inventory.

The replacement exercise tests whether an artist understands the difference between editing a draft and changing both gallery views. The automated walkthrough checks that a private edit leaves the earlier version visible, then verifies the omitted story, edition and image disappear after replacement. Withdrawal keeps the draft. Reset clears the trial record and restores the sample.

Anyone using this window can switch roles. Confirmation is simulated. There is no identity check, real permission grant, persistence, cache revocation, version archive or upload. Replacement applies only to the temporary artist card. The v0.9 exercise still tests how galleries review corrections to a linked record.

For a first voluntary walkthrough, use only the sample. Before clicking, ask which fields a gallery will see and whether it can use the image in a listing. After editing, ask what both galleries see now. Observe hesitation before explaining. No participant testing has occurred.

## Review record

Berin proposed the artist-maintained source and separate gallery inventory. Claude independently recommended separating the original, editions and holdings, limiting confirmation to specific claims and testing corrections across two galleries. The proposed Studio exercise adds duplicate local labels and disconnected use. These are design hypotheses pending evidence.

## Optional artist and publisher collaboration · Dec 29, 2026

The following invitation process concerns private drafts and statements
made on behalf of an organization. Public contributions remain open to
everyone. Artist approval applies only to the proposed joint submission.


Keep the free, nonprofit Artwork Hub independent of Studio. An artist can
maintain a profile and submit a work without joining a publisher or gallery.
A publisher can manage its own team and work with multiple artists. One
artist can work with several publishers, including on different editions
of the same work.

### Separate membership from permission on a work

Use the [tenant access design](tenant-access.md) for the people on a
publisher's team. Add a separate invitation for collaboration across
organizations. Record the inviting party, invited organization, specific
work or edition, allowed actions and fields, effective dates and withdrawal.
Check both current staff authority and the active invitation on each action.
Show the acting person and organization on each proposal. A publisher's
administrator cannot expand the artist's invitation.

1. The artist creates a private work, confirms selected facts and invites a
   publisher to propose edition details. The publisher accepts the invitation.
2. An authorized publisher editor supplies the process, paper, sheet size,
   proof count and numbered run for that edition. Preserve the source of
   each statement. A conflicting value goes to review.
3. For the first exercise, the artist reviews the changes before release.
   Keep publisher-supplied facts attributed to the publisher. Agree separately
   who can confirm each field for older or publisher-managed editions.
4. A gallery reviews the released revision in Studio. A gallery's holdings,
   prices, customers and sales stay private. Image use, printing permission
   and commercial agreements remain separate from catalog collaboration.

### Next fictional exercise

Give one artist two publishers and two editions of the same work. Invite
each publisher to one edition. Have one editor belong to both publishers.
Switch organizations with an unsaved proposal and verify that the previous
organization's draft stays private. Remove the first invitation while its
editor has a draft open. Refuse the stale submission and retain the review
history. Check that unrelated work, the second edition and both galleries'
private records stay unchanged. Treat previously released revisions and
image permissions separately when an invitation ends.

This is a proposed workflow. The current local exercise has no publisher
accounts, invitations or enforced access boundaries.

## Open-source software and reusable modules · Dec 29, 2026

Owner direction: develop the Hub as open-source software, including the
shared core libraries and modules it uses. An independent developer should
be able to inspect, build, test, modify and run the Hub using public source
and fictional seed data. The reference build must work without access to
a private repository, paid product, internal feed or owner-operated service.

Design dependencies from the Hub and other products toward the open core.
Keep product-specific adapters, operational configuration and business
records outside the shared source. Candidate modules include identity
integration, organization membership, permission evaluation, audit events
and contact-format rules. Promote only behavior with a clear shared contract.
A product consuming the core retains its own domain rules and data.

Before publication, identify the authors and dependencies of each component,
review applicable notices, choose compatible software licenses with the
owner, and define contribution terms. Test the public build from a clean
environment and run a separate example app against the public interface.
Document how to deploy an independent instance. Review data reuse terms
and media permissions separately. No source release, license change or
transfer of existing product code is authorized by this design record.
