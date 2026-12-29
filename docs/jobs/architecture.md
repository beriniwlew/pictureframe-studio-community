# Implementation plan

Decision proposal • No new dependencies or infrastructure approved

## Use the current boundaries

| Existing component | Reuse | Change needed for a job |
|---|---|---|
| [Counter draft](../../Core/CounterDraft.cs) and [reopen behavior](../../Desktop/CounterWindow.Library.cs) | Design selections, material references and previous estimate | Introduce a separate accepted job type. Reopening a job must never call draft repricing. |
| [Counter estimate](../../Core/CounterEstimate.cs) and [material costs](../../Core/MaterialRates.cs) | Fractional measurements, sheet fit, seven groups and rounding | Carry the applied versions into a review snapshot. Never calculate a historical total using today's rules. |
| [Counter PDFs](../../Desktop/CounterPdf.cs) | Existing customer and workshop layouts | A job copy must render from its approved revision, with ticket and revision visible. Preserve draft export separately. |
| [Copy ledger](../../Core/CopyLedger.cs) | Label checks, movement and condition tests | Keep stock separate. A local snapshot cannot authorize a real reservation. |
| [Frame layout](../../Core/FrameLayout.cs) | Visual preview and estimated perimeter | Require explicit workshop dimensions before treating an estimate as a cutting specification. |

Keep state transitions and invariants in Core. The desktop gathers inputs, displays failures and routes staff to the next action. Keep storage, PDF rendering and vendor interfaces outside Core. Reuse existing libraries where requirements match. Avoid creating a shared package for one consumer.

## First implementation ticket

**Reopen an accepted practice job at its agreed price.**

1. Write tests using fictional snapshots for a saved design, a changed rate, a missing rate and an invalid material code. Reject incomplete acceptance even if the draft contains an old total.
2. Add a review model and a command that accepts exactly the reviewed version. Return a job with an immutable first revision, tag, promised date and simulated deposit. Explicitly distinguish the active draft from the accepted copy.
3. Define a small store interface for creating, reading and listing jobs and applying one action at an expected version. Exercise it in memory first. A repeated action with identical input returns the same result. Reject conflicting reuse and stale changes.
4. Evaluate an isolated local SQLite store against the same tests. Check dependency licenses and native packaging before adoption. Commit the job, action ID, custody or money entries and history in one transaction. Keep current practice JSON files untouched. Do not split one job update across several files.
5. Add **Review for job** to a saved design and a minimal **Jobs** list. Review the seven groups on demand. Save only on explicit acceptance. A failed write retains the inputs and provides a safe retry. Verify by restarting the application and opening the accepted ticket with different current rates.

Exit when the restart and recovery cases in [the trial](validation.md) pass. An in-memory demonstration alone cannot meet this milestone. Defer the remaining job transitions to subsequent slices.

## Deployment boundary

Begin on one computer with one local writer. Test two stale views even there. Never use a shared database file in a synced folder to simulate multiple workstations. If both workshop and counter need concurrent updates, evaluate a single application service with a transactional database, stable identifiers and server-side authorization. Evaluate hosting cost, maintenance, recovery and connectivity before choosing a provider. No server or database product is committed.

Before any live pilot, prove user access boundaries, audit retention, backup and restore, upgrade rollback, secure storage and the authoritative path for each stock change. Verify whether a shared service is required. Offline copies must not authorize sales or releases. Keep commerce, supplier, accounting and cutting-machine integrations behind separate interfaces when real examples justify them.
