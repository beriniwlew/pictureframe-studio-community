# Can the workshop finish what the counter promised?

Product proposal • Dec 28, 2026 • Based on v0.21 • Fictional desktop trial

**v0.26 update.** [The desktop exercise](../../README.md) covers acceptance, reopening, receipt, movement, condition review, workshop preparation, production, inspection, rework, counter receipt, simulated settlement and release. The remaining workflow below is proposed.

A staff member should be able to put down a job, come back tomorrow and answer four questions without reconstructing the transaction from a PDF.

- What did the customer approve, and what is due?
- Which piece is it, and where is it now?
- When did we promise it?
- What happens next, and who needs to act?

Start with one customer-owned piece and one pickup. This exercises custody without assuming every customer buys a gallery print. It is a test case, not a claim about the most common sale. All five initial scenarios use customer-owned pieces. A separate fourth development slice tests a labeled gallery copy. All prices are simulated pretax USD. No actual payment, production authorization or customer record is involved.

## Why this comes first

The counter already designs, prices and exports a workshop copy. A saved design deliberately uses current rates on reopen. A job needs to preserve the price that was accepted. The existing stock exercise separately demonstrates holds, damage and transfer. Neither a PDF nor an edition reference establishes custody of a particular piece.

An independent Claude review challenged building a customer directory and navigation first. This plan adopts its suggestion to follow one job through pickup and to restart midway. It keeps a stand-alone customer directory optional and leaves the storage choice open until a recovery test. No release dates or replacement decision follow from this plan.

## What each person sees

| Person | Starting point | Needed on the first screen |
|---|---|---|
| Counter | Saved design → Review for job | Changes since save, item tag, alias, promise date, one total and simulated deposit |
| Workshop | Jobs → Select ticket | Tag, location, approved design revision, dimensions, material codes, blockers and next action |
| Pickup | Jobs → Find by ticket or tag | Inspection, claim match, balance and release action |
| Manager | Job history | Who changed what, when, reason, previous and current revision |

Reuse the existing counter. Keep one Jobs list sorted by promised date, with overdue jobs plainly labeled. Show the job number, alias, stage, blocker, location, balance and next action. Keep purchase costs out of that list and out of customer documents. Role names describe tasks only. The trial has no access enforcement.

## Proposed build order

| Slice | Deliverable | Proof before expanding |
|---|---|---|
| 1. Keep the promise | Review a saved design, accept once, reopen an immutable ticket | A price change and a restart leave the accepted ticket intact |
| 2. Finish one job | Jobs list, receipt, workshop, inspection, simulated settlement and pickup | A second operator can finish the job without the first operator present |
| 3. Handle exceptions | Block, revise, rework, cancel and account for custody and funds | Five scenarios pass with no unexplained balance or missing piece |
| 4. Check inventory fit | Reference a labeled copy and check conflicting holds in a simulation | A proof and numbered print with the same number cannot be confused |

Pause new campaigns and hub features during this exercise. Defer scheduling, supplier ordering, multi-piece orders, shipping, customer accounts, accounting, live sales, AI, hosted services and data imports. Record any deferral that prevents an ordinary job. Reconsider scope before extending the prototype.

## Working documents

1. [Counter and workshop workflow](workflow.md) covers transition rules and exceptions.
2. [Records and ownership](records.md) defines the facts each step must keep.
3. [Implementation plan](architecture.md) identifies reusable code and the first engineering checks.
4. [Trial and migration assessment](validation.md) defines acceptance evidence and the replacement decision.
