# AERON — Season 2, Mission 18: Free-Only AI Capacity Architecture

**Assessment date:** 2026-12-13  
**Repository:** `studioavenox-ux/aeron-core`  
**Branch:** `arena/mission-18-free-ai-capacity`  
**Target:** 1,000,000,000 provider-reported successful generation tokens per calendar month  
**Budget:** ₹0 recurring and ₹0 one-time spend  
**Status:** Proposed design; no provider, account, credential, or runtime implementation is authorized by this document.

> This is a capacity objective, not a provider entitlement or a guarantee. Provider free tiers, age eligibility, geography, acceptable-use terms, rate limits, and service availability govern actual usable capacity.

## 1. Objective and honest feasibility baseline

AERON should support every currently available free inference route that is technically compatible, legitimately accessible, permitted by provider terms, and approved under AERON's governance and disclosure policy. It must not assume that every free-labelled catalog row can be used concurrently or that a headline sum is a real account quota.

The target is **1,000,000,000 provider-reported successful generation input-plus-output tokens per calendar month**. This headline metric includes only the `generation` operation category. Retrieval, embedding, and reranking usage must be counted in separate categories and must never inflate the generation target. For a 30-day planning month that is approximately 33.33 million tokens/day, or 386 tokens/second averaged continuously. The target is not a request to generate artificial traffic; actual inference must serve useful, owner-requested tasks.

### 1.1 External capacity evidence available on 2026-12-13

The upstream OmniRoute documentation in release `v3.8.56` identifies its free-tier page as version 3.8.50 (`lastUpdated: 2026-11-24`). Its methodology says quota rows were checked against provider pages on 2026-11-23; the separate per-provider free-tier section is labeled `catalog audited 2026-12-10`. These are distinct source dates. It describes:

- approximately **135 million documented recurring free tokens/month** in the current catalog summary, counting each shared provider quota pool once;
- a separate category of recurring free providers with no published token cap, which are rate/concurrency-limited and intentionally not added to the numeric headline;
- a first-month signup-credit figure that does not represent a recurring monthly allowance;
- a separate region/identity-gated quota, not included in the headline.

Upstream explicitly states that OmniRoute does not grant this capacity: users must have eligible provider accounts/credentials and the actual usable capacity may be lower, including zero when no route is connected. Its documentation explains that summing model rows can overstate capacity when multiple models share the same pool, and it excludes offers that ended, one-time promotions, payment-gated boosts, and offers that fail its eligibility rules from the recurring headline.

**Planning implication:** approximately 135M/month is an upstream catalog estimate, not a measured entitlement on this AERON installation. It is approximately 13.5% of the 1B target; the remaining 865M/month is not established by the published recurring quotas. Uncapped providers may supply useful additional throughput, but without a published token allowance their contribution must remain unquantified until AERON measures real successful usage. The catalog is a dated snapshot, not a live feed or a guarantee that any route is eligible for this user or connected to this installation.

Sources:
- Upstream OmniRoute free-tier methodology: https://github.com/cheaper-inference/OmniRoute/blob/release/v3.8.56/docs/reference/FREE_TIERS.md
- Upstream OmniRoute project: https://github.com/cheaper-inference/OmniRoute

The catalog must be re-audited before implementation and periodically thereafter. This dated snapshot must not be treated as a live quota feed.

## 2. Definitions and accounting rules

AERON must distinguish these numbers in the UI and telemetry:

1. **Documented recurring quota:** Provider-published recurring token budget, pool-deduplicated, with dated official evidence and eligibility notes. This is catalog capacity, not actual connected or eligible capacity for this installation.
2. **Uncapped / unquantified route:** A provider offers recurring free access but publishes no token ceiling. Track measured throughput separately; never invent a monthly token allowance from RPM/TPM alone.
3. **Connected usable route:** A provider route verified as available through the already-configured gateway for the current installation and account.
4. **Measured successful generation usage:** Provider-reported input and output token counts from successful `generation` responses. Only this category counts toward the 1B generation target; successful retrieval, embedding, and reranking usage is measured and displayed separately.
5. **Estimated capacity:** A planning estimate based on published quotas, observed route health and actual throughput. Keep visibly separate from measured usage.
6. **Unavailable / excluded:** Ended offers, paid offers, trial credits, payment-card/deposit-gated offers, restricted regional offers the user is not eligible for, offers with unsuitable terms, and providers without a usable approved route.

