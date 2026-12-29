# PictureFrame Studio

A desktop prototype for independent galleries and frame shops. Follow an
individual print from acquisition through sale, design a frame or follow a
customer job through pickup. All exercises use fictional records. Use practice
data only. Local storage is unencrypted.

[Build and contribute](CONTRIBUTING.md) · [Open-source direction and service model](docs/open-source.md) · [License](LICENSE)

[Desktop previews and release checklist](docs/releases.md) · Linux, Windows and Mac

[Tenant access and administration design](docs/tenant-access.md)

## Customer directory · v0.38

Open Studio and press **Ctrl+4**. Compare Aspen D01 and
D04. Start a new estimate from a profile to carry its reference into job
review. The selection remains optional. Only acceptance links a job.
[Try the directory](docs/workspace.txt) · [Glossary](docs/glossary.txt)

## Desktop workspace · v0.37

Open **PictureFrame Studio.sh** in the Linux x64 package or run
`dotnet run --project Desktop --no-restore` after locked restore.
[Try the workspace](docs/workspace.txt) and use **F1** in an editor to search
the [glossary](docs/glossary.txt). Ctrl+1 through Ctrl+8 switch sections
in the workspace. Ctrl+F finds saved records. F5 refreshes them.

Today brings gallery stock and customer jobs into one queue. Each row opens
the relevant editor. Returning refreshes the saved record. The separate
sample catalog still opens with `--explorer`. Use only fictional records.

[Customer and client module proposal](docs/customer-modules.md) · [Decision log](docs/decisions.md)

Inventory Explorer has a read-only catalog and separate stock and artwork hub exercises. The four main artworks, ten main copies and all practice records are fictional. The landscapes are drawn in the app.

![Inventory Explorer showing numbered prints and a proof](docs/inventory.png)

**Product direction** · [A free, community-built catalog of artists and artwork for readers, contributors and independent apps](docs/artwork-hub.md). The first trial runs locally.

## Collectors · v0.36

Open **Saved Copies.sh** or run `dotnet run --project Desktop --no-restore -- --copies`.
Select **Collectors** in the bottom bar. [Try a request, named hold, sale and return](docs/collectors.txt).
Use fixed aliases only. This exercise has no personal information fields,
contact features or links to live customer records. Close earlier versions.
First use copies the latest available earlier journal version into
`PictureFrameStudio/PracticeCopies/copies-v6.db` under local application data.

## Purchasing and receiving · v0.35

Open **Saved Copies.sh** or run `dotnet run --project Desktop --no-restore -- --copies`.
Choose **Purchasing** to [order and receive an exact numbered print](docs/purchasing.txt).
Only receipt creates stock. Check the new copy before placing a hold. The
invoice cost follows the print through framing and profitability. Close
earlier versions first. On first use the newest available earlier journal
version is copied to `PictureFrameStudio/PracticeCopies/copies-v5.db` under
local application data. Later edits are independent.

## Gallery profitability · v0.34

Open **Saved Copies.sh** or run `dotnet run --project Desktop --no-restore -- --copies`.
Choose **Gallery profitability**, then **Explore 3 artists** to see the separate
fictional gallery. [Compare results and trace a saved copy](docs/profitability.txt).
Close older versions first. First use copies the newest available journal
version (v0.33, then v0.32 or v0.31) to `PictureFrameStudio/PracticeCopies/copies-v4.db`
under local application data. Later changes are independent.

## Financial history per print · v0.33

Open **Saved Copies.sh** or run `dotnet run --project Desktop --no-restore -- --copies`.
Choose **Financial history**. [Record direct costs, review a sale and try a return](docs/print-finance.txt).
The material estimate stays separate until explicitly copied. Use cumulative
amounts for this physical print. Save a revision to preserve prior figures.
Close older versions first. The first launch copies the v0.32 journal, falling
back to v0.31 if absent, into `PictureFrameStudio/PracticeCopies/copies-v3.db`
under local application data. Subsequent changes stay separate.

## Frame a gallery print · v0.32

[Try one copy through framing, inspection and return](docs/gallery-frame.txt).
Open **Saved Copies.sh** or run `dotnet run --project Desktop --no-restore -- --copies`.
Receive a held print at the workshop and choose ivory or suede. Compare the
saved material estimate and acquisition cost after restarting. Finish, flag
rework and pass inspection before transferring back. This gallery order
lives in copy history and stays separate from customer intake and job queues.

