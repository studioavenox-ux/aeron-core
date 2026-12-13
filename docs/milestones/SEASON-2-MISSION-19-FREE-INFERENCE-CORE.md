# AERON — Season 2, Mission 19: Usage Accounting & Free-Route Scheduler

**Implementation branch:** `arena/mission-19-usage-scheduler`  
**Parent design:** [Mission 18 — Free-Only AI Capacity Architecture](../architecture/AERON_FREE_AI_CAPACITY_ARCHITECTURE.md)  
**Target objective:** 1,000,000,000 provider-reported successful `Generation` input-plus-output tokens per calendar month at ₹0. Retrieval, embedding, reranking and other operations are reported separately.  
**Implementation status:** Offline core and automated tests; no live provider integration.

## 1. Scope delivered

Mission 19 adds an offline, deterministic foundation inside the existing `Aeron.Core` project:

- An immutable provider quota-pool catalog and model-route catalog.
- Explicit route states for zero-cost approval, connection availability, and evidence freshness.
- Task requirements for model capabilities and context-window size.
- A thread-safe process-local usage ledger with per-operation accounting, bounded collections and explicit fail-closed capacity limits.
- A route scheduler that reserves capacity before a future dispatch.
- Shared-pool accounting, so several model IDs cannot multiply one provider quota.
- Monthly token limits, requests-per-minute limits, tokens-per-minute limits, and concurrent-request limits where the provider has documented values.
- Rolling one-minute rate-limit checks.
- Idempotent provider-attempt recording.
- Explicit unknown-usage and reconciliation-required states.

No new project, package, model runtime, model weights, provider SDK, or network dependency was added.

## 2. Usage accounting semantics

The ledger separates useful successful usage from provider quota consumption:

- **Successful Generation tokens:** Input plus output tokens reported for successful attempts categorized as `Generation`. This is the only operation category that contributes to the 1B/month objective. Successful `Retrieval`, `Embedding`, `Reranking` and `Other` usage is recorded separately.
- **Provider-reported consumed tokens:** Reported tokens from successful and unsuccessful attempts across all operation categories. This combined value is used for shared provider quota enforcement; it is not the 1B Generation success metric.
- **Reserved tokens:** The maximum token budget reserved for in-flight work. Reservations are not counted as actual usage.
- **Unknown usage:** A provider attempt without token telemetry. The ledger records the response as unknown, never fabricates a token estimate, and requires quota reconciliation before using a pool with a published monthly cap.
- **Cached input:** Retained as a sub-count of input tokens; it is not added a second time.
- **Duplicate attempts:** A provider/attempt ID is idempotent within a bounded 10-minute retention window. An identical duplicate inside the window is ignored; the same ID with conflicting usage data is rejected. After the window expires, the ID may be accepted as new, so the transport must use stable unique provider-attempt IDs and retry within the documented window.

At a month boundary, a completed attempt is accounted in the UTC calendar month reported by its response timestamp. The reservation is released from the month in which it began. The ledger keeps process-lifetime aggregates across month boundaries until the process exits, while the current-month bucket resets on rollover. If an out-of-order response arrives for a month older than the retained current-month bucket, its process-lifetime totals are retained, monthly accounting is marked incomplete, and quota-limited selection fails closed.

## 3. Scheduling policy

A route is eligible only when:
- its route approval state is `ApprovedZeroCost`;
- it is connected;
- route evidence and quota-pool evidence are current;
- its verified capabilities satisfy the task requirements; and
- its maximum context is sufficient.

Lower routing priority numbers are preferred. Equal-priority routes are balanced toward the lower-utilization documented monthly quota pool. Unquantified pools are considered only after numeric monthly quotas at the same priority and are explicitly marked unquantified; a missing numeric limit is never labelled as unlimited.

Before returning a selection, the scheduler atomically reserves the task's maximum requested token budget against the pool. The in-memory ledger checks all numeric monthly, requests-per-minute, tokens-per-minute and concurrent-request limits supplied by the current catalog. A selection may be cancelled only before a provider request is dispatched. Once dispatch occurs, the transport must complete the reservation with a success or failure attempt; missing usage remains unknown and is never silently released.