For each completed provider attempt, normalize a usage record in the proposed **process-local in-memory accounting component**. Each record must include:
- UTC timestamp and accounting month label (the label does not imply durable month-to-date retention);
- operation category: `generation`, `retrieval`, `embedding`, `reranking`, or `other`;
- provider ID, model ID, and shared quota-pool ID;
- provider-reported input and output tokens;
- cached-input tokens where supplied (as a sub-count, never added twice);
- provider-reported total where supplied, with consistency validation;
- success/failure outcome and request correlation/attempt ID;
- quota evidence version and policy verdict used at routing time.

**Only successful `generation` input-plus-output tokens contribute to the 1B objective.** Retrieval, embedding, reranking, failed-attempt consumption, and unknown usage are shown separately. If the operation category is missing or ambiguous, classify it as `other/unknown` and exclude it from the generation total.

Do not store prompts or response bodies in the usage ledger. Do not log credentials, authorization headers, raw provider keys, or other secrets. If a provider does not report usage, mark the request's token quantity as **unknown** rather than fabricating an estimate. A model's tokenizer estimate may be displayed separately but does not count toward the official measured total.

Retries must not double-count the same successful response. Failed requests with provider-reported consumed usage, if any, count only toward quota-consumption accounting and never toward successful generation tokens. Input and output totals must be visible separately. The Mission 19 usage-ledger code is currently proposed in unmerged draft PR #21; it is not part of `main` and must not be described as a current, shipped implementation. Any approved implementation must remain process-local while durable storage is blocked. Process exit/restart loses those events; therefore the UI may show only current-process usage with an explicit reset warning, not durable calendar-month totals or proof that the 1B/month goal has been achieved.

## 3. Proposed routing architecture

```text
AERON WPF Desktop
       |
Assistant / Task Planner
       |
Free-Only Route Policy
       |
Provider Eligibility + Terms Gate
       |
Quota Pool Registry ---- Usage Ledger
       |
Route Health + Rate-Limit Scheduler
       |
Existing OmniRoute CLIENT_API
       |
Eligible Remote Provider Routes
       |
Normalized Response + Usage Event
       |
Conversation / Agent Layer
```

### 3.1 Separation of responsibilities

- **AERON owns policy and scheduling:** choose an eligible model for a task, enforce free-only routing, maintain process-local usage accounting while persistence is blocked, apply route health/backoff, and expose truthful status.
- **OmniRoute remains the existing gateway:** AERON connects only through the approved read/inference client interface once its exact endpoint and authentication method have been approved. AERON must not patch, reconfigure, restart, migrate, inspect raw secrets from, or alter OmniRoute's database or configuration.
- **Providers own their limits:** AERON must obey published request/token limits, concurrency caps, acceptable-use terms, geography and account eligibility.
- **No local inference:** no local model runtime, model weights, or paid fallback.
- **No shadow credentials:** AERON must not scrape browser sessions, read provider keys from arbitrary files, or store credentials outside an approved vault.

### 3.2 Route selection policy

For each inference task:

1. Filter to models that match the task's required modality, context size, tool support and quality floor.
2. Exclude any provider/model not currently documented as free, not available through the connected route, not eligible for the user, or not approved by the current terms/disclosure policy.
3. Apply the provider's rate and quota rules. A shared pool is a single budget regardless of the number of model IDs behind it. A generic `model: auto` route is not accepted as proof of free-only behavior: use only a verified allowlist/route policy that cannot select paid or unapproved targets.
4. Prefer an available route based on suitability, measured reliability, latency and remaining quota. Do not route purely to maximize token count.
5. On rate limit or service failure, respect the provider's retry/backoff instructions and circuit-break the route where appropriate.
6. Switch only to another independently eligible free route. Never switch to paid, local, trial, or unapproved routes.
7. If all eligible routes are unavailable, stop and state that AERON is offline or quota-limited. Do not silently bypass restrictions.

### 3.3 Free-only enforcement

The policy gate must independently verify the route's free classification and provider identity. A model name containing words such as `free`, `trial`, or `promo` is not sufficient evidence. Costs must be treated as zero only when the provider's current public terms and connected route configuration support that conclusion.

