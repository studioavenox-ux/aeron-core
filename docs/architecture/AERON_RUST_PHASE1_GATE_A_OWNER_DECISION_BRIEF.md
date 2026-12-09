# AERON Rust Phase 1 — Gate-A Owner Decision Brief

> **Status: `PROPOSED — AWAITING OWNER DECISION`.**
>
> This brief supports Mission 11 review of the corrected design pack. It does not approve any option, amend the authoritative M2 register, appoint a reviewer, authorize implementation, or enable a production capability.
>
> - **Prepared:** 2026-12-07 (UTC)
> - **Companion design:** [`AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md`](AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md)
> - **Authoritative M2 register:** [`M2-DECISION-REGISTER.md`](../specifications/M2/M2-DECISION-REGISTER.md) — unchanged
> - **Session branch:** `arena/38741e26-aeron-core`
> - **Base HEAD:** `ab51800187cb232bb1f4f1c4af35fc0563ae5b18`

## 1. Authority and decision status

The hybrid ADR is the Owner-selected target direction, but Phase 1 remains design-only until the Owner records the Gate-A decisions and separately authorizes implementation.

Status labels in this brief:

| Label | Meaning |
|---|---|
| `PROPOSED` | Recommended engineering option; not approved |
| `AWAITING OWNER DECISION` | No authoritative approval record exists |
| `APPROVED BY EXISTING RECORD` | Already resolved in an authoritative record; not re-decided here |
| `DEFERRED TO LATER GATE` | Not required for Phase 1 design approval because the affected capability is excluded |

No `RUST-OD` entry is approved by an existing authoritative record. D2-10 remains `UNRESOLVED` in the M2 register. The scoped native-diagnostics proposal below does not resolve the broader D2-10 policy.

Gate labels:

- **A** — before Phase 1 design approval.
- **B** — before Phase 1 implementation.
- **C** — before production release of the affected capability or claim.
- **D** — later milestone.

## 2. Decision summary

| ID | Status | Earliest gate | Recommended direction |
|---|---|---|---|
| `RUST-OD-01` | `AWAITING OWNER DECISION` | A/B | Approve corrected foundation scope at A; defer implementation authorization to B |
| `RUST-OD-02` | `AWAITING OWNER DECISION` | B | Approve minimal BLUEPRINT reconciliation before implementation |
| `RUST-OD-03` | `AWAITING OWNER DECISION` | A | Approve corrected 16-export ABI and echo-only Phase 1 dispatch |
| `RUST-OD-04` | `AWAITING OWNER DECISION` | A/B | Provisionally select the proposed pin; require exact runner verification before B |
| `RUST-OD-05` | `AWAITING OWNER DECISION` | A/B/C | Approve static-CRT/one-DLL policy; require PE evidence before B/C |
| `RUST-OD-06` | `AWAITING OWNER DECISION` | A/C | Approve signed manifest/catalog and Authenticode trust policy; operational evidence at C |
| `RUST-OD-07` | `AWAITING OWNER DECISION` | A/B/C | Approve supply-chain policy; pin tooling at B; attach evidence at C |
| `RUST-OD-08` | `AWAITING OWNER DECISION` | A | Owner appoints a named engineering reviewer |
| `RUST-OD-09` | `AWAITING OWNER DECISION` | A/C | Owner appoints a named independent security reviewer; final sign-off at C |
| `RUST-OD-10` | `AWAITING OWNER DECISION` | A | Approve or replace the coherent §9.5 budget set |
| `RUST-OD-11` | `AWAITING OWNER DECISION` | A | Approve `Faulted`/resource-retention semantics for unresolved native shutdown |
| `RUST-OD-12` | `AWAITING OWNER DECISION` | A/C | Approve Phase 1 evidence matrix at A; release requirements at C |
| `RUST-OD-14` | `AWAITING OWNER DECISION` | A/C | Approve scoped native-diagnostics policy; leave broader D2-10 open |

`RUST-OD-13` (DocumentChunker parity) and `RUST-OD-15` (D2-11 memory/persistence) are deferred and are not Gate-A approvals.

