# Product direction · Dec 26, 2026

The installed desktop application is the primary staff experience. Begin with a quick, keyboard-friendly answer to “Which physical copy is this, where is it, and can I promise it to someone?” This prototype can show sample status only. Shopify is a potential channel. Mobile and assistants could later have narrow, permissioned access.

## What we built and why

An independent Claude review recommended two production projects plus tests, an asynchronous read boundary and a specific test for numbered prints and artist’s proofs sharing a number. We adopted that approach. The fictional catalog is typed C# to avoid an import format until a second source exists.

- Core holds artwork, edition and impression identity, search and counts. The edition size differs from the quantity held. Each impression has its own stable label ID. The prototype models one edition per work.
- Desktop uses Avalonia, loads one sample snapshot and owns presentation and device input. Window code coordinates controls. Keep business rules in Core. Split the view by task as workflows grow.
- Tests cover identity, filtering, stale data and headless keyboard interaction. The first headless test caught a focus failure after Enter. Keep that regression check.

The desktop is independent of any commerce platform and AI provider. Preserve existing store functionality separately. Do not duplicate shared engineering work. Check standard libraries and existing owner-approved components first. Extract shared behavior behind a small versioned package when two consumers have matching requirements and tests. Keep business rules, credentials and data separate.

## Counter review · Dec 26, 2026

Claude flagged misleading partial fractions, consecutive scans and availability counts. A headless reproduction also showed the selection jumping to a different copy when switching offline. Preserve the selected label ID while it remains in the results. Interpret a trailing slash as an unfinished fraction and a completed fraction as exact. After a scan followed by Enter, the next text typed on a copy row starts a new search. Counts cover only matching rows of the displayed artwork. Keep the stale-data warning above all status claims.

## Artwork details · Dec 27, 2026

Expand the existing view in place to keep the list, search and keyboard workflow available. Edition size belongs to the artwork. Activity and source references belong to the selected physical copy. A missing source stays visible. The two events and source labels are fictional examples, not verified provenance or a document archive.

A separate design review recommended keeping guidance independent of AI. Defer importing notes. If authorized later, match explicit identifiers, verify the reader, allowed use, current version, approval and withdrawal status, and hide guidance when any check is missing or stale. A local file alone cannot prove continuing permission. Test with invented valid, expired, malformed and withdrawn records. Inventory browsing should still work when guidance is unavailable.

## Frame comparison · Dec 27, 2026

Use the existing JavaScript renderer at sample-generation time. Keep the desktop prototype independent of a browser, Node, commerce login and network. The optional tool in `tools/render-samples.mjs` invokes a trusted local renderer with invented dimensions, rails, mat colors and reveals. It verifies each opening before removing the placeholder. The application layers the existing fictional landscape over the resulting PNG. Both controls share a six-inch margin per side, so wider frames take up more space while the artwork stays the same size.

To regenerate from the project root, use Node and Python with PyGObject and librsvg installed. Supply the path to the renderer directory containing draw.mjs and defaults.mjs. The initial sample set used renderer revision 0827546f.

```sh
node tools/render-samples.mjs /path/to/vf-draw
```

Only four fixed designs and four image sizes are supported. Outside measurements assume a uniform border on all four sides, including the rail. No allowance for cutting, overlap, title drops or corner extensions. Before adding arbitrary sizes or profiles, settle the shared renderer interface and verify measured output. Keep approved materials, availability, costs and fulfillment separate from a visual sample.

## Interactive frames · Dec 27, 2026

Both sides can now customize a preset. Keep untouched samples intact. For a changed design, reuse the original rail image by scaling its four corners and extending its four straight sections. The desktop app draws simple solid mat bands from the generated palette. This preserves the existing profiles without a second copy of the full drawing engine. Customized finishes omit the preset sheen. Color, rail proportions and outside sizes are illustrative.

The four demo sizes share the existing six-inch margin. Rail width runs from 0.75 to 2 inches and overall mat width from 1 to 3.5 inches in quarter-inch steps. Each inner mat reveals 0.22 inches inside that total. The geometry rejects impossible combinations. Width choices are prototype limits, independent of supplier records. No saved designs, quotes, online changes or production specifications.

## Stock practice · Dec 27, 2026

Pause framing at v0.5. Use a fictional exercise to distinguish a request for a number from a commitment against a specific physical copy. The key combines a gallery with a stable label ID. Two galleries can use the same label. The display fraction does not identify the object.

This is a hypothesis for discussion with staff. A record begins unverified. Verification, location and commitment change separately. Moving to the workshop preserves the claim. Canceling it does not move the object. Receiving a finished piece retains its active hold. After any return, a physical check is required before a sale or a new commitment. A sold piece must come back before a new check can release it. Confirm who actually makes these decisions and where they are recorded before adopting any workflow.