- No automatic subscription, top-up, deposit, payment method, or paid fallback.
- No fake traffic, quota sharing, credential rotation, account farming, artificial parallel accounts, or rate-limit evasion.
- No attempts to bypass age restrictions, identity requirements, regional gates, terms of service, or parental controls. Provider account and API access must be age-eligible and authorized.
- Do not route through a provider flagged as unsuitable by the current terms review.
- If price or route status is ambiguous, fail closed and exclude it.

## 4. Monthly target and operational dashboard

While durable month-to-date accounting is blocked, the dashboard must not present process-local counters as calendar-month progress. The dashboard should show:

| Metric | Meaning |
|---|---|
| Successful generation tokens this process | Provider-reported successful `generation` tokens accumulated over the lifetime of this app process, including across calendar-month boundaries; resets to zero only on process exit/restart |
| Documented connected recurring quota | Pool-deduplicated recurring quota for connected eligible providers, clearly labeled as catalog capacity rather than measured usage |
| Process-local usage on unquantified routes | Observed provider-reported usage over the lifetime of this app process, including across calendar-month boundaries; never converted into a published monthly quota |
| 1B/month target progress | **Unavailable** until durable, auditable month-to-date accounting is separately authorized and implemented; do not calculate a monthly gap from process-local counters |

Additional panels:
- input/output generation-token trend over the process lifetime, with an explicit reset-on-process-exit label;
- separate process-lifetime retrieval, embedding and reranking usage;
- provider and model contribution over the process lifetime;
- shared pool remaining / reset time where officially available;
- route uptime, latency and rate-limit events;
- excluded provider reason (expired, paid, age-ineligible, region-gated, terms restriction, unconnected, or unsupported);
- quota evidence date and next review date.

The display must never combine catalog estimates and actual usage into a single number without a clear label. Until durable accounting is authorized, show **"Target: 1B generation tokens/month — month-to-date measurement unavailable"**, not a progress bar, remaining-month gap, or claim that the target is achieved. After an approved durable accounting implementation exists, a true calendar-month metric may be shown with its accounting period and source clearly identified.

## 5. Security, privacy and governance dependencies

This design is subordinate to the canonical AERON constraints and decision register. It does not resolve or override them.

Before any live inference integration, the Owner must resolve the pre-M3 decisions recorded in `docs/governance/DECISION_LEDGER.md`, including:
- exact OmniRoute `CLIENT_API` endpoint and approved authentication mechanism;
- approved ₹0 providers/models and the standing `G1` inference configuration;
- baseline `G2` disclosure rules for content sent to external providers;
- approved model/provider combinations and zero-cost proof;
- credential custody and secret-handling requirements under the outstanding M2 security decisions;
- Owner authorization for the specific integration milestone.

The existing M2 fail-closed state remains in force. No persistent credential storage, production Owner session, or external inference dispatch is authorized by this proposal alone.

Provider account eligibility must be respected, including the provider's minimum age and any required parent/guardian involvement. AERON must not help bypass a provider's age gate or identity restrictions.

## 6. Proposed implementation sequence

### Phase A — Catalog and eligibility snapshot (read-only)
- Read only the supported public catalog and provider evidence.
- Normalize provider IDs, model IDs, shared pool IDs, quotas, reset windows, terms status, region/age eligibility, and evidence dates.
- Do not access provider secrets or modify OmniRoute.
- Produce a reproducible catalog snapshot with source URLs and review timestamps.

### Phase B — Accounting core (offline first)
- Add normalized usage-event contracts with an explicit operation category: `generation`, `retrieval`, `embedding`, `reranking`, or `other`. The 1B target includes successful `generation` only.
- Use aggregate counters rather than retaining a record for every request. Aggregate by a bounded, validated set of dimensions (operation, provider, model, quota pool, accounting month, outcome).
- Bound every in-memory collection: active reservations have a global and per-provider cap; recent rate-limit history uses fixed-capacity rolling windows; idempotency keys are retained only for a documented bounded retry horizon; monthly aggregate-key cardinality is capped by the approved catalog and a hard ceiling. Do not keep an unbounded all-attempt dictionary or per-request history.
- When any capacity bound is reached, fail closed for new reservations or mark accounting incomplete and stop presenting the total as authoritative. Never silently evict unexpired idempotency keys or discard usage while continuing to claim exact totals.
- Maintain two bounded aggregate views: (a) process-lifetime totals, which remain intact across calendar-month boundaries and reset only on process exit/restart; and (b) a separate current-calendar-month process-local bucket, which resets at month rollover and is never represented as a complete month-to-date total. The dashboard may show process-lifetime totals with the process-start timestamp; it must not present the partial current-month bucket as true calendar-month progress. On process exit/restart, all in-memory counters are lost.
- Do not create or write a file, SQLite table, separate database, backup, or persistent telemetry store. Durable usage accounting remains blocked by D2-11 and the applicable Mission 21 storage decisions and requires separate Owner authorization.
- Add tests for operation-category separation, aggregation cardinality, reservation and idempotency caps, rolling-window bounds, overflow/fail-closed behavior, missing usage, duplicate responses, cached-token accounting, retries, month boundaries, and shared quota pools.
- Keep the feature disconnected from any live provider.

