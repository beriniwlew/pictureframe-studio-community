# Customer and client modules · Dec 29, 2026

Design proposal for PictureFrame Studio 0.37. Only fictional aliases are supported.
No contact storage, product integration, package adoption or account linking is implied.

## What staff mean by customer

A collector requests a particular proof. Someone brings in artwork for framing.
A third person may present the claim at pickup. Even when all three use the same
display name, a request cannot reserve stock, an alias cannot authorize pickup
and a purchase cannot authorize marketing. Make these distinctions visible.

| Context | Owns | Must preserve |
|---|---|---|
| Collectors | Collector reference, alias, artist interests and mark requests | Multiple requests can coexist. The preferred mark is an active hold, then a request, then an earlier purchase. |
| Gallery inventory | Physical label, condition, location and commitment | One active hold per copy. A sale and the corresponding request update must agree. |
| Customer jobs | Accepted design, intake, custody, balance, tag and claim check | A paid job still needs release. A collector lookup cannot stand in for a claim. |
| Purchasing | Orders and receiving | An order becomes stock only on verified receipt. |
| Reporting | A read-only view of costs and sales by copy | Preserve the historical price. Distinguish unknown from zero. |
| Future contact directory | Only explicitly requested contact capabilities within one organization | Keep access decisions, contact permission and retention under the owning product. |

## Reuse sequence

1. Before changing a customer concept, inspect the modernization project's current
   domain rules, public contracts, persistence boundaries and relevant tests.
   Record which meaning matches and which differs. Use fictional examples.
2. Keep Studio's domain in Core. Application use cases coordinate permissions
   and transactions. Expose small read contracts for a chooser or detail view.
   The desktop supplies presentation. Storage adapters supply persistence.
   Start with these boundaries in existing projects. Separate assemblies when
   multiple hosts or dependency checks justify them.
3. Pilot standalone input checks for a single email address or phone string.
   Each product decides whether a field is required. Contact syntax cannot
   establish identity, deliverability, permission, a valid extension or region.
   Keep SMS routing, deduplication and legacy data handling local.
4. When both consumers need identical behavior, compare the same fictional
   cases with both products' rules. A candidate must work without product
   flags, UI, database, network access or product dependencies. Exercise
   each host with a pinned private package, locked restore and rollback to
   the previous version. Keep one maintained implementation and test suite.
   Resolve ownership and distribution terms before extracting or distributing.
5. Consider a shared component for editing contact methods only if both
   products agree on selection, ordering, validation and error semantics.
   Reuse behavior and test cases across native and web views. Keep rendering
   and product language local. Avoid making one product a dependency of the other.

## Studio trial · v0.38

[CustomerDirectory](../Core/CustomerDirectory.cs) provides a small read model
for the single fictional practice gallery. It maps four fixed profiles to
zero or one collector reference each. It selects jobs by the explicit directory
reference on an accepted ticket. Its job projection omits claim details.
The picker routes to the existing inventory and customer job workflows.

[Directory tests](../Tests/DirectoryTests.cs) cover duplicate aliases, unknown
references, old snapshots, changed selection, retries, return history and
the separate claim check. Multi-gallery authorization remains unimplemented.
Before supporting another gallery, scope the lookup by authenticated gallery,
enforce access in storage and test same-ID lookups across galleries.

## First Studio exercise

Try a read-only chooser with two identical fictional aliases. Show each gallery
reference and a useful distinguishing fact. A user explicitly selects the
collector. A job alias alone never preselects a collector. Test a missing
reference, the same identifier in a different gallery, and a stale hold.
A failed or unauthorized lookup must reveal no other organization's record.
Try simultaneous holds and verify that only one succeeds. A retry must not
duplicate the hold or sale. Keep the lookup independent of tag and claim checks.

## Development terms

- **Domain-driven design (DDD)** models the rules in the language of the people doing the work.
- **Bounded context** is the area in which a term has one precise meaning. A gallery hold and a condition hold differ.
- **Aggregate** is the group of facts and actions that must remain consistent together. Its root controls the changes.
- **Invariant** is a rule that must stay true, such as one active hold per physical print.
- **Value object** is a value compared by its contents, such as a validated marking within a run.
- **Shared kernel** is a small set of jointly maintained rules both products agree to keep identical.
- **Module** has an explicit responsibility and public contract. It can live in the same executable as other modules.
- **Contract** describes inputs, outcomes and failure behavior. An **adapter** translates between the contract and a specific host or storage system.
- **Tenant** means the organization whose records an authenticated operation is allowed to use.
- **Read model** combines facts for display. The workspace queue is an example. The owning workflow validates changes again.

## Basis for the proposal

Follow the dependency boundaries in [ABP modularity](https://abp.io/docs/latest/framework/architecture/modularity/basics)
and organize use cases as [application services](https://abp.io/docs/latest/framework/architecture/domain-driven-design/application-services).
Use [bounded contexts](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis)
to decide where meanings diverge. These are design references. Studio has
no new framework, hosting or service dependency.

## Evidence from the cross-product review · Dec 29, 2026

The independent Claude Fable 5.2 review and the Studio review agreed to
keep the customer models separate. The open question was whether to separate
contact validation in the existing product immediately. We tested that code
unchanged first. Defer extraction until a Studio use case requires contact
details and both products agree on the cases below.

A temporary .NET 10 harness evaluated fictional inputs against the existing
contact checks. All 14 predictions matched. These are observations about
one implementation, not approved gallery requirements.

| Check | Accepted examples | Rejected examples |
|---|---|---|
| Email | `art@example.org`, the same address with surrounding whitespace, `art+proof@example.org` | `art@example`, `Example <art@example.org>`, empty text, two comma-separated addresses |
| Phone | `555-0100`, `+1 (202) 555-0100`, `+44 20 7946 0000` | Six digits, an extension appended as `ext 4`, sixteen digits, a second plus sign |

Two additional probes matter for future design. The international example
passed general syntax and failed the North American normalization rule.
An unbalanced opening parenthesis passed syntax. Decide how the gallery
handles extensions, formatting and regions before adopting a validator.
A syntactically acceptable address proves neither delivery nor permission.

The review also found differences in required names, handling of old data
and monetary precision. Studio accepts aliases and validates cents. Preserve
the other product's existing names and decimal behavior in its own domain.
The independent review inspected source. It did not run the other product's
test suite. No library or customer information moved between products.

## Where to look next

Read [tenant access](tenant-access.md) before work on staff sign-in, roles
or platform administration. Staff membership has a different lifecycle from
a customer's relationship with a gallery. See [the directory exercise](workspace.txt)
for the current single-gallery trial and [the glossary](glossary.txt) for staff terms.