## 3. Decision briefs

### RUST-OD-01 — Phase 1 scope and separate implementation authorization

**1. Exact question requiring Owner resolution**

Does the Owner approve the corrected Phase 1 foundation scope: 16 exports, Windows x64 C ABI, foundation echo/schema 1 only, secure loader, bounded diagnostics, lifecycle integration, and CI/packaging groundwork, with no production feature migration? Separately, does the Owner authorize implementation now or defer that authorization to Gate B?

**2. Recommended option**

Approve the corrected design scope at Gate A. Do **not** authorize implementation in the same decision. Require a later dated implementation authorization after Gate-B prerequisites are evidenced.

**3. Alternatives and trade-offs**

- **Recommended: design approval now, implementation authorization later.** Preserves review separation and prevents documentation from being treated as build authority.
- **Approve design and implementation together.** Faster start, but collapses independent design/security review and risks treating unverified toolchain/ABI assumptions as approved facts.
- **Defer all scope approval.** Avoids premature commitment but leaves Gate-A corrections and reviewer work unresolved.

**4. Security implications**

The recommended option keeps memory, persistence, real-document processing, Owner authentication, tool execution, network effects, and production migration disabled. It also preserves C# M2 as the only authority root.

**5. Gate affected**

A for scope; B for implementation authorization.

**6. Evidence required before approval**

- Corrected design pack and this brief.
- Confirmation that Phase 1 contains only foundation echo/schema 1.
- Confirmation that no runtime source, project, test, workflow, memory, persistence, authentication, or tool capability is authorized by scope approval.
- Named engineering and security reviewers recorded under `RUST-OD-08` and `RUST-OD-09`.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-02 — Minimum BLUEPRINT reconciliation

**1. Exact question requiring Owner resolution**

Will the Owner authorize a separately reviewed BLUEPRINT change limited to future eligible Core-engine language placement, preserving WPF, .NET 10, Windows integration, desktop lifecycle, M2 security, and existing C# components?

**2. Recommended option**

Approve the reconciliation proposal at Gate A and require the actual minimal diff to be separately authorized and applied before Phase 1 implementation.

**3. Alternatives and trade-offs**

- **Recommended: narrow reconciliation before implementation.** Removes the C#-only versus Rust-Core ambiguity without rewriting historical decisions.
- **Leave BLUEPRINT unchanged and rely only on the ADR.** Avoids a documentation change but leaves two authoritative-seeming records.
- **Broad BLUEPRINT rewrite.** Higher risk of accidental changes to confirmed desktop/security decisions; not recommended.

**4. Security implications**

A narrow reconciliation prevents implementers from inferring that M2 security, Windows integration, or lifecycle authority may move to Rust. It does not weaken any confirmed constraint.

**5. Gate affected**

B for the actual documentation change; proposal review at A.

**6. Evidence required before approval**

