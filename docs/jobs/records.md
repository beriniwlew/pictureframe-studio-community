# Records and ownership

Proposed logical model for one piece per job. Use opaque IDs within the gallery. A person's name, a title, a fraction and a filename can all repeat.

| Record | Owns | Rule |
|---|---|---|
| Artwork and edition | Artist, artwork identity, image area, full sheet size, edition and run | Keep artist facts separate from private measurements and sales. A full sheet and its image may differ. |
| Gallery copy | Gallery ID, physical label, edition, number or proof, location and hold | A job references the copy and hold. Inventory remains responsible for availability. |
| Customer piece | Intake tag, description, condition and custody history | Never create saleable gallery stock during intake. A claim reference is separate from the public ticket number. |
| Design draft | Editable selections, source reference and previous estimate | Repricing is allowed. Its saved totals are comparison evidence. |
| Job | Stable ID, display number, fictional alias, piece reference, due date, stage, blockers and current revision | One artwork source per job. Due date changes retain the old promise and reason. |
| Accepted revision | Number, time, actor, approval evidence, design snapshot, material and pricing references, seven retail amounts and total | Freeze values at acceptance. A source file path cannot reconstruct the promise. |
| Workshop record | Job and revision, materials check, work performed, inspection and rework | An old inspection cannot authorize release of a changed design. |
| Money entry | Unique action, job, time, actor, kind, amount and correction reference | Simulated only. Never store card details. Calculate balances from entries. |
| History | Job version, action ID, timestamp, actor, prior and resulting state, reason | A successful action and its history persist together. Rejections cannot advance the job. |

## What to freeze

Capture opening width and height, units, orientation, total mat border, ordered mat layers and codes, moulding code and width, glazing, mounting, labor hours, corners, groove and counts of openings and objects. Preserve the exact displayed retail groups in integer cents or exact decimal money. Include the applied rule and material versions and a calculation version. Make a deep copy of mutable lists.

A mock-up may omit details the workshop needs. The current renderer uses a fixed 0.22-inch reveal. A three-inch total border with two quarter-inch reveals would leave 2½ inches for the outer band. Confirm the measurement reference for every layer, groove and title drop separately. Distinguish visible image, paper, opening, glazing and outside frame. Flag missing placement or cut allowances for manual review. Never infer machine instructions from a preview.

## Balances and history

For an active job, balance equals the approved pretax total less simulated receipts plus refunds, adjusting for reversals once. A negative amount is a credit owed. In the full-refund cancellation exercise the collectible amount becomes zero and net receipts must return to zero. Retain the original sale amount and entries.

A physical move, a payment and a production step are independent. Recording one cannot imply either of the other two. Pickup commits the release and final custody event together. Use a new action ID for each intentional operation and the same ID when retrying it.