If every eligible route is exhausted or limited, selection fails closed. This component does not automatically retry or back off, bypass a rate limit, rotate accounts, create traffic, or switch to a paid/local route. Retry/backoff and circuit-breaker behavior belongs in a later approved transport layer.

## 4. Security and governance boundaries

- The code performs **no network I/O** and makes no request to OmniRoute or any model provider.
- The code does not read, store, or manipulate provider credentials.
- The code is not wired into WPF, `AeronFoundationHost`, or a production inference transport.
- The ledger is process-local and loses its counters when the process exits. It does not claim to provide durable monthly accounting.
- The in-memory storage choice avoids prematurely resolving outstanding persistence/data-protection decisions. It is strictly process-local; there are no file, SQLite, database, backup or durable telemetry writes.
- The scheduler accepts only catalog records supplied by a future approved catalog loader. It does not discover accounts or infer provider eligibility.
- A route may be marked `ApprovedZeroCost` only after the provider's terms, age and regional eligibility, price, disclosure rules, and Owner authorization have been verified outside this component.
- Existing OmniRoute installation, configuration, database, credentials and services are untouched.
- No paid fallback, local inference, model weights, account farming, quota sharing, or rate-limit evasion is introduced.

The outstanding pre-M3 gateway/provider/model and G2 disclosure decisions in `docs/governance/DECISION_LEDGER.md` remain unresolved. Mission 19 does not authorize live inference or credential custody.

## 5. Tests added

The new `Aeron.Core.Tests` suite covers:
- approved, connected and current route filtering;
- capability and context-window matching;
- shared quota-pool reservation across multiple model IDs;
- accounting failed-attempt quota consumption separately from successful tokens;
- cached-input non-duplication;
- unknown usage fail-closed behavior for documented monthly quotas;
- requests-per-minute, tokens-per-minute, and concurrency enforcement;
- idempotent provider-attempt recording within the bounded retry window and strict reservation-to-provider/model/operation identity binding;
- global and per-provider reservation caps;
- bounded per-pool rolling-rate history and fail-closed saturation;
- operation-category separation and process-lifetime totals across month rollover;
- reservation cancellation;
- unquantified quota labeling; and
- UTC month-boundary accounting.

## 6. Remaining work before live usage

1. Obtain a dated, provider-evidenced catalog and Owner-approved eligibility/provider/model allowlist.
2. Resolve the exact approved OmniRoute `CLIENT_API` endpoint, authentication method, zero-cost policy and G2 disclosure policy.
3. Approve credential custody and durable usage-event storage, including ACLs, retention and recovery.
4. Implement a catalog loader and persistent ledger only after those decisions.
5. Implement a gateway adapter in a later authorized milestone; verify provider-reported usage and all failure/rate-limit responses.
6. Run a sustained month of genuine user-requested inference before claiming the 1B target is achieved.

**Current claim:** Mission 19 provides a tested offline scheduling and accounting core. It does not establish that any provider is connected, that monthly usage is persistent, or that 1B tokens/month are currently available.

## 7. Bounded memory and operation-category implementation details

The implementation uses the following hard limits:

| Collection / identifier | Bound | At capacity |
|---|---:|---|
| Active reservations | 256 globally | Reject new reservations |
| Active reservations per provider | 32 | Reject new reservations for that provider |
| Rate-limit samples per quota pool | 1,024 in the rolling window | Reject new reservations until old samples expire |
| Idempotency records | 4,096 | Reject new reservations until expired records can be pruned |
| Idempotency retention | 10 minutes | Duplicate detection is guaranteed only inside this window |
| Quota-pool state | 256 pools | Catalog and ledger reject additional pools |
| Catalog routes | 2,048 | Catalog construction rejects larger route sets |
| Provider/model/pool/reservation/attempt identifiers | 128 characters | Construction or reservation validation rejects longer identifiers |

The ledger retains aggregate counters, not an unbounded list of every request. Operation categories are a fixed enum (`Generation`, `Retrieval`, `Embedding`, `Reranking`, `Other`) with fixed-size counters. The dashboard can show current-month totals and process-lifetime totals by operation. Only successful `Generation` tokens count toward the 1B objective; all reported operation categories still contribute to the shared provider quota-consumption counter.

Process-lifetime aggregates survive month rollover but are lost on process exit/restart. The separate current-month bucket resets at the UTC month boundary. This does not provide durable month-to-date reporting.