Close v0.31 before starting. First use copies its history once if present.
The new journal is `PictureFrameStudio/PracticeCopies/copies-v2.db` under
local application data. Later changes are independent.

## Saved copy practice · v0.31

Open **Saved Copies.sh** or run `dotnet run --project Desktop --no-restore -- --copies`.
[Try a hold across a restart and a competing sale](docs/copy-history.txt).
The three invented copies share a local SQLite history under the current
user’s local application data in `PictureFrameStudio/PracticeCopies/copies-v1.db`.
Refresh to see other windows. The app rechecks the selected history before
writing. This mode is independent of the temporary sidebar exercise, saved
customer jobs, pricing and any external sales channel.

## Review a supplier CSV · v0.30

Open **Material Costs.sh** or run `dotnet run --project Desktop -- --materials`.
Choose **Review CSV** to compare [a blocked file](docs/price-mismatch.csv) and
[a corrected example](docs/price-sample.csv) against [a fictional invoice](docs/price-review.txt).
Saving writes only changed practice costs in the shared v0.29 catalog.
[Public supplier research and open questions](docs/supplier-sources.md).

![Example supplier file review](docs/price-review.png)

## Supplier changes · v0.29

Run `dotnet run --project Desktop -- --materials` or open **Material Costs.sh**
and choose **Supplier changes**. [Try a new product, price list and discontinuation](docs/suppliers.txt).
Use fictional rows only. Supplier plus product code identifies one specification.
Select **Use in comparison** to replace the corresponding material explicitly.
Close v0.28 before opening this version. The first run copies the earlier
practice database to `materials-v2.db` in the same local data folder. Subsequent
changes stay in the version where you made them.

![Reviewing two practice supplier price changes](docs/supplier-review.png)

## Material costs · v0.28

Run `dotnet run --project Desktop -- --materials` or open **Material Costs.sh**
in the Linux package. [Try two ivory boards and a future change](docs/materials.txt).
The six fictional supplier items have a fixed starting catalog. Only purchase
costs are editable. The separate SQLite practice file lives under local
application data in `PictureFrameStudio/PracticeMaterials/materials-v1.db`.
Reopen to see changes from another window. An earlier comparison is a frozen
text copy. No cost flows into a sales quote, invoice, work order or retail rule.

![Comparing standard and suede material costs](docs/materials.png)

[Public research on historical cutter drawings](docs/cutter-research.md) is
separate from this prototype.

## Guided practice · v0.27

[Walk through one fictional design](docs/guide/Walkthrough.md) and [review feedback](docs/guide/Feedback.md).
Run `dotnet run --project Desktop -- --guided` or use [the Linux package](docs/guide/Setup.md).
Paste a confirmed setup line to preview a new frame. Saving remains a separate operator choice.
The optional milestone is off by default. [Companion notices](docs/licenses/guide.md).

Build and verify a private practice package in a new directory from the repository root. The printable guide requires Python 3 with ReportLab.

```sh
tools/package-guide.sh "$HOME/Downloads/Studio-trial"
python3 tools/check-guide-mcp.py "$HOME/Downloads/Studio-trial"
```

## Customer pickup · v0.26

[Try one fictional transaction from design through collection](docs/transaction.txt). Use v0.26 for every window. Earlier versions cannot display final payments or release and can show obsolete balances or custody. Practice data remains local and unencrypted.

After inspection and direct transfer to Counter, open **Customer pickup** in Jobs. Supply the original claim reference and ART tag. Keep the reference when accepting a design. Jobs hides it after acceptance. A forgotten reference blocks pickup in this exercise.

Record the exact simulated final payment and return to Jobs if the claimant leaves. Verify the claim and tag again before recording a separate handoff. Reopen **Practice receipt** to save a PDF. The receipt excludes claim information, staff details, product codes and workshop notes. Use only invented piece descriptions because they appear on the receipt.

![Fictional handoff after checking the claim and tag](docs/pickup.png)

## Production and inspection · v0.25

Open **Workshop queue** from Jobs or use `dotnet run --project Desktop --no-restore -- --workshop`. Keep all practice records fictional. Use the same version for Jobs and Workshop. Earlier versions cannot show this work history.