The practice window keeps a separate in-memory ledger and records successful transitions by copy. Rejected attempts leave the state and history unchanged. A lock serializes requests within that one ledger only. No persistence, authentication, shared checkout protection, timers or inventory adjustments. Verify those independently before contemplating operational use. Actual catalog data remains untouched.

## Physical checks · Dec 27, 2026

The earlier practice window allowed a successful check but had no way to record a failure. A missing print, wrong label or damage now blocks a gallery copy. The last recorded location is a clue when a print is missing. Preserve the original claim until someone explicitly cancels it. Do not allow a sale, another hold or a workshop move while a problem or recheck remains. Resolution and a new positive check are separate actions.

The review count covers the three practice records. It includes resolved problems awaiting recheck and excludes routine initial checks. This exercise models one open problem per gallery copy. It does not model inspection in transit, evidence attachments, staff authority, notification or permanent audit storage. These are proposed rules for discussion.

## Inventory movement · Dec 27, 2026

A destination records intent. The last confirmed location changes only on receipt. The operator sees the expected route and enters the copy label. The exercise cannot verify the operator’s physical location or authority. Successful changes show local times from UTC events held in memory. A rejected label leaves the transfer open and adds no receipt.

For discussion, the gallery and two cabinets are on site. Checked copies can move between them. Only a held copy can go to the workshop and only an uncommitted copy can go to a traveling show. Both routes return through the gallery. Canceling a hold leaves the route intact. Receipt on site requires a fresh inspection before sale. Buyer returns are a separate action.

These are fictional rules. Confirm which moves need a second acknowledgment, who can receive, and how to handle a lost or misdirected shipment before using real records. Keyboard entry exercises the label check. Scanner hardware, durable history and coordination across devices remain untested.

## Shared artwork catalog · Dec 27, 2026

[Artwork hub proposal and trial](artwork-hub.md). The v0.3 description of edition size reflects the single-edition prototype. In the proposed model each edition carries its own run size. A gallery links local holdings to a specific edition or original. Framing stays local. Test that distinction before choosing any service architecture. Keep the location-by-location stock count on the roadmap alongside this work.

## Artwork hub trial · Dec 27, 2026

