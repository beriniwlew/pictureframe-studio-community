# U.S. framing supplier data • December 29, 2026

## What the public evidence supports

- Larson-Juhl lists the same suede color as [A3706 in 32 × 40](https://www.larsonjuhl.com/en-US/matboards/artique-suede-jet-black-32-x-40-a3706.html)
  and [A3800 in 40 × 60](https://www.larsonjuhl.com/en-US/matboards/artique/artique-suede-jet-black-40-x-60-a3800.html).
  Check the exact code and size. Verify availability separately with the supplier.
- An [older U.S. price list, page 12](https://shop.larsonjuhl.com/media/Resources/LJ-Price-List-US-v2-gah37aycu3.pdf#page=12)
  separates box, length and chop costs. This is evidence of different purchasing
  methods only. No prices from that document were used.
- [LifeSaver](https://www.lifesaversoftware.com/vendor-integrations) lists
  Larson-Juhl among its vendor integrations. [FrameReady’s vendor update
  analysis](https://frameready.com/help_fr14/Analyse_Vendor_Updates.htm)
  shows how a shop can review changed prices and percentages before committing.
  A vendor relationship with another application establishes no access for Studio.
- The [Larson-Juhl Image Bank](https://www.larsonjuhl.com/en-US/image-bank)
  describes marketing images and templates. I could not verify an item-by-item
  texture feed, calibrated color samples, or permission to redistribute assets
  with desktop software. Use physical samples for color decisions.

## What the prototype assumes

The CSV column names and sample records are invented. The calculator consumes
length moulding per foot, sheet products per sheet and hardware by kit. It
cannot account for cut-to-size orders, quantity breaks, box conversion,
account discounts, freight or labor. A CSV updates replacement costs only.
It does not change the recorded purchase price of inventory already on hand.

## Before an actual supplier connection

Ask the supplier whether a U.S. dealer may obtain a documented, account-specific
file or feed, how price levels and effective dates work, and how product codes,
size changes and discontinuations are communicated. Ask separately about image
uses, caching, redistribution and refresh requirements. No account was accessed
and no update frequency, API, current cost or export entitlement was verified.

With authorization, reconcile several invoice lines by hand in private.
Match supplier, code, dimensions, purchase method, currency, unit, net cost and
date. Resolve each discrepancy before designing a vendor-specific adapter.
Keep actual invoices, credentials, files and images outside this repository.