1. Select a prepared ticket. Confirm the physical tag, approved design and set-aside materials. Enter the ART tag and a practice alias, then select **Start work**.
2. Choose **Log progress** or **Finish for inspection**. Record what you did. Each step requires the tag and alias again.
3. Choose **Fail and request rework**. Try “Dust under the glazing.” Find the piece under **Rework**. Log progress and confirm the issue remains visible. Choose **Finish for inspection** again and record the repair.
4. Inspect again. Choose **Pass inspection** and describe the result. The piece is awaiting counter transfer. If you discover another defect before transfer, choose **Return for rework**.
5. After the piece arrives at the counter, open **Jobs** and use **Move artwork** to record the move to **Counter**. Refresh Workshop. Both views should show **Ready for pickup**. The balance is unchanged. No payment, release, or notification takes place.

![Workshop queue and failed inspection with a rework note](docs/production.png)

To test an interruption, choose **Report a hold or recheck** while work is in progress. A new hold suspends work. After resolving it, repeat preparation, resume with an explanation, finish and inspect again. Record condition concerns and location changes in Jobs.

## Workshop preparation · v0.24

Open **Workshop queue** in Jobs or run `dotnet run --project Desktop --no-restore -- --workshop`. Use fictional practice tickets only. The queue uses the same local practice database and sorts by promised date. Refresh after changes in another window.

1. In Jobs receive a piece in Workshop with a clear condition, or move a clear piece there. Open the queue and compare the physical piece with the accepted design. Verify the listed sizes before cutting. They are estimates.
2. Choose **Matches accepted design** and **Material shortage**. Enter the ART tag, a fictional staff alias and a note about the missing moulding. Save. Find the job under **Holds**.
3. Simulate setting aside the correct materials for this ticket. Verify both checks again, explain the resolution and save. Look under **Prepared**. Work has not started.
4. Move the piece out and back in Jobs. Refresh the queue. It needs fresh verification. A condition concern must be resolved in Jobs. Preparation never clears a condition hold.

![Fictional workshop queue with a material shortage](docs/workshop.png)

There is no stock reservation, production authorization or cutting-machine output. Earlier versions do not show preparation checks.

## Artwork intake and custody · v0.23

Open **Jobs** from the standalone counter or run `dotnet run --project Desktop --no-restore -- --jobs`. Earlier v0.22 tickets appear awaiting intake. This version adds history to the same local practice database. Older versions cannot display that history. Use fictional details only.

1. Select an accepted job. Note the ART tag and choose **Receive artwork**. Try an incorrect tag first. Enter the exact tag, a fictional staff alias and the physical location. Choose **Needs review** and describe a bent corner. Record the receipt.
2. Choose **Move artwork** and enter the tag again. Move from Storage to Workshop. The condition hold follows the piece. Only record a move after arrival.
3. Choose **Review condition**. In this fictional exercise, record a reinspection, choose Clear and explain the outcome. The workshop location and a clear condition together show **Intake checks met**. Moving away or recording a new concern removes that status.
4. Reopen Jobs. Check the history, current location and balance. A condition check cannot start production. Materials and design still need separate confirmation.

![Receiving a fictional piece into storage](docs/intake.png)

![Condition hold and chronological history on a ticket](docs/piece-history.png)

## Accepted practice jobs · v0.22

1. Start **Design a Frame** with `dotnet run --project Desktop --no-restore -- --counter`. Use the standalone example for a customer-owned piece. Select **Save design** then **Review for job**. Reopen a saved design for the same option. Save a copy after editing.
2. Enter fictional details only. Try River, Harbor watercolor, BLUE-14, a future date and a simulated $100 deposit. Compare any changed charges with the saved design, check the approval box and choose **Accept as job**.
3. Close the app. Open **Jobs** from the counter or run `dotnet run --project Desktop --no-restore -- --jobs`. Check the ticket, tag, promised date, agreed price and remaining balance. Jobs are sorted by promise date. One saved design produces one ticket.
4. In an isolated practice folder, change a material cost or hourly rate. The editable draft can reprice. Jobs keep the amounts accepted. Saving another copy permits a separate job.

![Review an estimate and simulated deposit](docs/job-review.png)

![An accepted practice ticket awaiting intake](docs/job-ticket.png)

The local SQLite file is under the current user’s local application data in `PictureFrameStudio/PracticeDrafts/Jobs/practice.db`. It is unencrypted. No real payments, personal data, authorization, production or gallery stock allocation. Existing PDFs still represent the editable design. See the [job plan](docs/jobs/README.md) and [storage notices](docs/licenses/job-storage.md).

## Campaign links · v0.21

Open **Campaign links** in Artist performance or run `dotnet run --project Desktop --no-restore -- --campaign`. The window carries over the artist and dates and compares all sources together.

