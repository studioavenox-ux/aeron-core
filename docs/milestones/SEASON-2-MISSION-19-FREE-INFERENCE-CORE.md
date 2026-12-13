# AERON — Season 2, Mission 19: Usage Accounting & Free-Route Scheduler

**Implementation branch:** `arena/mission-19-usage-scheduler`  
**Parent design:** [Mission 18 — Free-Only AI Capacity Architecture](../architecture/AERON_FREE_AI_CAPACITY_ARCHITECTURE.md)  
**Target objective:** 1,000,000,000 provider-reported successful input-plus-output tokens per calendar month at ₹0  
**Implementation status:** Offline core and automated tests; no live provider integration.

## 1. Scope delivered

Mission 19 adds an offline, deterministic foundation inside the existing `Aeron.Core` project:

- An immutable provider quota-pool catalog and model-route catalog.
- Explicit route states for zero-cost approval, connection availability, and evidence freshness.
- Task requirements for model capabilities and context-window size.
- A thread-safe process-local usage ledger.
- A route scheduler that reserves capacity before a future dispatch.
- Shared-pool accounting, so several model IDs cannot multiply one provider quota.
- Monthly token limits, requests-per-minute limits, tokens-per-minute limits, and concurrent-request limits where the provider has documented values.
- Rolling one-minute rate-limit checks.
- Idempotent provider-attempt recording.
- Explicit unknown-usage and reconciliation-required states.

No new project, package, model runtime, model weights, provider SDK, or network dependency was added.

## 2. Usage accounting semantics

The ledger separates useful successful usage from provider quota consumption:

- **Successful tokens:** Input plus output tokens reported for successful inference responses. Only this metric is eligible to count toward the 1B/month objective.
- **Provider-reported consumed tokens:** Reported tokens from both successful and unsuccessful provider attempts, because unsuccessful attempts may still consume a quota.
- **Reserved tokens:** The maximum token budget reserved for in-flight work. Reservations are not counted as actual usage.
- **Unknown usage:** A provider attempt without token telemetry. The ledger records the response as unknown, never fabricates a token estimate, and requires quota reconciliation before using a pool with a published monthly cap.
- **Cached input:** Retained as a sub-count of input tokens; it is not added a second time.
- **Duplicate attempts:** A provider/attempt ID is idempotent. An identical duplicate is ignored; the same ID with conflicting usage data is rejected.

At a month boundary, a completed attempt is accounted in the UTC calendar month reported by its response timestamp. The reservation is released from the month in which it began.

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
- The in-memory storage choice avoids prematurely resolving the outstanding persistence/data-protection decisions.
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
- idempotent provider-attempt recording and strict reservation-to-provider/model identity binding;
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