- Exact proposed diff limited to the ADR §2.5 scope.
- Governance review confirming WPF/.NET/Windows/lifecycle/M2 remain unchanged.
- Historical record preservation.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`. `BLUEPRINT.md` remains unchanged.

---

### RUST-OD-03 — Corrected ABI, operation dispatch, and shutdown order

**1. Exact question requiring Owner resolution**

Does the Owner approve the corrected 16-export Phase 1 ABI, including:

- `operation_kind` and `operation_schema_version`;
- foundation echo/schema 1 as the only Phase 1 workload;
- no native blocking wait or error-object exports;
- deterministic failure outputs;
- runtime required-symbol preflight plus CI/signed exact export-table enforcement;
- status-plus-state shutdown polling;
- worker join before child-handle destruction?

**2. Recommended option**

Approve the corrected §3 ABI as the Phase 1 design baseline, subject to engineering/security review and subsequent compiled conformance evidence.

**3. Alternatives and trade-offs**

- **Recommended: 16-export foundation surface.** Removes blocking-wait ambiguity and native error-handle ownership while retaining variable-length result support.
- **Retain 21 exports.** More future-facing, but carries unused error objects, a blocking wait, and additional failure/lifetime complexity into Phase 1.
- **Reduce further by removing result handles.** Smaller surface, but weakens ownership clarity for variable-length outputs and complicates the future DocumentChunker path.

**4. Security implications**

The smaller surface reduces unsafe boundary area and error-ownership risk. Echo-only dispatch prevents accidental activation of document, memory, authentication, or tool workloads.

**5. Gate affected**

A.

**6. Evidence required before approval**

- C/Rust/C# declaration review.
- 96-byte `AeronOperationStart` offset review.
- 16-symbol inventory review.
- Status-only failure and deterministic-output review.
- Shutdown ordering review.
- Engineering and security reviewer sign-off.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-04 — Rust/MSVC/SDK pin and CI runner

**1. Exact question requiring Owner resolution**

Will the Owner provisionally select Rust 1.100.1, Rust 2024, `x86_64-pc-windows-msvc`, Visual Studio 2022 17.14 Build Tools, MSVC v143 14.44.35211, and Windows SDK 10.0.26100.0, conditional on exact runner verification before implementation?

**2. Recommended option**

Approve the proposed pin as the design baseline, with an explicit stop condition: if the approved runner cannot provide the exact toolset/SDK, return to the Owner rather than silently substituting `windows-latest` or another version.

**3. Alternatives and trade-offs**

- **Recommended: proposed VS2022/v143 pin.** MSVC 14.44.35211 is documented as supported through 2032-01-13.
- **Use a moving `windows-latest` image.** Less setup, but non-reproducible and incompatible with release evidence.
- **Use VS2026/MSVC 14.50.** Newer tooling, but shorter servicing lifecycle and a different support posture.
- **Select another SDK servicing revision.** May be necessary if the runner cannot provide 10.0.26100.0; requires an explicit reviewed substitution.

**4. Security implications**

Pinned tooling reduces supply-chain drift and makes provenance meaningful. Exact runner identity and tool hashes must be recorded.

**5. Gate affected**

A for provisional selection; B for exact verification.

**6. Evidence required before approval**

- `rustc 1.100.1` and Cargo version output.
- MSVC 14.44.35211 and SDK 10.0.26100.0 installation evidence.
- Runner image identity and installation recipe.
- Confirmation that no unapproved fallback toolchain is used.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`. No toolchain compatibility is claimed without build evidence.

---

### RUST-OD-05 — Static CRT and dependency policy

**1. Exact question requiring Owner resolution**

Will the Owner approve static MSVC CRT for the initial DLL, a target of one first-party DLL with no non-system dependencies, a reviewed system-DLL/API-set allowlist, and mandatory PE/clean-VM evidence?

**2. Recommended option**

Approve the policy at Gate A; require PE import/export evidence and clean-Windows validation before implementation acceptance/release.

**3. Alternatives and trade-offs**

- **Recommended: static CRT, minimal dependency set.** Avoids an unspecified VC runtime dependency but increases DLL size and requires import verification.
- **Dynamic CRT with app-local redistributable.** Smaller DLL, but adds runtime packaging, versioning, and dependency-search obligations.
- **Allow unreviewed dependencies.** Not recommended; expands supply-chain and load-hijacking risk.

**4. Security implications**

Static CRT does not remove native risk. Every non-system dependency must be signed, hashed, inventoried, and app-local. System imports must be allowlisted.

**5. Gate affected**

A policy; B/C evidence.

**6. Evidence required before approval**

- Approved system-DLL/API-set allowlist.
- `dumpbin`/equivalent import and export evidence.
- Dependency closure and manifest.
- Clean Windows 11 x64 load with no developer tools.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-06 — Signing publisher and manifest/catalog trust

**1. Exact question requiring Owner resolution**

What release trust mechanism will AERON use: signed manifest/catalog, approved Authenticode publisher, certificate custody, rotation, and update procedure?

**2. Recommended option**

Approve a signed manifest or catalog containing the approved artifact hashes, with Authenticode verification of the managed interop assembly, Rust DLL, and every non-system dependent DLL against an Owner-approved publisher. Permit only compile/configuration-isolated test trust for development.