1. Choose Ada Mercer and Stillwater at Dusk. Compare sessions and orders for the two Facebook links and the newsletter.
2. Change the print to see its separate results. Try a new campaign name such as Fall show. Each link updates and the sample results disappear.
3. **Use sample** restores the Summer preview name for the selected print. Closing the window discards edits.

![Three fictional campaign links and their sample results](docs/campaign.png)

## Artist performance · v0.20

Open **Artist performance** from Inventory Explorer with a work selected or run `dotnet run --project Desktop --no-restore -- --performance`. This offline exercise uses simulated sessions and sales for June 2026, independent of inventory and saved designs.

1. Start with Ada Mercer. Compare the seven days ending June 28 with the previous week. Sessions and orders both rose. How much did the order rate change?
2. Choose **Social**. Separate visits through the tagged Summer preview link from those with no tag. Someone else could have reshared that link.
3. Switch to **Last 14 days** and then Mira Bell to see traffic without any print sales.

![Fictional artist performance with daily sessions, sources and sales](docs/performance.png)

## Preview pricing rules · v0.19

Open **Pricing rules** from Inventory Explorer or run `dotnet run --project Desktop --no-restore -- --pricing`. Use fictional amounts. This screen is separate from counter design and has no login or permission enforcement.

1. With sample rates, change the hourly charge from 60 to 80 and the default hours from 2 to 2.5. Compare the seven groups on the right. The new-design example increases by $80. Switch examples to check different glazing and extras.
2. **Undo edits** returns to the current rules. **Save rules** creates a local revision. **Preview previous rules** lets you review the preceding revision, then save it as a new revision. **Try sample rates** fills in the original fictional values without saving.
3. Start a fresh counter design to use the new default hours. A reopened design keeps its saved labor hours and uses current rates. An already open design keeps its prices until you start over or reopen. The current estimate flows to both PDFs.

![Compare a proposed hourly charge and default hours](docs/pricing.png)

## Design a frame

Select **Design a frame** in the sidebar or run `dotnet run --project Desktop --no-restore -- --counter` for the standalone counter. The sidebar starts from the selected artwork. The standalone example opens with a sample landscape. Both use fictional pricing only.

1. Enter the artwork opening in inches, such as **16 3/8** or **16.375**. Pick the moulding, mat combination and glazing. The preview and framing price update as you work.
2. **Mounting, labor and extras** starts with standard mounting and two hours of labor. Adjust only when needed. Try brass corners, a V-groove or extra openings and objects to mount.
3. **View work order** shows seven retail groups. **Back to preview** keeps the selections. **Start over** or closing discards unsaved edits.
4. Select **Save design** to keep a local copy. Use **Saved designs** to reopen it from the same artwork or standalone counter. Each entry shows the original retail estimate. Reopening recalculates the design with current practice rates. See the difference under the estimate and previous amounts on changed work order lines. **Save a copy** keeps both versions.

5. Choose **Save PDF** and select **Customer estimate** for the design with one retail total or **Workshop copy** for seven itemized groups and material codes. Choose a new local filename. Open the PDF in your reader to print on US Letter. Use **Save design** separately to keep an editable copy. Both documents use the current estimate on screen.

![Saved designs on this computer](docs/counter-saved.png)

![Reopened design showing the change from its original estimate](docs/counter-reopened.png)

**Brass corners** now shows the antique bronze sleeves used by the gallery renderer. Each sleeve follows the selected rail width.

![Walnut frame with cast sleeves, collars and rivets](docs/counter-corners.png)

![Seven groups on a sample work order](docs/counter-order.png)

## Check a framing work order · v0.14

Choose **Check a framing work order** in the left sidebar. Select **Load fictional example**. Studio highlights the $9 difference on moulding. Change the glazing rate from 35 to 26. The subtotal now matches, but two charges differ. Clear one rate to see the partial amount and the next missing input. Loading the example replaces all entries with fictional values.

The window accepts manual entries or two space-separated lines under **Paste an anonymized case**. Optional third line for product notes. Use decimal inches and total margins from the opening, smallest first. Enter zero for unused trailing layers in pasted data. Use only authorized, anonymized inputs. Closing discards the session. The system clipboard and clipboard history are separate.

![Fictional work order and independent trial](docs/order-check.png)

## Compare material costs · v0.12

