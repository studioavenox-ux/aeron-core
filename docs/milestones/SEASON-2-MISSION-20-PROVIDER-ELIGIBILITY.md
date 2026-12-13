# AERON — Season 2, Mission 20: Provider Eligibility & Durable Accounting Readiness

**Branch:** arena/mission-20-provider-eligibility  
**Parent:** Mission 19 — Offline Free-Route Scheduler & Usage Accounting  
**Product objective:** 1,000,000,000 provider-reported successful input-plus-output tokens per calendar month at ₹0  
**Status:** Provider compliance gates implemented in the offline catalog; durable production persistence and real provider routes remain blocked.

## 1. What changed

Mission 20 adds a provider-level eligibility profile to the Mission 19 route catalog. A model route is selectable only when both its route-specific checks and every provider-level check pass.

A provider profile must explicitly establish:

1. **Provider terms:** official terms have been reviewed and are allowed for the intended use.
2. **Proxy / relay permission:** the provider permits the intended routed/API usage through the approved gateway. A free model is not automatically eligible for proxying.
3. **Account-holder eligibility:** the account holder is eligible under the provider's minimum-age and consent conditions. Unknown, ineligible, and guardian-consent-required states are excluded until eligibility is properly established.
4. **Regional eligibility:** the provider makes the free API offer available in the account holder's region.
5. **Zero-cost status:** the recurring offer is verified as zero-cost, with no payment method or deposit requirement.
6. **Fresh evidence:** current official HTTPS evidence exists for both the provider terms and the free offer, with a UTC review timestamp.

The scheduler fails closed on Unreviewed, Caution, Avoid, GuardianConsentRequired, Unknown, Restricted, PaymentMethodRequired, DepositRequired, Paid, Missing, and Stale states. Model routes marked ApprovedZeroCost cannot override a failed provider-level eligibility gate.

No real-world provider is pre-approved by this change. Tests use the reserved .example domain only as synthetic evidence. A real provider registry remains empty until official evidence and account-holder eligibility are reviewed and approved.

## 2. Current free-tier evidence — not an entitlement

The upstream OmniRoute release documentation v3.8.56 points to its free-tier methodology document version 3.8.50, last updated 2026-11-24 and last audited 2026-11-23.

That document reports approximately **135 million documented recurring free tokens/month** after shared quota pools are counted once. It separately reports approximately 677 million when live model rows are summed without deduplicating shared pools, and approximately 11.8 billion when ended offers are included. The same document says the ended-offer headline is historical rather than usable capacity.

It also states that:
- OmniRoute does not grant the quota; it catalogues third-party offers.
- actual usable capacity may be lower, including zero on a fresh installation;
- uncapped free offers have no published monthly token allowance and cannot be added to a quantified total;
- payment/card/deposit-gated offers, region/identity-gated offers and providers marked unsuitable by the terms review must not be counted as ordinary steady free capacity;
- shared quota pools must be deduplicated rather than counted once per model ID.

Sources:
- https://github.com/cheaper-inference/OmniRoute/blob/release/v3.8.56/docs/reference/FREE_TIERS.md
- https://github.com/cheaper-inference/OmniRoute/tree/release/v3.8.56

**Planning conclusion:** the published quantified recurring catalogue is far below the 1B/month goal. The number is a public catalog estimate, not a promise, not a user-specific entitlement, and not a verified route on this AERON installation. Unquantified routes remain a separate measured category.

## 3. Provider registry acceptance record

A real provider may be added only with a dated record containing:

| Field | Required evidence |
|---|---|
| Provider ID and official name | Provider's own API documentation |
| Model IDs | Provider's current official model catalogue |
| Free offer | Official provider pricing/free-tier page |
| Quota pool ID | Evidence showing which models share a quota budget |
| Monthly / daily quota | Provider-published recurring token allowance and reset window |
| Rate / concurrency limits | Official rate-limit documentation |
| Terms verdict | Provider terms reviewed for API use, routing, proxying and relay restrictions |
| Account-holder eligibility | Official minimum-age and required consent policy |
| Regional eligibility | Official availability for the account-holder's region |
| Zero-cost proof | No charge, payment method, deposit, or paid credit required |
| Data disclosure | What content may be sent, retained, used for training, or shared |
| Evidence dates | Review timestamp, evidence version and review-expiry date |
| Route status | PendingReview until every check and Owner approval is complete |

A model name, an OmniRoute catalog flag, an OAuth button, or a third-party blog post is not proof of free access or eligibility. The catalog must never treat a missing policy as an approval.

The system must not create accounts, rotate credentials, share quotas across accounts, generate artificial traffic, or bypass age, identity, regional or provider rate limits. Provider accounts must only be used where the account holder is eligible under the provider's current rules.

## 4. Durable usage accounting — implementation gate

Mission 19's ledger remains process-local and is not a durable monthly tracker. Mission 20 does **not** add persistent writes.

The AERON data-protection proposal docs/foundation/D2-10-DATA-PROTECTION-PROPOSAL.md explicitly marks production persistence as blocked until the Owner decides the relevant data-protection choices. It states requirement R10: production persistence stays disabled until the Owner decides D2-10 and D2-11. The M2 register still lists D2-10 and D2-11 as unresolved; the proposal's OD-1 through OD-8 are recommendations, not decisions.

Therefore this mission does not:
- add a SQLite migration or a new database;
- add a file-backed usage ledger;
- change startup composition or enable production memory persistence;
- add key generation, key storage, encryption, backups, or restore paths;
- read or modify the existing OmniRoute database/configuration;
- send requests to a real provider.

### Design contract for a future approved persistent usage ledger

When the Owner resolves the applicable data-protection and telemetry-retention decisions, the usage ledger should persist only:
- UTC event timestamp and accounting month;
- provider ID, model ID and shared pool ID;
- provider-reported input/output/cached-input token counts;
- success/failure outcome and a provider attempt correlation ID;
- catalog evidence version and policy verdict.

It must not persist prompts, completion bodies, file contents, credentials, authorization headers, or provider secrets. Missing provider usage remains Unknown; no tokenizer estimate may be added to the verified monthly total. Duplicate provider attempt IDs must remain idempotent. Monthly totals must be provider-reported and split into successful useful usage versus failed-request quota consumption.

### Owner decisions still needed

Before persistent production writes, the Owner must explicitly resolve:
- D2-10 / D2-11 and the relevant OD-1–OD-8 choices as applicable;
- whether non-content inference usage metadata may be persisted, its retention period and deletion behavior;
- approved storage, encryption, key protection, backup and recovery scope;
- whether a separate privacy notice is required for provider/model usage telemetry;
- a separate implementation authorization after the design is approved.

No proposal or test fixture in this branch silently resolves those choices.

## 5. Test coverage

The new provider eligibility tests verify that a route is excluded when:
- the provider terms are only Caution;
- proxy/relay permission is restricted;
- guardian consent is required but not established;
- the region is restricted;
- payment method is required; or
- the evidence is stale.

All tests use synthetic providers and never create a provider account or make a network request.

## 6. Mission 20 status

**Implemented:** offline provider-level terms, proxy permission, account eligibility, regional eligibility, zero-cost and evidence-freshness gates in the route catalog and scheduler.

**Not implemented:** live catalog import, real providers, durable usage storage, gateway integration, persistent monthly dashboard, credentials, or inference dispatch.

**Safety and governance result:** if provider eligibility, terms, region, age/consent, zero-cost status, or evidence freshness is uncertain, AERON does not route. Production persistence remains disabled pending Owner decisions.