### Phase C — Free-route scheduler (simulation only)
- Add deterministic provider selection against a synthetic catalog and recorded quota snapshots.
- Test policy exclusions, pool limits, rate limiting, backoff, circuit breakers and no-paid/no-local invariants.
- Simulation data must be clearly labelled as synthetic and must never appear as real usage.

### Phase D — Approved gateway adapter
- Begin only after the endpoint, authentication, providers/models, zero-cost policy, disclosure rules, and credential custody are approved.
- Read-only/inference calls through the supported OmniRoute client interface only.
- No account creation, key extraction, config migration, service restart, database write, or other OmniRoute mutation.

### Phase E — Staged rollout
- Start with a small allowlist of owner-approved eligible routes.
- Verify provider-reported usage against gateway responses.
- Expand only after route-level terms, quota and privacy tests pass.
- Measure actual month-long throughput before claiming the 1B target is achieved.

## 7. Acceptance criteria

- [ ] Exact approved OmniRoute client endpoint and authentication method recorded.
- [ ] Provider eligibility, age terms, geography and acceptable-use review recorded for each route.
- [ ] Recurring quotas deduplicated by shared pool.
- [ ] Expired, paid, trial-only, deposit/card-gated, unsuitable or unapproved routes excluded.
- [ ] No local inference or paid fallback is possible.
- [ ] No account farming, rate-limit evasion or age/region/identity bypass is present.
- [ ] Usage totals are sourced from provider-reported successful response usage and classified by operation category.
- [ ] Only successful generation usage contributes to the 1B generation objective; retrieval, embedding, and reranking remain separate.
- [ ] All in-memory collections are explicitly bounded and tested at their capacity limits; saturation fails closed or marks accounting incomplete.
- [ ] Per-request history is not retained indefinitely; aggregate counters and bounded retry-window idempotency are used.
- [ ] Before storage approval, accounting is process-local only; no file, SQLite, telemetry database, backup, or durable ledger write is introduced.
- [ ] Process-local totals are not represented as durable calendar-month totals, and the 1B/month target is not claimed achieved without durable, auditable month-to-date measurement.
- [ ] Missing usage is shown as unknown, not guessed.
- [ ] Tests cover pool deduplication, retries, resets, rate limits, monthly boundaries, fail-closed routing and secret redaction.
- [ ] Existing OmniRoute installation/configuration/data are unchanged.
- [ ] Current-SHA Windows CI passes.
- [ ] A sustained measurement demonstrates 1B successful tokens/month before the goal is reported as achieved.

## 8. Decision and status

**Target accepted as a product objective:** 1B measured successful tokens per calendar month at ₹0.

**Not accepted as a capacity claim:** available free quota is not currently verified at 1B/month. The upstream v3.8.56 free-tier page (catalog version 3.8.50; page updated 2026-11-24; methodology quota evidence checked 2026-11-23; separate per-provider free-tier section labeled catalog audited 2026-12-10) reports approximately 135M/month in documented recurring quota pools, plus unquantified providers. This is catalog research, not connected/eligible capacity on this installation. The arithmetic gap to the 1B generation target is 865M/month, but it is not a forecast that additional free capacity exists.

**Implementation status:** design only. No gateway credentials were read, no external provider was contacted, no local OmniRoute resource was changed, and no runtime integration was enabled.

**Source-of-truth rule:** when this document conflicts with `docs/governance/CONSTRAINTS.md`, `docs/governance/DECISION_LEDGER.md`, or `docs/specifications/M2/M2-DECISION-REGISTER.md`, the canonical governance documents prevail.

## 9. Reconciliation with current AERON storage and catalog state — 2026-12-13