1. Find **SW-109** and press **F6**. With the sample costs, Design A uses $34.67 of walnut, $6.16 of ivory and $8.47 of brass for a total of $49.30. Open **Estimate in USD** for quantities and product codes.
2. Select **Customize**. Change the moulding, mat colors or layer count and watch the material total. Try 30 for the print, 20 for labor and other costs, 100 for the unframed price and 150 for the framing charge. Check the amounts again after changing a design to see profit.
3. Name the pair and choose **Save both**. Open **Material costs** to edit the latest practice codes, purchase costs, sheet sizes and moulding waste. A blank is unknown. Use zero only for a free item. **Save costs and update both** recalculates both designs and sets local defaults.
4. **Open pair** restores the saved costs. Earlier v0.11 pairs keep their manual amounts. Choose **Use latest costs** to recalculate with the newest list. Save again to keep a separate copy. Save before changing artwork or closing the window.

Use fictional numbers only. Practice files are plain JSON under the current user's local application data folder in `PictureFrameStudio/PracticeDrafts`. New rate sheets go in its `Rates` folder. They contain internal costs. Keep them private. No catalog, storefront or workshop records are changed.

![Two framing estimates with moulding and mat costs](docs/costs.png)

## Try the artist workspace · v0.10

Open **Explore artwork hub** and choose **Try artist view**. Leave the offline simulation off. Work with the fictional painting provided. No file upload, account or internet connection is needed.

1. Confirm the title and story. Watch the gallery preview. The original details, edition and sample illustration start private.
2. Confirm the print edition and choose **Gallery view only** for the sample. Choose **Show in both practice galleries**. Switch galleries. Each can see the same record and neither has gained stock.
3. Return to the artist view. Edit the story and notice its confirmation clears. Uncheck the edition and set the image to **Private**. **View galleries** leaves the earlier version visible. Return and choose **Replace both practice copies** to update them.
4. **Withdraw from both** removes the trial record and keeps your draft. **Reset artist trial** also restores the starting example. Closing the hub clears the entire exercise.

![An artist comparing confirmed facts with the proposed gallery view](docs/artist.png)

## Explore the artwork hub · v0.9

Choose **Explore artwork hub** in the sidebar. This window simulates two galleries in one session. Closing it resets the trial.

1. Start with **Blue Passage** in North Gallery. Try linking canvas. Both editions have a 7/60, but this print is on cotton paper. Link cotton paper instead.
2. Choose **Simulate artist update**. Accept the sheet size and image, then dispute the run size. Compare the saved dimensions with the private measurement. The new image is internal only and the listing preview withholds it. The print still reads 7/60.
3. Switch to **South Gallery**. Link canvas and defer the sheet change. Compare the location, price and saved size. Switch back to North and open **Gallery review history**. Unlinking clears active choices and keeps past actions in the session.
4. Turn on **Simulate offline**. Review the saved location, then select **Salt Marsh**, a local record. Compare **Last Light**, an original only, and **Pine Sound**, an original with a print edition and a proof held at North.

![North Gallery reviewing three artist corrections while preserving a private hold](docs/catalog.png)

## Move a print · v0.8

Open **Practice a stock hold**. Changes last until you reset or close the practice window.

1. Confirm the label, location and condition of **7/60**. Select **Traveling show** and choose **Send copy**. The gallery remains the last confirmed location while the print is in transit.
2. Enter **SK-703** and press Enter. That label belongs to the proof. The print stays in transit. Switch to the proof and use **1 in transit →** to find the shipment again.
3. Enter **SK-701** and choose **Confirm arrival**. Check the history for the dispatch and receipt times.
4. Send the print back to **Gallery**, receive it with **SK-701** and check it again before offering it. Try moving it to **Cabinet A2** or **Cabinet B4** next.

![A wrong label leaves the numbered print in transit to the traveling show](docs/movement.png)

## When a physical check fails · v0.7

Open **Practice a stock hold**. Confirm 7/60 and place a phone hold. Under **What went wrong?**, select **Damage found** and choose **Flag copy**. The sale is blocked and the customer’s hold remains visible.

- Switch to 8/60 and use **Review 1 copy** to go back. With multiple flagged copies the button cycles through them.
- Cancel the hold. The damage flag survives cancellation.
- Choose **Mark resolved and recheck** only after imagining the issue has been addressed. A separate physical check is still required. If a problem remains, flag it again.
- Try the same exercise with a missing print or mismatched label. No other copy is automatically substituted.

![Practice record with damage blocking a sale while a phone hold remains](docs/inspection.png)