**3. Alternatives and trade-offs**

- **Recommended: signed catalog/manifest plus Authenticode.** Strong provenance and update binding; requires certificate custody and rotation procedures.
- **Hash-only local manifest.** Simpler, but the manifest itself lacks a trust anchor.
- **No release signature requirement.** Weakest option; not recommended for a native in-process component.

**4. Security implications**

Hash equality alone is not trust. The loader must fail closed on missing/untrusted signatures, stale artifacts, unexpected dependency-closure modules, and test-trust use in production.

**5. Gate affected**

A policy; C operational evidence.

**6. Evidence required before approval**

- Approved publisher subject and certificate custody owner.
- Catalog/manifest schema and trust-anchor design.
- Rotation/revocation/update procedure.
- Negative tests for untrusted publisher, missing signature, hash mismatch, and stale module.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-07 — Supply-chain tooling, exceptions, SBOM, and provenance

**1. Exact question requiring Owner resolution**

Which audit/licence/SBOM tools and versions will be approved, what exception process applies, and what provenance/retention evidence is required?

**2. Recommended option**

Approve a policy requiring a committed lockfile, no floating git dependencies, pinned `cargo audit`/`cargo deny`/SBOM tooling, transitive dependency inventory, reviewed exceptions with expiry, and build provenance. Select exact tool versions before implementation.

**3. Alternatives and trade-offs**

- **Recommended: pinned tooling and fail-closed exceptions.** Reproducible and auditable, but requires maintenance.
- **Manual dependency review only.** Lower tooling overhead, but weak transitive coverage and poor repeatability.
- **Allow unreviewed exceptions.** Not recommended; undermines release evidence.

**4. Security implications**

The Rust DLL runs in-process with M2. Dependency compromise or licence ambiguity can affect the entire desktop process and release.

**5. Gate affected**

A policy; B tool pins; C artifacts.

**6. Evidence required before approval**

- Approved tool/version list.
- Exception workflow and expiry rules.
- SBOM schema and retention policy.
- Provenance fields: source SHA, toolchain, flags, lockfile hash, DLL hashes, runner identity, build command.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-08 — Engineering reviewer appointment

**1. Exact question requiring Owner resolution**

Who is the named engineering reviewer responsible for the corrected ABI, loader, lifecycle, CI, and toolchain design?

**2. Recommended option**

The Owner appoints a named reviewer before Gate-A design approval and records the review scope and outcome.

**3. Alternatives and trade-offs**

- **Recommended: named independent engineering reviewer.** Clear accountability and review traceability.
- **Rely on the author alone.** No independent check; not recommended.
- **Defer appointment until after implementation.** Reverses the intended design gate and is not recommended.

**4. Security implications**

The reviewer must examine unsafe boundary code, handle lifetime, loader trust, lifecycle failure, and CI evidence, not only document formatting.

**5. Gate affected**

A.

**6. Evidence required before approval**

- Reviewer name/role recorded by the Owner.
- Review checklist covering F-01 through F-12.
- Signed/dated review record.
- No unresolved critical/high engineering finding.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`. No reviewer is appointed by this brief.

---

### RUST-OD-09 — Independent security reviewer appointment

**1. Exact question requiring Owner resolution**

Who is the named independent security reviewer for the in-process trust boundary, loader, diagnostics, dependency policy, crash behavior, and supply chain?

**2. Recommended option**

The Owner appoints the reviewer before Gate-A design approval, with a second sign-off on implementation/release evidence at Gate C.

**3. Alternatives and trade-offs**

- **Recommended: independent security reviewer with A/C touchpoints.** Separates design review from implementation evidence.
- **Use the engineering reviewer only.** Fewer people, but weakens independence.
- **Defer security review to release.** Leaves high-risk design assumptions unchallenged until late.

**4. Security implications**

The reviewer must explicitly accept that in-process Rust is not an OS sandbox and that D2-04 remains relevant to future untrusted agents.

**5. Gate affected**

A appointment/design review; C final sign-off.

**6. Evidence required before approval**

- Reviewer name/role recorded by the Owner.
- Threat-model and loader review.
- Diagnostics/D2-10 scoped review.
- Dependency and crash-recovery review.
- No unresolved critical/high security finding.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`. No reviewer is appointed by this brief.