- **Usage ledger boundary:** Mission 19's process-local usage-ledger implementation is proposed in unmerged draft PR #21; it is not present on `main`. Any future ledger implementation must remain process-local while durable storage is blocked and must be bounded as specified in Phase B.
- **Storage authorization:** the default production memory storage state remains `Disabled`. No file-backed memory or durable usage ledger is introduced by this document. Any later persistence requires the canonical decision-register procedure and separate Owner implementation authorization.
- **Catalog correction:** the upstream release/v3.8.56 free-tier page's own TL;DR and methodology state approximately 135M documented recurring tokens/month after shared-pool deduplication. The page identifies itself as catalog version 3.8.50, page updated 2026-11-24, with provider quota evidence checked on 2026-11-23. The figure is still an upstream estimate; it is not an entitlement, connected route capacity, or proof of user eligibility.
- **Free-only routing:** an unrestricted `model: auto` selection is not sufficient. AERON must require a verified provider/model allowlist and eligibility policy that excludes paid, age-ineligible, region-ineligible, ToS-restricted, or unapproved routes before dispatch.

These corrections supersede the conflicting persistence, accounting-category, unbounded-retention, and capacity-estimate wording in earlier sections. They change documentation only; no credentials, provider requests, persistent writes, local runtimes, or OmniRoute modifications are authorized.

## 10. Codex review corrections — 2026-12-13

Codex reviewed Mission 18 commit `9097be9` and raised four documentation findings. This revision addresses them:

1. **Recurring-quota total:** restored the upstream source's stated approximately 135M/month and the 865M arithmetic gap. The earlier 116M figure was unsupported by the cited summary and is withdrawn.
2. **Mission 19 status:** PR #21 is an unmerged draft branch. Its proposed process-local ledger is not part of `main`; this document no longer represents it as shipped/current.
3. **Operation classification:** every usage record includes an operation category. Only provider-reported successful `generation` input-plus-output tokens count toward the 1B target. Retrieval, embedding, reranking, failures, and unknown usage are separate.
4. **Bounded memory:** the design uses aggregate counters, bounded in-flight reservations, bounded retry-window idempotency, fixed-capacity rate windows, and capped aggregate cardinality. Saturation fails closed or marks accounting incomplete; per-request history must never grow without bound.

The current Mission 19 draft implementation contains per-attempt and monthly-state dictionaries that grow with traffic and does not yet classify usage by operation. Those gaps must be fixed in Mission 19 before its implementation PR can be accepted. This Mission 18 document specifies the required design but does not modify Mission 19 source. No provider calls, credentials, durable writes, or OmniRoute changes are made by this documentation revision.

## 11. Codex review corrections — dashboard semantics and catalog date — 2026-12-13

Codex reviewed commit `db6437f` and identified two further documentation findings. This revision addresses both:

1. **Current-process versus calendar-month totals:** the dashboard no longer labels process-local counters as "this month" and no longer calculates a 1B calendar-month gap from counters that reset on process exit/restart. It now labels successful generation usage as current-process data, separates retrieval/embedding/reranking, and reports month-to-date progress as unavailable until durable accounting is separately authorized and implemented.
2. **Catalog audit date:** the upstream source has distinct dates. The page metadata says `lastUpdated: 2026-11-24`; the quota methodology says provider quota rows were checked on `2026-11-23`; the separate per-provider free-tier section heading says `catalog audited 2026-12-10`. This document now reports those dates separately and corrects the prior `2026-12-06` label.

This is a documentation-only correction. It does not authorize a durable ledger, storage migration, provider connection, or live inference dispatch.

## 12. Codex review correction — process-lifetime totals across month rollover — 2026-12-13

Codex reviewed commit `55d8815` and found that the document said process-local aggregates were discarded at month rollover while the dashboard described totals as accumulating since process start. This revision removes that ambiguity:

- Process-lifetime aggregate counters remain intact across month boundaries and reset only when the application process exits/restarts.
- A separate bounded calendar-month bucket resets at the month boundary, but is partial process-local data and is never presented as complete month-to-date progress.
- The 1B/month target-progress metric remains unavailable until durable, auditable month-to-date accounting is separately authorized and implemented.
- The additional aggregate views remain subject to the hard cardinality cap and fail-closed saturation behavior already specified in Phase B.

Documentation-only correction; no source code, durable storage, provider access, or OmniRoute configuration is changed.