## Practice a stock hold · v0.6

Select **Practice a stock hold** in the sidebar. This separate exercise uses three fictional prints. It illustrates possible operating rules for discussion. Closing the window discards the exercise.

1. Start with **7/60**. Try **Hold by phone** before confirming the copy. Then confirm it and place the hold.
2. Try **Hold at counter** on the same print. The first hold remains. Switch to **AP 7/10** and check that the proof has its own history.
3. Return to **7/60**, choose **Workshop** and click **Send copy**. Receive **SK-701** at the workshop, then **Cancel hold**. The print is still away. Send it back to **Gallery**, confirm arrival and inspect it again.
4. Try a second path. Place a hold, sell to the holder and receive a return. Inspect the copy before offering it again. **Simulate offline** blocks changes to the practice records.

![A canceled hold with the physical copy still at the workshop](docs/hold.png)

## Try it

From this folder with the .NET 10 SDK installed, run

```sh
dotnet restore --locked-mode
dotnet run --project Desktop --no-restore -- --explorer
```

1. Open **Stillwater at Dusk**. Compare the sold 3/50 with the available artist’s proof AP 3/5. Select either row for its last activity.
2. Use Ctrl+F or Command+F, type **SW-109** and press Enter. Type **SW-104** and press Enter again without clicking the search box. The summary should change from Available to Sold. This simulates two keyboard-style scans.
3. Press Esc to reset. Search **Mercer** and try **Available only**. The summary counts available copies among the matching rows for the selected artwork. A single match shows its own status.
4. Search **3/** to compare both copies numbered 3. Complete it as **3/5** for the proof alone. **9/50** should return no matches.
5. Reset, select a copy and turn on **Simulate offline**. The selected copy stays in place. Locations remain visible as saved details. Availability needs confirmation. This is a simulation with a fixed snapshot, with no network or persistent cache.

## Artwork details · v0.3

Search **3/**, press Enter, then use the down arrow to select **SW-109**. Choose **Artwork details** or press **F4**. Compare the full edition with the availability of the matching copies. Use the up and down arrows on the list to compare histories. Press F4 again to return to the compact view. Your search and selected copy stay in place.

Try **NP-271** to see a missing source. The sample record names are illustrative references only. No documents are attached.

![Artwork details for the selected proof](docs/details.png)

## Compare frames · v0.4

Select **Stillwater at Dusk**, then choose **Compare frames** or press **F6**. Pick **Natural oak** on the right to compare its navy mat with walnut and ivory on the left. The artwork stays the same size in both previews. The measurements estimate the outside size of each sample. Use **F4** for the edition and copy history while comparing. F6 returns to the overview.

Each artwork starts with its sample frame on the left. Changes remain temporary until you save both designs. Switching artworks resets the pair. No choices are saved to the catalog, quoted or ordered. Colors and sizes are illustrative and unsuitable for cutting materials.

![Same-scale comparison of walnut and oak frames](docs/framing.png)

## Customize a frame · v0.5

Search **SW-109**, press **F6**, and select **Customize** on the right. Try natural oak, a 1.75-inch rail and a triple mat with a total width of 3 inches. Choose navy, brass and ivory from top to bottom. The estimated outside size is 33.5 × 21.5 inches. The left preview stays unchanged.

- **Done** hides the controls and keeps that preview on screen.
- **Reset** restores the starting preset on that side. Choosing another preset replaces the custom design.
- **No mat** removes all mat width. The other options share the total width among the layers.
- Changing artwork clears the current comparison. Use **Save both** before switching.

![Custom oak frame with a triple mat beside the original walnut sample](docs/designer.png)

## Development

Run `dotnet build --no-restore` and `dotnet test --no-build` after restoring. Desktop checks run on pull requests or manual dispatch for Linux, Windows and macOS. Headless tests do not verify installed behavior on real devices.

See [design and next steps](docs/decisions.md) and [agent guidance](AGENTS.md).

## License

Copyright © 2026 Berin Iwlew. Original PictureFrame Studio source code,
documentation and examples are licensed under the [Apache License, Version 2.0](LICENSE)
(`Apache-2.0`). See [NOTICE](NOTICE) for attribution.

Third-party materials retain their own terms. See the [desktop](docs/licenses/desktop.md), [storage](docs/licenses/job-storage.md)
and [companion](docs/licenses/guide.md) notices. This software license grants
no rights to customer records, gallery data or artwork supplied by others.
