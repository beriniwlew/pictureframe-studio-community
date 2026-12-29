# Trial script and replacement decision

These are proposed checks. No job trial has passed yet. Keep real examples and staff notes in a separately authorized private location. Only invented fixtures belong here.

## Before implementation

Walk through a routine job and an exception using the current process when staff are available. Observe what is written down twice, where a tag is attached, what authorizes work and what a second person needs to answer a status call. Confirm the first artwork source and repricing policy. If staff are unavailable, label assumptions unverified and run only fictional engineering exercises.

## Five fictional jobs

Use customer-owned pieces for these five jobs. Use a counter operator and a workshop operator, taking turns at one computer. Have the second operator begin after a restart without a verbal handoff. Ask for the stage, balance, piece location, promised date and next action. Record time, incorrect answers, help requested and any paper or legacy lookup. Use a fresh tag and ticket for each case.

| Case | Exercise | Required outcome |
|---|---|---|
| Ordinary | Customer piece, $400 total, $100 simulated deposit. Change current pricing to $450 and restart. | The accepted job still shows $400 and $300 due. Reject early pickup, failed inspection and a wrong claim. After rework, inspection, settlement and matching claim, release once. |
| Change | Start at $400 with $100 applied. Propose a $450 revision. | Show +$50. Before approval the old total stands. After approval the new balance is $350. Retain the previous copy and require fresh checks. Repeat with a decrease below the deposit and resolve the credit. |
| Shortage | A selected moulding becomes unavailable after acceptance. | Preserve the original code and promise. Block work. A substitute requires approval even if the total is unchanged. |
| Damage | Record damage after transfer to the workshop. | Keep custody visible and stop release. Record resolution and inspection independently. A financial adjustment alone cannot clear the condition. Repeat at Ready. Clearing the damage flag must leave pickup blocked until a new inspection passes. |
| Cancellation | Cancel after receipt and a $100 deposit. | Canceling stops production. Returning the piece alone leaves $100 to resolve. Simulate refund once and verify the returned tag before closing. Repeat in reverse order. Refuse a wrong claim even after the refund. For damaged returns, require the recipient’s acknowledgment and a recorded disposition. |

The dollar amounts are test inputs for the job rules. They do not predict a price from the counter. For a desktop run use the displayed total and recompute the expected balance independently.

## Engineering checks

- Force failure before commit and restart. No partial job, receipt or history row may remain. Simulate a lost response after commit and retry. Exactly one job and deposit must survive.
- Reload with changed or missing rate files. Both job documents still show the approved revision. A new draft with missing rates remains blocked. Customer output omits costs and private notes.
- Edit in two views. The second save must identify the stale version and request review. Retry a pickup action and prove custody changed once.
- In the later inventory exercise, select a numbered print and a proof sharing a number. A different label, existing claim, unresolved damage or offline state must block allocation.
- Test keyboard entry, scaling, physical label readability and printed copies on actual equipment. Headless tests alone cannot establish usability.

## Replacement assessment

| Area | Evidence to obtain privately | Decision before proceeding |
|---|---|---|
| Pricing and fabrication | Compare several confirmed jobs line by line, including a complicated cut. Separate recorded retail, actual cost and amount paid. | Staff confirm labor units, rounding, waste, markups, grouping, material codes and dimensions. Investigate offsetting differences even if totals match. |
| Current system | Inventory open tickets, customer searches, reports, exports, supplier updates and daily accounting handoffs. | Identify tasks that still require a parallel ticket. Compare keeping or extending the incumbent with replacement. |
| Historical sources | Verify recoverable backups and versions of the existing database, legacy files and cutting examples. Preserve originals and identifiers. | Decide what must migrate, what can stay searchable and what is out of scope. An available file is not permission to import. |
| Migration rehearsal | On authorized copies only, map identifiers, duplicates, missing relationships, open commitments, balances and custody. | Reconcile counts, totals and exceptions against the source. Demonstrate repeatable import and rollback before cutover. |
| Operations | Test real workstation roles, outage behavior and recovery using invented data. | Prove permissions, backup restore and concurrent access safeguards before any real pilot. |

Continue the prototype when both operators can explain all five jobs unaided, no price changes silently, every piece and balance is accounted for and failure tests pass. Revisit the design if an ordinary job needs a parallel ticket. Passing this trial does not authorize migration, replacement or production use.
