# AERON — Mission 21: Persistent Usage Storage Owner Decision Pack

**Branch:** arena/mission-21-storage-owner-decisions  
**Parent:** Mission 20 — Provider Eligibility & Durable Accounting Readiness  
**Purpose:** present the existing at-rest protection choices before any durable usage ledger is implemented.  
**Status:** decision aid only. No Owner decision is recorded, no security option is selected, and production persistence remains disabled.

## Executive decision

AERON cannot safely persist monthly provider usage merely by adding a table to the existing SQLite database or by creating a separate telemetry database. That would still be production persistence and would bypass the open at-rest protection and retention decisions.

The current governing proposal requires production persistence to remain disabled until the Owner decides the relevant D2-10 and D2-11 questions. The M2 decision register requires the Project Owner to write a dated resolution into the register; no agent, code change, or implication from existing implementation resolves an entry.

**Recommended immediate posture: keep persistence disabled.** Complete the decisions below before authorizing a separate implementation milestone.

## 1. What must be decided

### OD-1 — Where memory/document at-rest protection is governed

- (a) Amend D2-10 to include memory/document encryption.
- (b) Keep D2-10 limited to secret-shaped state/diagnostic material and use the separate D2-11 entry for memory/document at-rest encryption.
- (c) Defer the topic and keep all memory ephemeral.

**Proposal recommendation:** (b). D2-11 already exists in the M2 register, opened 2026-12-05, and remains UNRESOLVED. D2-10 must not be redefined by implication.

### OD-2 — Encryption engine for memory/document data

- (a) Self-build SQLCipher from pinned source in AERON CI.
- (b) Self-build SQLite3 Multiple Ciphers (SQLite3MC) from pinned source in AERON CI.
- (c) Defer and keep memory ephemeral.

**Evidence, not an approval:** the latest recorded spike run reports SQLite3MC 2.7.1 at 49/49 tests and SQLCipher 4.20.0 at 44/49. SQLCipher failed W-10, S-09a, S-09f, R-01 and R-07. SQLite3MC's 49/49 result is still spike-only; unresolved supply-chain controls include signed-source verification, full binary provenance/SBOM/signing and a named long-term patch owner. Neither engine is production-approved.

**Proposal recommendation:** defer production engine selection until a named build owner accepts the native maintenance burden and remaining supply-chain evidence is completed. SQLite3MC is the better-performing spike candidate so far, not an approved production engine.

### OD-3 — Native build supply chain and maintenance owner

- (a) AERON builds the selected native engine from pinned source in CI, records the crypto provider and licence notices, and assigns a named maintainer for security updates.
- (b) Use a paid vendor licence/build service (requires a separate budget change; incompatible with the current ₹0 constraint unless the Owner changes it).
- (c) Defer encryption implementation.

**Proposal recommendation:** (c) until the Owner is ready to name the build/patch maintainer and the source, toolchain, binary provenance, SBOM, signature and repeatability gates are satisfied.

### OD-4 — Existing foundation SQLite database

- (a) Keep the foundation database on stock SQLite with the existing current-user Windows ACL and record the at-rest encryption gap.
- (b) Encrypt the foundation database too, as a separate scope and acceptance gate.

**Proposal recommendation:** (a) for now. Do not imply this database is encrypted. Any later change requires its own tested decision and migration plan.

### OD-5 — Protection for a future memory data key

- (a) DPAPI CurrentUser wrapping for the data-encryption key.
- (b) TPM-sealed key with Windows Hello PIN, dependent on unresolved D2-01 gates.

**Proposal recommendation:** (a) if memory encryption is later approved, because it is available in-box and fits the current device model. It does not protect against other code running as the same Windows user and it does not survive profile/device loss by itself.

### OD-6 — Recovery and loss acceptance

- (a) One-time random recovery code shown once and stored by the Owner off-device.
- (b) Owner passphrase protecting a recovery copy of the data key.
- (c) No recovery; accept that user-created memories may be permanently lost on key loss.

**Proposal recommendation:** (a), subject to a reviewed format, secure one-time handling, test coverage and a clear statement about unrecoverable data. No recovery method is implemented today.

### OD-7 — Backup scope, destination and retention

- (a) Local encrypted snapshots plus a recovery-key envelope; retention count and duration must be explicitly set.
- (b) Off-device backup (requires a separately named and approved destination, privacy review and retention policy).
- (c) Exclude memory from backup; accept its loss.

Also decide whether AERON keeps a copy of ingested source documents or only derived/indexed content.

**Proposal recommendation:** (a), local-only, after OD-2/OD-3/OD-5/OD-6 have been approved and verified. No cloud destination is configured or approved. A backup is not a substitute for a tested restore.

### OD-8 — Whether persistent memory may be enabled

- (a) Keep production persistence Disabled until D2-10, D2-11, the data-protection spike, recovery and backup decisions, and a separate implementation authorization are complete.
- (b) Enable production persistence after spike evidence alone.

**Proposal recommendation:** (a). Spike evidence alone is not production readiness.

## 2. Requirements before any durable usage ledger

Even if memory persistence decisions are resolved, the usage ledger still needs a narrowly-scoped Owner-approved telemetry policy. The first persistent version should contain only:

- UTC timestamp and accounting month;
- provider, model and shared quota-pool identifiers;
- provider-reported input, output and cached-input token counts;
- success/failure outcome and a provider attempt correlation ID;
- catalog evidence version and eligibility-policy verdict.

It must not store prompts, completions, uploaded content, credentials, authorization headers, provider secrets, or raw HTTP payloads. Missing token usage must remain Unknown; estimates must not enter the verified monthly total. Duplicate attempt IDs must be idempotent.

The Owner must also decide telemetry retention duration, deletion behavior, access control, backup inclusion, restore tests and whether a user-visible disclosure is required before the first live request. These are separate from selecting a SQLite encryption engine.

## 3. Provider account eligibility is a separate gate

A provider cannot be used just because an API route is labelled free. AERON must check official minimum-age and consent terms, regional availability, proxy/API permission, current pricing and data-handling terms. When the account holder is not eligible or required guardian consent has not been obtained, the route remains excluded. No account creation, age-gate bypass, identity-gate bypass or credential workaround is part of this mission.

## 4. Approval procedure

This document is not a resolution. To make a decision binding, the Project Owner must explicitly choose an option for each applicable OD entry and record the dated resolution in the canonical M2 decision register. The implementation status and relevant tests must then be updated together.

No agent should write a resolution to the register based on a general “continue” instruction. No persistent SQLite migration, telemetry file, backup, key, or startup wiring is authorized by this pack.

## 5. Status

- D2-10: UNRESOLVED.
- D2-11: UNRESOLVED.
- OD-1 through OD-8: recommendations presented; no option selected.
- Mission 19 usage ledger: process-local only.
- Mission 20 provider eligibility: fail-closed offline checks; no real provider pre-approved.
- Production persistence: DISABLED.
- OmniRoute: untouched.
