# Reusable sign-in, tenant access and administration

Architecture direction · Dec 29, 2026 · Design only

Studio v0.38 is a single-gallery local practice app with fictional profiles.
It performs no sign-in or tenant isolation. The design below must be tested
before introducing real organizational records.

## One person, several responsibilities

Avery works at two galleries. At Lake, Avery can review estimates and accept
jobs. At Ridge, Avery can record workshop checks. Switching to Ridge must
clear Lake's search results, pending requests and open records. A Lake price
approval cannot carry over to Ridge. Avery's staff account is independent
of a collector with the same name. Never use a customer reference as a login.

## Who owns what

| Boundary | Responsibility | Candidate for reuse |
|---|---|---|
| Authentication | Establish the signed-in identity and manage its session. | Sign-in adapters, session lifecycle, sign-out and expired-session behavior. |
| Tenant membership | Connect a user to an organization in one product. Track active, invited and suspended access. | Membership lifecycle, verified active organization and isolation tests. |
| Tenant administration | Let authorized organization managers invite staff and assign permitted roles within their organization. | Invitations, role assignments and audit records. Each product defines delegable powers. |
| Product application | Authorize each operation against current membership, target record and applicable business rules. | Permission evaluation machinery. Keep gallery and practice operations in their respective products. |
| Platform administration | Run a separate operator console with explicit operator access and audited use cases. | Operator identity, authorization checks, audit format and admin shell conventions. No implicit customer access. |

A tenant is the organization whose records an operation concerns. A user is
the signed-in person. A membership binds that person to one product and tenant.
A role groups permissions on that membership. A permission names a specific
operation. A platform operator manages the service. A tenant administrator
manages one organization's staff. Treat these two grants independently.

## What the modernization project demonstrates

The source review found separate application, authentication and administration
hosts. Administration has its own contracts and use cases, derives the operator
from the authenticated session, and checks the console role separately. Its
existing role catalog and practitioner ownership conventions serve that product.
A gallery needs multiple staff accounts per tenant. Preserve the existing
product's semantics behind an adapter rather than treating a practitioner key
as a universal user or organization key.

## Reuse plan

- Start with a shared behavioral specification and fictional tests. Candidate
  library boundaries are identity references, memberships, permission decisions
  and audit events. Keep these independent of UI, database and hosting choices.
  Build the first package only after both products pass the same contract cases.
- Use established authentication libraries. For a future desktop sign-in,
  evaluate system-browser authorization code flow with PKCE under
  [RFC 8252](https://www.rfc-editor.org/rfc/rfc8252). Keep the desktop client
  distinct from the operator console. Sharing code leaves the choice of
  identity provider, account linking and deployment topology open.
- Resolve the actor from a verified session. Validate product and tenant
  membership at the service boundary. Scope reads and writes in storage,
  including lookup, export and background work. Follow the
  [OWASP multi-tenant guidance](https://cheatsheetseries.owasp.org/cheatsheets/Multi_Tenant_Security_Cheat_Sheet.html).
  UI visibility helps staff discover actions. Enforce permissions independently
  on the service. An allowed action must still pass domain checks.
- Keep separate product data, role definitions, grants and audit histories.
  Record actor, product, tenant, action, target reference, outcome and time
  without credentials or customer content. For privileged support operations
  require a separately authorized use case with a reason. Default to no access.
- Decide offline access explicitly before enabling it. The current local
  exercise provides no evidence of revocation, device trust or offline safety.

## First exercise for both products

Use two fictional tenants with overlapping local record IDs, one person with
different roles, a tenant administrator and a platform operator. The role
examples below are test fixtures, pending product decisions.

| Scenario | Required result |
|---|---|
| User has sales access at Lake and workshop access at Ridge | Each operation uses only the active membership. No union of roles. |
| A user supplies a different tenant or a matching local ID | A foreign record and a missing record produce the same lookup outcome. |
| Switch organization with a search in flight | A late response cannot populate the new workspace. Unsaved changes require a decision first. |
| Membership revoked after opening a job | Recheck current authority before saving. Reject the stale action with no business write. |
| Tenant manager tries to grant operator access | Refuse escalation and record the decision. |
| Platform operator has no gallery membership | No routine gallery reads, customer exports or job edits. |
| Same role label appears in both products | Neither product accepts the other's grants. |
| Authorized staff try to release artwork without a valid claim | The custody rule still blocks release. |

Next, implement this exercise with in-memory fixtures and a tested decision
table. Keep it separate from the sign-in UI. Review which parts of the two
products can share code after the results are in.

## Other candidates for reuse

Keep communication preferences, permitted recipients, message content and
delivery configuration under each product's control. Shared code could handle
delivery outcomes, retries and notification presentation if the two products
agree on duplicate delivery, failure and cancellation behavior. Test those
decisions using fictional messages and an in-memory sender. No real delivery
or transport change is part of the exercise.

For customer records, start with the [contact review and test examples](customer-modules.md).
Keep authorization independent of contact syntax, display names and customer
roles. The desktop prototype and the existing embedded Shopify app remain
separate. Neither supplies login credentials or staff grants to the other.

## Collaboration across organizations

Anyone should be able to read, contribute to and build apps on the free
[public artwork catalog](artwork-hub.md) independently of tenant membership.
The following applies only to acting on behalf of a publisher in a private
collaboration.

The Artwork Hub proposal adds a second question after
membership is verified. Which specific work or edition has the artist invited
this publisher to help maintain? An editor needs both an active publisher
role and permission for the selected resource. Test this with overlapping
memberships, a revoked invitation and a pending edit before building shared
access components.