When an attempt arrives after the current-month bucket has advanced to a newer month, its process-lifetime counter is still updated, but monthly accounting becomes incomplete and quota-limited selection fails closed. No old monthly buckets are accumulated indefinitely.

## 8. Review-driven corrections

The initial Mission 19 design used unbounded per-attempt dictionaries and lists, and did not distinguish generation from retrieval/embedding/reranking. The corrected implementation replaces those collections with bounded aggregate counters, a 10-minute idempotency window, bounded reservations, and bounded rolling rate samples. It adds operation category to both task requirements and provider-attempt records and validates that the completed attempt matches the reserved operation.

The idempotency-capacity test fills all 4,096 slots, verifies that a further reservation is rejected, then advances beyond the retention deadline and confirms that expired slots can be reused. The other capacity tests exercise the global/per-provider reservation limits and the per-pool rate-history cap.

## 9. Branch and review status

Mission 18 was merged into `main` on 2026-12-13. Mission 19 PR #21 has been retargeted from the old Mission 18 branch to `main`. Mission 20 PR #22 remains stacked on this Mission 19 branch. PR #21 is still draft and must not be merged until current-head Windows CI and Codex review are complete.

Mission 19 remains offline-only and process-local. No provider request, credential access, database, file persistence, or OmniRoute change is introduced.

## 10. Codex P2 quota-control corrections — 2026-12-13

Codex review of the ready-for-review PR identified three correctness gaps. The implementation and regression tests now address them:

1. **Pool concurrency:** admission checks the active reservation count for the selected shared quota pool against its published `MaxConcurrentRequests`, independently of the provider/global hard safety caps. A rejected reservation does not dispatch work.
2. **Lost completion response:** `CompleteReservation` checks the bounded provider-attempt idempotency key before requiring an active reservation. Retrying the same completion after the original reservation has already been removed returns `Duplicate`; conflicting data for the same provider/attempt ID still throws. If a matching reservation is present on a duplicate call, it is released only after route identity validation.
3. **Month rollover:** all outstanding reservations for a pool are conservatively counted against the current month's monthly quota, regardless of which month they were created in. A December reservation still pending at January rollover therefore blocks new January allocations until it completes or is cancelled. The current snapshot's reserved-token value follows the same rule.

Regression tests cover all three findings, including a December 31 reservation held into January, a configured pool concurrency of one, and replaying completion with the original reservation ID.

These changes do not add network dispatch, persistence, provider credentials, or OmniRoute integration. All accounting remains process-local and fail-closed.

## 11. Codex P2 memory-bound corrections — 2026-12-13

Codex review of commit `b0074db` found two additional memory-bound issues. Both are corrected in the current branch:

1. **Raw reservation identifier length:** validation now measures the original untrimmed reservation ID before it can be retained as a dictionary key. A whitespace prefix/suffix can no longer bypass the 128-character limit. A regression test passes an oversized raw string whose trimmed value is only one character and expects rejection.
2. **Bounded catalog enumeration:** quota pools and model routes are now materialized through a bounded enumerator. It stops and throws as soon as item `maximum + 1` is observed rather than fully consuming an oversized or non-terminating enumerable. Regression tests use unbounded iterators and assert exactly 257 pools and 2,049 routes are observed before rejection.

These additions preserve the existing 256-pool and 2,048-route limits while also bounding construction-time work and memory. No live provider calls, credentials, persistent writes, or OmniRoute changes are involved.

## 12. Codex P2 capability-enumeration correction — 2026-12-13

Codex review of commit `44c84a0` found that route and task-requirement constructors materialized capability enumerables before applying validation. Both constructors now share a bounded materializer:

- The current capability vocabulary is bounded to five values.
- The raw enumerable is stopped at the sixth observed item, including repeated values, preventing both unbounded distinct-value growth and endless duplicate streams.
- Undefined enum values are rejected during enumeration.
- Duplicate valid values are deduplicated, preserving the existing normalized collection behavior.

Regression tests cover both constructors with unbounded iterators and assert exactly six values are observed before rejection. Additional tests verify undefined capability values are rejected in both construction paths.

No provider/network calls, credentials, persistent writes, or OmniRoute changes are involved.