v0.9 adds a [two-gallery exercise](artwork-hub.md#v09-findings--dec-27-2026). The artist update is scripted. Staff can review size, image and run independently. Keep gallery observations intact even when an edition is disputed. The trial shows how a shared source could work and leaves the existing inventory model unchanged.

## Artist perspective · Dec 27, 2026

v0.10 adds a [private draft and gallery preview](artwork-hub.md#artist-trial--v010--dec-27-2026). Keep confirmation separate from image permissions and inventory ownership. Before expanding the form, observe whether a first-time user can predict exactly what a gallery sees after an edit, replacement and withdrawal.

## Local framing drafts · v0.11

Start with saving two designs for one fictional edition. The gallery needs to compare a proposed selling price with internal costs before submitting a design. Store each save independently using a temporary file followed by a move. Local draft files contain costs and are unsuitable for customer sharing. Search by the sample edition snapshot, including the artist and image size, rather than the selected inventory label. Introduce stable gallery, edition and image IDs before any real use.

Materials and labor are manual job totals. Changing a visual design requires reviewing the amounts before showing profit again. Gross margin uses selling price as the denominator. Unknown components stay unknown. A customer-supplied print can use zero print cost and zero edition price. No labor rates, quote approval, tax or shop integration are implied.

A headless window test saves the pair, reopens in another window, saves a revision and recovers the original. An open action over edited values requires confirmation. Closing the window or changing the artwork still discards unsaved work. Test this with staff using fictional data. Investigate automatic draft recovery, itemized materials, per-layer board identification and a separate customer-safe document next. The existing desktop mat bands still use the v0.5 geometry.

## Material costs · v0.12

The practice list assigns one editable product code and USD purchase cost to each sample finish or mat. Changing rail width changes geometry and leaves the selected rate per foot in place. A future supplier catalog needs brand, stable product identifiers, profile dimensions and effective purchase dates. Confirm how staff account for waste and unused stock before using actual prices.

- Moulding uses the outside perimeter in inches divided by 12, plus the selected waste percentage. Default waste is zero.
- Each mat uses the rectangle inside the rails, including the opening. Allocate the fraction of the sheet area used or count a whole sheet per layer. Allow rotation. A blank that cannot fit either way or a missing cost leaves the total unknown.
- Round each line to cents, halves away from zero. Displayed lengths and percentages are approximate. No offcut optimization, stick purchasing, freight or automatic markup. Enter other costs separately.
- Each save adds a local rate file. The latest file by modification time supplies defaults. Each version 2 pair embeds its own list. Version 1 stays manual until explicitly repriced. Keep older pairs and rate files private.

## Work order check · v0.13

Keep historical retail checks separate from purchase costs and customer quotes. The offline window reads a single anonymous comparison in memory. Only fictional fixtures belong in this project. No file import, persistence or lookup by product code.

- Compare the recorded glazing with the opening plus twice the widest cumulative mat border. Assume equal margins, one to three mats and no fitting relief. A uniform rail can be inferred from the two recorded rectangles. Trial rail width must be entered separately.
- Compare recorded footage with the outside perimeter. Differences may reflect waste, rounding, a minimum charge or cutting practice. Trial waste starts at zero and labor starts at two adjustable hours. Neither establishes a shop rule.
- Sum the recorded retail lines and compare with the historical subtotal. Add recorded tax separately. The independent trial uses the existing layout perimeter, one common retail rate per layer, hourly fitting labor and flat rates for other services. Round each line to cents. Blank rates block the trial subtotal.
- Before operational use, verify actual rates by product, cut allowances, labor units, discounts and tax treatment against multiple confirmed jobs. No current selling price, supplier cost or profit can be inferred from a matched sum.

## Retail differences · v0.14

Compare trial minus recorded per charge and highlight the largest absolute difference. Keep the historical arithmetic check separate. A matching subtotal can conceal offsetting differences. A partial sum includes entered lines only and never becomes a complete trial until every quantity and rate is available. Only the fictional example loads trial rates. Pasting a case clears them.

## Sales counter · v0.15

Keep historical verification separate from counter design. Start with a single pretax framing total. The optional work order groups retail amounts under Frame, Glazing, Mats, Labor, Brass corners, Extra openings and cuts, and Mounting. Keep zero groups visible for review. This screen omits internal costs and margins. It is a usability exercise without role enforcement, order storage, printing or customer approval.

The counter reads local practice material rates once on opening and uses the existing geometry and sheet fit check. Fictional USD assumptions for this version are listed below. Confirm every rate and allocation before operational use.

- Frame and mats separately use 2.5 times their purchase costs, rounded to cents. Frame includes $12 for hanging hardware.
- Regular glass, UV glass and museum-grade acrylic use $8, $15 and $32 per square foot respectively. Glazing size follows the mat blank, with no cutting allowance or glazing stock check.
- Labor starts at two adjustable hours at $60 per hour. Brass corners cost $45 per set. A V-groove adds $18 and each extra opening adds $10.
- Standard and museum mounting include backing at $15 and $40 respectively. Each extra object adds $12. Objects and extra openings are priced independently and have no layout or fit check.
- The preview uses the existing sample profiles and illustrative reveals. Corner and groove marks are approximate. Artwork is cropped to fit. Glazing appearance and special-cut placement need separate review. No production measurements or real supplier claims.

## Corner sleeves · v0.16

Use the existing storefront drawing defaults for the option labeled Brass corners. The finish is antique bronze. Generate one transparent image with four distinct orientations to preserve lighting and shadows. The asset contains hardware only. The desktop renderer aligns each quadrant with the outside frame and scales it in proportion to the moulding width. On very short rails, sleeves are clipped at the midpoint. Actual fit requires workshop review. The price, dimensions and work order are unchanged.

To regenerate, supply the trusted local vf-draw directory and Playwright with Chromium installed. The original used renderer revision 0827546f. The app needs neither tool at runtime.

```sh
NODE_PATH=/path/to/node_modules node tools/render-corners.mjs /path/to/vf-draw
```

The headless rendering check covers all four profiles across portrait, landscape and square openings. It compares both arms of each sleeve with bare rails, samples unaffected areas and checks that switching off the hardware restores the original rendering.

## Saved counter designs · v0.17

Keep the sales screen short. Save in one click using the opening size, profile and date as the visible reference. Store the selected measurements, options, product codes and seven retail amounts in a separate snapshot. The local practice folder uses plain JSON in `PictureFrameStudio/PracticeDrafts/Counter`. No purchase rate sheet, image, customer identity or payment information is required. Each save appends a file. This is a local practice design, with no production or customer status.

The standalone sample has its own list. Inventory designs require the same edition key. Reopening checks the chosen profile, mat combination and product codes, then uses current practice pricing. Changed amounts show the original value. If the product codes no longer match, leave the active design alone. Unreadable files are skipped. Confirm before replacing unsaved changes on open. Closing and starting over still discard unsaved changes. No cloud sync, automatic recovery or access controls.

## Practice PDFs · v0.18

The counter exports the current design, including unsaved changes. The customer copy shows the illustration, selections, opening, outside measurements and a single pretax retail total. The workshop copy shows the seven retail groups, rail width, glazing dimensions, hours and product identifiers. Neither copy receives supplier prices, margin or historical comparisons. Documents are marked as practice and contain no production authorization. The preview excludes extra openings and object placement.

Render the artwork stage alone and use the existing SkiaSharp PDF support and Inter fonts for selectable text. Print whole and fractional inches through sixteenths without rounding other sizes to the nearest fraction. Save a new local file only. Print from a PDF reader. The application sends nothing to a printer, customer or external service.

For sample checks, set `PFS_PDF` to an existing empty scratch folder when running the tests. Run `python3 -B tools/check-counter-pdfs.py "$PFS_PDF"` with Poppler installed. Review the rendered pages for clipping and legibility as well. Verify native file selection and physical printing separately.

## Practice pricing management · v0.19

Keep retail rules separate from purchase rates. Management previews a fixed 20 × 14 inch walnut and double-mat design using current local material costs, with three scenarios to test glazing, mounting and extras. The sample markup is 150 percent above cost (2.5 times cost). Markups are independent for the frame and mats. Other prices are retail USD. Hardware, backing, glazing and extras retain the provisional group assignments above. No tax, discount or supplier integration.

Save only on request, in numbered JSON files under `PictureFrameStudio/PracticeDrafts/Pricing`. Two sessions cannot overwrite the same revision. A corrupt latest revision blocks an estimate. Current designs keep the rates they loaded. Reopening reprices saved selections, preserving their hours, original retail groups and previous totals. A changed default applies only to new designs. Earlier versions of Studio ignore these pricing files.

Management is a separate entry point on the same computer, without authentication or shared storage. Keep real rates out until the pricing policy, access model and workshop examples are verified. The counter and printed documents continue to show fictional prices.

## Artist performance · v0.20

Keep this read-only view separate from selling and pricing. Test whether staff can distinguish a rise in traffic from a change in the share of sessions that produce orders. Each filter applies to both equal-length periods. A missing denominator displays a dash. A link tag cannot establish who shared it or which post caused a sale.

The fictional example counts each session once under one artist, work and source. Each paid order contains one print. There are no refunds, taxes or shipping in the sales figure. Artist names and work titles identify only these fixed examples. No network connection, customer identifiers, tracking or access controls are involved.

Before a real import, agree on stable identifiers, reporting timezone, attribution window, bot exclusions, refunds and how to count multi-work sessions and orders. Check totals against an independent aggregate report. Decide who may see gallery sales before sharing any artist view.

## Campaign links · v0.21

Use one fictional print per set of links. The two Facebook links share a source, medium and campaign. The content tag distinguishes the intended placement. The newsletter uses the email medium. Sample addresses use gallery.example. No campaign is saved, shared, tracked or opened.

The fixed exercise matches complete generated URLs exactly, including the artwork path. Campaign names normalize case, spaces and hyphens. Reusing the same code for the same print returns the same links. The example splits existing social traffic and marks one newsletter issue so the overview totals stay unchanged. Missing matches display no data and observed sessions without a purchase show zero orders.

Before real reporting, define durable campaign and artwork identifiers, reconcile redirects and missing tags, and test duplicate imports. A forwarded link still carries its original tags. Keep gallery financial details private pending an explicit sharing policy.

## Framing jobs · Dec 28 planning review

[Trial plan and engineering checks](jobs/README.md). Test an accepted customer-owned framing job through pickup before expanding customer administration. The first engineering question is whether a price can survive a rate change, a restart and a retried save. Keep the existing draft behavior. Storage, business rules and replacement remain open. No job feature ships with this plan.

## First accepted ticket · v0.22

The standalone counter now reviews a saved design using the current rates. Editing an input clears approval. Acceptance rechecks the saved snapshot against the current practice files. A ticket holds the reviewed design, seven amounts, pricing revision, rate sheet date, simulated receipt, alias, piece, claim reference, promise date and acceptance time. No repricing or draft file is needed to list tickets.

Use SQLite locally for this exercise. One committed row contains the complete first acceptance. The saved design UTC timestamp is a uniqueness key for this trial. A duplicate timestamp with multiple saved files blocks acceptance. An identical retry recovers the same ticket. Changed input for an accepted design requires a separate copy. Move to durable design and action IDs before import or multiple writers. The external JSON files have no shared transaction with SQLite. Use one operator on one computer.

Local tests covered a failed insert, retry, current rates changing during review, missing costs, ordered tickets and a fresh headless Jobs window. A separate three-process exercise increased fictional rates. The editable total rose from $285.50 to $455.50 while the accepted ticket retained $285.50 and $185.50 due. Physical desktop use, power loss, production recovery and the full five-job trial remain unverified.

Next test a handoff at intake. Match the tag and record condition and location before any production action. Job documents, revisions, authenticated actors, workshop steps and settlement are still pending.

## Intake and custody · v0.23

An independent Claude review recommended a separate event table. Keep accepted snapshots intact. An empty history means awaiting intake. Require a matching ART tag on each action. A claim reference cannot substitute. Record receipt once, then append moves and condition reviews with staff alias, UTC time and a per-ticket sequence. Show times locally and order by sequence. Record the actual destination after arrival. No in-transit state yet.

Moving never clears damage. Require a note for a concern or any review. A clear condition at the workshop satisfies intake checks only. Staff aliases are self-reported. The exercise allows a simulated reviewer to clear a concern. Ask who may do that before operational use. No production, materials check, payment, release, photography or gallery copy allocation.

SQLite checks the expected history version and writes the event in one transaction. A repeated operation with identical details recovers the recorded entry. Stale submissions require review and confirmation. On an uncertain write, retry unchanged or close and inspect the history. Unreadable tickets appear separately. Database triggers discourage accidental edits and deletion. They do not provide access control.

Tests cover incorrect tags, missing fields, movement during a hold, stale forms, locked writes, retries, reversed clock order and isolation of unreadable tickets. A separate process trial opened a fictional v0.22 ticket, received and moved the piece in v0.23 and confirmed the workshop location, condition hold and unchanged balance after reopening. Physical labels, scanners and staff use remain unverified.

## Workshop preparation · v0.24

Berin reported a positive initial v0.23 trial. The exact cases exercised are unknown. Claude reviewed a fictional workshop scenario and highlighted a return trip and two jobs competing for the same material. Require a fresh check after every intake event, including leaving and returning. Ask staff to physically set materials aside for the specific job. This is a manual assertion. The app cannot establish exclusivity or reserve stock.

The queue reads accepted selections without current pricing. It omits financial details. A check requires an exact tag, staff alias and independent results for design and materials. Require a note for a hold or its resolution. The latest check supersedes prior outcomes without modifying the accepted design. Rechecking cannot approve a substitute or change a price. Condition concerns and non-workshop locations take precedence. A new shortage revokes prepared status.

SQLite stores checks by ticket, intake version and check sequence. A transaction rejects stale entries and accepts an identical retry only once. The queue is a snapshot. Refresh after another window makes changes. The current design has one immutable revision. Bind checks to a specific revision before adding amendments. No start action exists. Revalidate condition, tag, material availability and design at the point work starts.

Open questions include how to mark physical materials as reserved, who may clear discrepancies, and what evidence permits a job to begin. Test those with fictional jobs before any operational use.

## Production and inspection · v0.25

The prototype uses Counter as the pickup location. Staff should verify where completed pieces actually wait. A pass at Workshop permits exactly one direct recorded move to Counter. No intervening checks, hold, condition review or detour may reuse that pass. Clearing a concern alone never restores readiness. A piece that lost readiness must return to Workshop and be checked, resumed, finished and inspected again. This conservative exercise needs staff review.

Claude reviewed a fictional handoff scenario and flagged a hold during transfer and a delayed inspection after rework. Each production command checks the current intake version, preparation count and production sequence inside one SQLite transaction. Replaying the same operation returns the existing entry. The receipt, money and accepted design remain unchanged. An old inspection cannot apply to a later finish. A rework note stays open through progress until a fresh finish. Work history shows self-reported aliases and local times in reverse sequence.

Use one local operator at a time and refresh after another window changes a ticket. The job still has a single accepted design revision. New design revisions will require explicit binding before use. No authentication, independent inspector requirement, machine control, real production authority, stock reservation, payment, release or customer contact. Test roles and physical handoff before treating these proposed transitions as policy.

## Practice pickup · v0.26

The counter records one exact remaining payment, then a separate release. A full deposit skips settlement. A new condition hold preserves the credit and prevents release. Recheck the claim, tag, balance, inspection and custody versions in the release transaction. The release row also establishes final custody. Completed pieces cannot move. No external payment, notification, card information, refunds, discount, tax, authority model or release reversal is implemented.

Claude reviewed an invented interrupted handoff. Payment alone never produces the receipt. A separate handoff confirmation is required after verification. The claim is hidden after acceptance. The prototype assumes the claimant holds the reference, and has no lost-claim procedure. Staff aliases are unverified. Before any real pilot decide how to issue and replace claim references, identify authorized recipients and handle disputes or corrections.

For the PDF checks set both PFS_PICKUP and PFS_PDF to an empty scratch directory during the test run. Run python3 -B tools/check-counter-pdfs.py DIRECTORY --pickup. The desktop walkthrough uses the real local store in an isolated temporary folder. It exercises design and acceptance, workshop commands including rework, counter transfer, interrupted payment handoff and reopening a receipt. Physical handoff, printer and native file picker remain unverified.

## Next evidence

1. Try the fictional lookup on Kubuntu/KDE, Windows and macOS. Check keyboard-only operation, scaling, screen readers, sign-out needs, scanning and time to find the correct proof. Record mistakes and extra steps. Get staff feedback when available.
2. Confirm how individual holds work today and which sales paths can bypass them. Compare existing products against the same fictional scenario before building a transactional service.
3. If warranted, test two galleries with identical labels, two competing reservations, a lost response and a failed event write. Require isolation, one winner, safe retries and rollback. An offline snapshot cannot authorize a sale. A future shared service must enforce permissions and atomic changes.
4. Explore catalog, framing, work orders, sales, fulfillment, customer history, integrations and authorized knowledge lookup one task at a time. These are discovery topics.

No server, shared database, authentication, live integration, legacy migration, editing, mobile implementation or distribution is part of this prototype. Avalonia remains under evaluation.

## Dec 28, 2026 · Try a spoken design before automating entry

The operator can dictate a fictional design to an assistant, check the readback
and paste a constrained five-field line. Preview opens a fresh design. No
automatic saving, pricing changes, payment or release. The assisted trial
uses separate local records. The companion exposes preset milestones only
when enabled, plus two fixed documents. It has no job database connection.

Headless checks cover the handoff to Preview, save and checkpoint reset.
A packaged stdio test verifies the three tools. Direct voice integration,
device usability and human review of production and pickup are pending.
Learn which choices needed correction and which steps still took help
before adding more controls. Keep real feedback outside this repository.

A counter move now prompts for pickup only after inspection passes. Linux packages include a generic starter and printable guide. Personal trial materials stay outside Git.

## Dec 29, 2026 · Compare purchase costs before pricing

An independent review suggested the same-color, same-size board test and
effective-date checks. Supplier plus product code distinguishes the two surfaces.
Select the latest effective date on or before the comparison day, then the last
recorded correction on that date. Starting rates apply before the first change.
Saved comparisons retain copied amounts even after backdated corrections.
Keep sample stock definitions stable for this database version.

This trial reuses the frame layout and sheet fit calculations. It compares one
mat at a time, excludes labor and does not calculate a retail or selling price.
Area share assumes the remainder has value. Whole-sheet costing assumes no
reuse. Neither predicts a real cut plan. Ask whether the comparison clarifies
the cost difference before considering a larger catalog or job integration.
Physical device testing and workshop validation remain open.

## Dec 29, 2026 · Review price lists before changing the catalog

The initial material comparison received positive user feedback. An independent
review suggested previewing every change, keeping missing rows unchanged and
testing obsolete products. The new screen accepts fictional four-column rows.
It validates the entire list and saves it in one transaction. A stale preview
requires a fresh review. A zero price or a change above 50% is flagged. This
threshold is an exercise assumption. The single-item form handles dated
corrections. No direct supplier feeds or automated substitutions are enabled.

An added product enters the catalog on its effective day. Each subsequent
status must be on a later day. Discontinuation blocks new comparisons using
that item. Earlier dates and saved copies remain available. Changing a
specification requires a different code. The fixed comparison uses one board
per alternative with a three-inch border. Wider profiles, grain constraints,
quantity breaks and physical inventory remain outside this exercise.

The initial SQLite copy uses the backup API and a temporary destination.
This prevents older app versions from seeing unfamiliar product codes.
The two practice databases do not synchronize. Validate against fictional
lists before discussing actual catalogs or connecting pricing and orders.

## Dec 29, 2026 · Check the purchase basis before updating costs

This prototype uses a Studio-defined CSV template until an authorized sample
and actual purchasing terms establish a vendor format. A second opinion
recommended hand reconciliation by method and unit. The included fictional
invoice demonstrates this with three lines. The length calculator accepts
only per-foot length costs. Never substitute chop, box or retail amounts.
Column position is irrelevant. Missing, duplicate and conflicting inputs
block the file. Recheck the catalog version and original reviewed contents
inside a single transaction. Unchanged and omitted products are untouched.
No asset feed, supplier account, sales rule or inventory valuation is involved.

## Saved copy practice · Dec 29, 2026

Test one promise across a restart before expanding inventory. The separate
--copies window reuses the three fixed fictional gallery labels and movement
rules. SQLite serializes writers. Each change compares the selected history
inside the transaction, so even a canceled and replaced hold invalidates a
stale sale. Replaying accepted events preserves original timestamps. Refresh
is manual and there is no protection across computers or selling channels.

This small journal assumes fixed labels, enum values and sample bindings.
Before real intake define permanent IDs separate from labels, version the
event format and test recovery. Next, link a gallery-owned framing job to the
same physical copy through inspection without creating another saleable item.
Customer property must remain separate. A workshop transfer alone creates no job.

## Gallery framing · Dec 29, 2026

A transfer records movement. Starting an order after receipt is a separate
choice. The order lives on the copy so it cannot create duplicate stock or
customer property. Each of the three fixed samples has one reserved order ID.
Starting freezes a fictional acquisition amount and the five material amounts
for the selected mat option. Read the original practice product codes as of
today and check again on click. The catalog and journal are separate databases.
A change between that check and saving is possible. No inventory is deducted.

Require an inspection pass to return a started job, even after hold cancellation.
Failing inspection allows rework. Receipt still needs a physical check. Keep
the order through sale and buyer return. This exercise assumes one design per
print with no abandonment, redesign or added rework costs. Before extending
it, observe if people understand the difference between receipt and starting
work, and whether cancellation should pause the workshop. The v0.31 desktop
trial is still unconfirmed. No real copy, automatic repricing or live sale.

## Print financial history · Dec 29, 2026

Each journal event keeps the current cumulative costs for that physical copy.
A revision replaces the totals going forward and preserves the prior event.
The starting acquisition is a sample, editable on the financial screen.
Include rework in cumulative material and labor totals. The frame estimate
is a reference. An explicit copy fills the material field for review.
The cost per hour represents an internal cost, independent of retail pricing.
Round labor to cents away from zero before calculating direct cost.

A sale records a pretax amount and its costs in the same SQLite transaction
as the physical handoff. A stale window cannot complete either half. Direct
profit equals that amount less acquisition, materials, labor and other direct
costs. Margin uses pretax sales as the denominator and is blank at zero.
A buyer return assumes a full reversal, retaining costs on the unsold copy.
Resale uses the new price only. Older handoffs with unknown prices remain
unknown. General overhead, partial credits, tax and accounting integration
are outside the exercise. Confirm assumptions before real use. The UI trial
remains unverified on a physical desktop.

## Gallery profitability · Dec 29, 2026

Use the latest state of each physical copy once, including unsold holds.
Total direct profit divided by total pretax sales gives overall margin.
Exclude missing sale figures and unreviewed frame costs from money totals,
with coverage visible. A returned copy reenters unsold inventory. A resale
uses the latest handoff date. Elapsed time starts at original acquisition
and includes time away. Unknown dates stay out of speed comparisons.

Saved stock has one artist and three prints. Keep comparisons across three
artists in an isolated nine-copy example. Never join the separate traffic
exercise by title. An explicit sold format or linked frame order identifies
framed sales. Differences in whole-sale profitability cannot establish a
causal gain from framing. No overhead or partial refunds are modeled.

This snapshot refreshes on opening. Test whether staff can trace the total
to a print and identify incomplete data before adding reporting periods.
The headless exercise does not verify a real desktop or shop records.

## Purchasing and receiving · Dec 29, 2026

Test a single promised number within one of two fictional edition runs.
A supplier and expected cost belong to the purchase order. A matching
marking and invoice cost create a linked copy and initial financial record
in the same SQLite transaction. Competing receipt or cancellation attempts
recheck the selected order. The copy remains pending inspection. Preserve
the original receipt alongside later cost revisions. Sold numbers cannot
be reordered as new copies. A return follows the original record.

A temporary trial target illustrates a possible coverage rule. Pending
on-site checks and open orders reduce the suggested gap but never create
availability. Count proofs separately. Staff should review exceptions and
off-site stock before acting. No automatic buying, real vendor feed,
multi-line invoice or standing purchasing policy. Observe a wrong marking,
a price difference and an order canceled before arrival in the next trial.

## Collector profiles · Dec 29, 2026

Start with fixed aliases. Record artist interests explicitly. Within one
fictional artwork an exact mark distinguishes the numbered run and proofs.
Before expanding to more titles, scope every request to a stable artwork and
edition ID. A request is revocable interest. It grants no hold, priority,
permission to contact or authorization to order. Several people can ask.

The Collectors window creates a named phone hold through the existing copy
rules. Canceling releases the link and leaves interest alone. Sale and removal
of the buyer’s matching request commit together. Full return ends the link.
Derive activity from the original sale and subsequent revisions, preserving
the past buyer's record when a second buyer purchases the print. Display
workshop choices only when attached to that copy. Never infer current ownership
or infer who made an anonymous purchase. No customer data, production access
control, identity matching or messaging. Check whether staff notice the
difference between the original anonymous buttons and the named hold.

## Dec 29 · v0.37 · One staff workspace

Borrow the persistent navigation, contextual page actions, keyboard conventions
and bottom status strip from the earlier desktop shell study. Use existing
Avalonia controls. This is a local starting point for practice work. The
workspace reads the two existing histories. Its queue delegates edits to
the existing windows, so staff return to the same area and search. A button
that says New estimate starts a separate customer design.

Keep the gallery journal, customer job store, sample inventory and guided
exercise distinct. Studio reads current saved records on activation, refresh
and editor return. Missing or unreadable sources need an explicit warning.
Totals are snapshots, with no common transaction across the two stores.
A paid customer job stays open until handoff. A sold gallery print leaves
the queue but remains searchable. Prefer the collector’s active hold, then
a requested mark even when the print has yet to arrive, then purchase history.
An unavailable target must never silently open the first unrelated ticket.

The independent desktop review caught a sold-copy queue error, a collector
selection ambiguity and refresh losing a selected ticket or order. Regression
checks cover them. Estimate close/reset and retail rule close protections
apply to editors opened directly from the workspace. Save explicitly in
older entry points. The focused windows are still modal. Check keyboard
focus on return, larger fonts, small screens and speed on an actual desktop.

Maintain docs/glossary.txt with every new term or status. Each entry has one
term, a spaced em dash and a plain-language definition. A line starting with
a hash and space opens a topic. The same source ships as text and powers F1.
Validate unfamiliar wording with staff before treating it as shop policy.
See [the customer module proposal](customer-modules.md) before expanding
collector identities, contact fields or the customer job model.

## Dec 29 · v0.38 · Customers and collectors

Use the earlier client directory study as a pattern for a focused lookup.
The gallery owns its own roles. One customer may request a proof and bring in
artwork for framing. A person presenting a claim at pickup still has to pass
the original custody checks. The directory does not expose the claim.

The customer list is fixed for this trial. Two profiles deliberately share
the alias Aspen. A directory reference links a ticket only by explicit selection
at review or by starting an estimate from a chosen profile and accepting that
selection. Starting over or reopening a design clears the suggestion. Every
selection change clears approval. Keep saved designs independent of customers.

The optional reference is part of the existing accepted job snapshot and its
retry comparison. Old snapshots remain readable and unlinked. Mismatched or
unknown references make a ticket unreadable instead of guessing. An incorrect
but valid selection between two identical aliases is still possible. There
is no reassignment or merge operation. Earlier builds cannot display the link.

Try the chooser with staff. Ask which additional non-sensitive clue would
help them distinguish customers when both have the same role. Defer contact
storage, multi-gallery access, real personal information and package extraction.

## Dec 29 · Reuse identity and access infrastructure

Treat separate authentication, product and platform administration as a
design direction across products. Distinguish tenant staff administration
from platform operations. A user may hold different roles by organization.
Consult the modernization project's current host boundaries, authorization
and tests before implementing these capabilities. [Tenant access design and
first test cases](tenant-access.md). No live identity or hosting choice follows.

## Dec 29 · Public artwork catalog comes first

The [Artwork Hub](artwork-hub.md) is a working name for a separate nonprofit
project. Its first purpose is a free public reference for anyone to read,
contribute to and build applications on. Studio is one potential consumer.
Artist and publisher verification adds provenance. Invitations govern
private collaboration only. Public API and bulk access are proposed paths.
The service, licensing and moderation details are still open.

## Dec 29 · Open-source direction for the Hub and shared core

The owner wants the Hub and its reusable core libraries and modules to be
open source. Keep the public build independent of proprietary product code.
[Open-source design](artwork-hub.md) records the clean-build test and
licensing decisions still needed. Existing product licenses remain in place.

## Dec 29 · Earlier desktop licensing discussion (superseded)

The owner is considering open sourcing PictureFrame Studio itself. This is
a separate decision from the open-source direction for the Artwork Hub and
shared core. The current [license](../LICENSE) remains unchanged. The
embedded Shopify installation and Bodywork Buddy are outside this proposal.

Evaluate the full desktop workflow with a fictional independent gallery.
Can a second team build it from scratch, manage a numbered print and a
framing job, and retain its own records without an account on our servers?
Compare the value of outside contributions and independent operation with
maintenance, support and release responsibilities. Optional hosted backups,
managed updates and support are business options to explore.

Before any release, review ownership and provenance of code, frame images,
examples, documentation, repository history, bundled runtimes and dependencies.
Check [storage notices](licenses/job-storage.md) and [companion notices](licenses/guide.md).
Keep private records and configuration out. Decide software licensing and
distribution terms separately. No publication or license change was requested.

## Dec 29 · Decision to open source PictureFrame Studio

The owner chose an open-source desktop application with a self-managed path.
The [project direction](open-source.md) records optional paid hosting,
backup and recovery, multi-location synchronization, installation, migration,
managed updates, training, support and integration services. These are
proposals. This decision is specific to the desktop project. Keep the
embedded Shopify installation, other products and private records separate.

## Dec 29 · Apache License 2.0 for PictureFrame Studio

Berin Iwlew selected [Apache 2.0](../LICENSE) for his original work in
this desktop project. Preserve [NOTICE](../NOTICE) and third-party terms
in distributions. This supersedes the proprietary default for this project.
Other repositories, the proposed Artwork Hub catalog, third-party images
and underlying business records remain outside this decision. Public
distribution and repository visibility are separate release steps.

## Desktop previews · Dec 29, 2026

Build self-contained archives on Linux x64, Windows x64 and both Mac
architectures. Keep one packaging script and preserve the Linux practice
folder command. Keep the optional checkpoint beside the app so writing a
milestone leaves the Mac bundle intact. Packaging and publication are
separate. See the [device checks and release gates](releases.md).