---

### RUST-OD-10 — Performance, allocation, memory, and latency budgets

**1. Exact question requiring Owner resolution**

Will the Owner approve, replace, or reject the proposed §9.5 budget set, including the distinct 20 ms native-terminal-to-managed-continuation budget and 50 ms authoritative-change-to-native-cancellation-request budget?

**2. Recommended option**

Approve the ADR-derived thresholds and the separate 50 ms authority-monitor budget as distinct measurements. Require reporting of each distribution and the end-to-end distribution without inventing a combined pass/fail threshold.

**3. Alternatives and trade-offs**

- **Recommended: adopt §9.5 with separate intervals.** Preserves the ADR budgets and makes authority propagation measurable.
- **Use only one combined latency budget.** Simpler dashboard, but hides which segment regressed.
- **Defer all numeric budgets.** Avoids commitment but leaves performance-driven migration and acceptance untestable.

**4. Security implications**

Budgets are not security controls, but missed cancellation/shutdown deadlines can leave work running after Owner stop and must fail closed.

**5. Gate affected**

A.

**6. Evidence required before approval**

- Approved baseline hardware and Windows/build configuration.
- Benchmark method and sample sizes.
- Approved p50/p95/p99, allocation, memory, startup, cancellation, and shutdown thresholds.
- Stop/rollback rule.
- DocumentChunker-specific budgets remain deferred to `RUST-OD-13`.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-11 — Native shutdown failure semantics

**1. Exact question requiring Owner resolution**

If native shutdown cannot prove terminal operations, joined workers, and safe release within 4.5 seconds, will the Owner approve the proposed `Faulted` lifecycle path that suppresses clean-stopped claims and retains unresolved handles, the DLL, security, and logger until process exit?

**2. Recommended option**

Approve the §6.7 proposal, including the required coordinator/host changes and acceptance tests.

**3. Alternatives and trade-offs**

- **Recommended: `Faulted` plus resource/security/logger retention.** Honest failure state and no forced free; may keep resources alive until process exit.
- **Keep current catch-and-stop behavior.** No host changes, but can falsely report clean shutdown after unresolved native work.
- **Forcibly destroy/unload after timeout.** Appears deterministic but risks use-after-free, deadlock, or process crash; not recommended.

**4. Security implications**

The recommended path preserves fail-closed state and avoids claiming that Owner stop completed when native work may still be running. It does not roll back external effects; Phase 1 has none.

**5. Gate affected**

A.

**6. Evidence required before approval**

- Approved lifecycle/host change plan.
- Tests for non-cooperative native workload, <4.5 s hook return, `Faulted` transition, no clean-stopped journal/log, retained handles/DLL/security/logger, redacted flush, idempotent disposal, and normal `Ready` cleanup.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`. No runtime lifecycle behavior was changed.

---

### RUST-OD-12 — Phase 1 acceptance and release requirements

**1. Exact question requiring Owner resolution**

Will the Owner approve the Phase 1 evidence matrix in design-pack §12 now, while deferring production-release requirements and concrete crash-supervision evidence to Gate C?

**2. Recommended option**

Approve the Phase 1 design/implementation evidence matrix at Gate A. Require a separate release gate for signing operations, clean-VM evidence, SBOM/provenance, crash supervision, and final security/Owner acceptance.

**3. Alternatives and trade-offs**

- **Recommended: approve Phase 1 evidence now, release evidence later.** Matches the phased architecture and avoids blocking foundation design on release operations.
- **Require all release evidence before design approval.** Strongest upfront gate, but many artifacts cannot exist before authorized implementation.
- **Approve no measurable acceptance matrix.** Not recommended; makes completion subjective.

**4. Security implications**

A measurable matrix prevents documentation completeness from being mistaken for runtime/security validation.

**5. Gate affected**

A for Phase 1 evidence; C for release.

**6. Evidence required before approval**

- Approved §12 checklist and evidence matrix.
- Agreement that compiled evidence is mandatory before Phase 1 acceptance.
- Agreement that no production feature is enabled by Phase 1.
- Gate-C release requirements recorded separately.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

---

### RUST-OD-14 — Scoped D2-10 native-diagnostics policy

**1. Exact question requiring Owner resolution**

Will the Owner approve the Phase 1 native-diagnostics subset in design-pack §7.4.1 while leaving broader D2-10 vault/state-file policy unresolved?

**2. Recommended option**

Approve the scoped structural policy: fixed fields only, no free text, no native error text, no payload/vault/secret/path/provider/panic data, C# redaction as secondary defense, and canary evidence.

**3. Alternatives and trade-offs**

- **Recommended: scoped approval now.** Unblocks Phase 1 diagnostics design without pretending to resolve vault/state-file policy.
- **Wait for full D2-10 resolution.** Broader certainty, but unnecessarily blocks a foundation that has no vault/state-file write path.
- **Rely on pattern redaction only.** Weak; opaque DPAPI/AES-GCM bytes may evade pattern matching.

**4. Security implications**

Structural exclusion is stronger than downstream filtering. The broader D2-10 decision still controls vault/state-file ACL hardening and optional key fingerprints.

**5. Gate affected**

A for native subset; C for broader policy when vault/state capabilities ship.

**6. Evidence required before approval**

- Owner record adopting §7.4.1 scope.
- Confirmation that `M2-DECISION-REGISTER.md` remains unchanged and D2-10 remains unresolved broadly.
- Canary test plan covering diagnostics, logs, stderr, panic output, crash metadata, and retained buffers.

**7. Status**

`PROPOSED — AWAITING OWNER DECISION`.

## 4. D2-10 implications

The scoped proposal does not decide:

- whether vault bytes require additional ACL hardening;
- whether key fingerprints may appear in diagnostics;
- how opaque DPAPI/AES-GCM material is handled in every state file;
- diagnostic mode, retention, or dump policy;
- persistence readiness under D2-11.

Those remain governed by the authoritative M2 register and later Owner decisions. The Phase 1 design simply excludes secret-shaped material from native diagnostics and prohibits real-document processing.

## 5. Deferred decisions

### RUST-OD-13 — DocumentChunker parity

`DEFERRED TO LATER GATE`. Any future harness must be synthetic-only and default-off. Exact parity is not currently defined because the C# UTF-16 implementation can split surrogate pairs while ordinary UTF-8 cannot represent lone surrogates. A future proposal must resolve reference semantics and obtain separate authorization.

### RUST-OD-15 — D2-11 memory/persistence

`DEFERRED TO LATER GATE`. Memory remains disabled, no file-backed mode exists, and real-document processing is prohibited. D2-11 and OD-1–OD-8 remain unresolved in the authoritative records.

## 6. Owner decision record template

No row below is completed. The Owner must record decisions explicitly; silence is not approval.

| Decision ID | Owner-selected option or required change | Approval date | approving record/reference | Gate released | Conditions/evidence still required |
|---|---|---|---|---|---|
| `RUST-OD-01` |  |  |  |  |  |
| `RUST-OD-02` |  |  |  |  |  |
| `RUST-OD-03` |  |  |  |  |  |
| `RUST-OD-04` |  |  |  |  |  |
| `RUST-OD-05` |  |  |  |  |  |
| `RUST-OD-06` |  |  |  |  |  |
| `RUST-OD-07` |  |  |  |  |  |
| `RUST-OD-08` |  |  |  |  |  |
| `RUST-OD-09` |  |  |  |  |  |
| `RUST-OD-10` |  |  |  |  |  |
| `RUST-OD-11` |  |  |  |  |  |
| `RUST-OD-12` |  |  |  |  |  |
| `RUST-OD-14` |  |  |  |  |  |

## 7. Final boundary statement

This brief prepares decisions; it does not make them. Mission 11 remains design-only. No Rust/C# implementation, project, test, workflow, runtime behavior, memory/persistence capability, Owner authentication, tool activation, commit, push, or PR is authorized by this document.
