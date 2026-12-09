# AERON Rust Phase 1 — Mission 12 Owner Decision Review & Gate-A Readiness

> **Status: `REVIEW — AWAITING OWNER DECISION`.**
>
> This document is a **readiness review**, not a decision record. It does not approve any option, amend the authoritative M2 register, appoint a reviewer, authorize implementation, or enable a production capability. Silence is not approval. No `RUST-OD` entry is approved by this review.
>
> - **Prepared:** 2026-12-09 (UTC)
> - **Mission:** Mission 12 — Owner Decision Review & Gate-A Readiness
> - **Session branch:** `arena/fc38e490-aeron-core`
> - **Session HEAD:** `b6101fe7990eb8ed7041411676e4dd4b18884e15` (`Add M2 specification and preliminary security foundation`)
> - **Authoritative Mission 11 artifacts reviewed:** `main` at `174a7298d40b1a7266536d20411803b5fce58d84` (= `origin/main`, `origin/HEAD`)
> - **Companion design:** [`AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md`](AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md) (on `main`)
> - **Companion brief:** [`AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md`](AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md) (on `main`)
> - **Authoritative M2 register:** [`M2-DECISION-REGISTER.md`](../specifications/M2/M2-DECISION-REGISTER.md) (on `main`) — unchanged by this review

---

## 1. Executive summary

Mission 12 was assigned to establish, from repository evidence, what is technically complete, what requires Owner approval, what requires independent engineering evidence, what prevents Gate-A design approval, and what must happen before implementation authorization.

**Headline verdict: Gate-A design corrections are documented and reviewable, but Gate-A design approval has not been granted, and Rust Core Phase 1 implementation is not authorized.**

What Mission 12 verified:

- The Mission 11 corrected design pack (2,057 lines) and Owner decision brief (589 lines) exist on `main` and are internally consistent. Their cited SHA-256 provenance values were recomputed and match exactly.
- The pack's repository-baseline claims were independently re-verified against the tree: 10 `.csproj` files (5 source + 5 test), a 5-assembly TRX gate, and a cooperative (non-enforced) 5-second shutdown-hook timeout. All match.
- No Rust implementation exists anywhere in the repository: no `.rs` files, no `Cargo.toml`, no `Cargo.lock`, no `rust-toolchain.toml`, no managed interop project, on either the session HEAD or `main`.
- All 13 in-scope Owner decisions (`RUST-OD-01` through `RUST-OD-12` and `RUST-OD-14`) are `UNRESOLVED` / `AWAITING OWNER DECISION`. `RUST-OD-13` and `RUST-OD-15` are deferred. No approval record for any of them was found in any governance document.
- No engineering reviewer and no independent security reviewer has been appointed. Every mention of reviewers in the repository records them as unresolved.
- No Rust Phase 1 implementation authorization exists. The only recorded build authorization in the repository is the M2 (C# security kernel) authorization, which explicitly is not M2 acceptance and does not extend to Rust.
- `BLUEPRINT.md` is unchanged and contains no Rust reference on either history line. `D2-10` and `D2-11` remain `UNRESOLVED` in the authoritative M2 register.

**Critical repository-integrity finding (see §2):** the Mission 12 session checkout does **not** contain the Mission 11 working tree. The session branch is at `b6101fe` with a clean working tree (0 entries), while the Mission 11 artifacts live on `main` at `174a729`. Mission 12 therefore performed its analysis read-only against `main` and created this report on the session branch as instructed. The Owner must reconcile branch placement before treating this report as the authoritative record (see §8, action 1).

Nothing in this review changes the Mission 11 verdict: **design work complete, design approval pending, implementation unauthorized.**

---

## 2. Repository integrity findings

### 2.1 Session state (verified by direct inspection)

| Item | Verified value |
|---|---|
| Current branch | `arena/fc38e490-aeron-core` |
| Current HEAD | `b6101fe7990eb8ed7041411676e4dd4b18884e15` — `Add M2 specification and preliminary security foundation` |
| Working-tree status | **Clean — 0 entries** (`git status --porcelain` empty) |
| Tracked modifications | None |
| Untracked files | None |
| Files in session HEAD tree | 110 |
| `docs/architecture/` in session HEAD | `BLUEPRINT.md` only |
| Clone depth | Shallow (`.git/shallow` present; 2 commits visible locally) |

### 2.2 Divergence from the Mission 11 handoff report

The Mission 12 handoff reported Mission 11's state as: branch `arena/38741e26-aeron-core`, base HEAD `ab51800187cb232bb1f4f1c4af35fc0563ae5b18`, 215 working-tree entries, 25 tracked modifications, and two untracked Mission 11 documents. **None of those observations match this checkout**, and the handoff itself warned they were historical observations, not guaranteed current facts. Mission 12 verified the following:

1. **The session branch is not the Mission 11 branch.** The Mission 11 branch (`arena/38741e26-aeron-core`) exists on `origin` at `bb30800a42957f66f3677f2f17f9f0bbd39c13d7` and was merged into `main` via PR #15 (`174a729`, `docs: add Rust Phase 1 Gate-A design and Owner brief`). The session branch (`arena/fc38e490-aeron-core`) is a different branch at `b6101fe`.
2. **The Mission 11 base HEAD `ab51800…` is not present in this shallow clone** (`git cat-file -t` fails). It could not be verified locally. No fetch was performed, per the Mission 12 constraint against mutating repository state beyond the single authorized write. This is recorded as an unverified item, not as a discrepancy.
3. **The session HEAD predates the Mission 11 baseline.** Session HEAD contains 110 files; `main` contains 312 files. The Mission 11 pack (§14.5) reports a 311-file pre-Mission-11 baseline plus the one added Owner brief = 312 on `main`, which matches the observed `main` tree count exactly. The session HEAD is an earlier snapshot of the same project lineage (e.g., `AppLifecycleCoordinator.cs` is 455 lines in session HEAD vs. 516+ lines on `main`; the pack's line citations match `main`, not session HEAD).
4. **The "215 entries / 25 modifications" working tree does not exist here.** This checkout is clean. Mission 12 preserved all existing work trivially — there was nothing to preserve in this working tree — and modified nothing except the single authorized report file.

### 2.3 Where the authoritative artifacts actually live

| Artifact | Session HEAD (`b6101fe`) | `main` (`174a729`) |
|---|---|---|
| `ADR-RUST-CORE-HYBRID.md` | Absent | Present (1,218 lines) |
| `ADR-RUST-CORE-TECHNICAL-REVIEW.md` | Absent | Present (731 lines) |
| `AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md` | Absent | Present (2,057 lines) |
| `AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md` | Absent | Present (589 lines) |
| `M2-DECISION-REGISTER.md` | Absent | Present (429 lines) |
| `BLUEPRINT.md` | Present, identical to `main` (byte-identical; no Rust mention) | Present |
| Rust source / manifests / interop project | Absent | Absent |

Mission 12 read all Mission 11 artifacts from `main` using read-only `git show` / `git grep` / `git ls-tree`. No branch was switched, no file was checked out, and no repository state was altered for the analysis.

### 2.4 Provenance verification (recomputed)

The pack (§2.2) cites SHA-256 values for its inputs. Mission 12 recomputed them against the `main` blobs:

| Input | Pack-cited SHA-256 | Recomputed | Match |
|---|---|---|---|
| `ADR-RUST-CORE-HYBRID.md` | `35f6f704…6222` | `35f6f704…6222` | Yes |
| `ADR-RUST-CORE-TECHNICAL-REVIEW.md` | `afe04328…84d1` | `afe04328…84d1` | Yes |
| `BLUEPRINT.md` | `2b65557b…6fdfd6ca` | `2b65557b…6fdfd6ca` | Yes |
| `AERON_OWNER_DECISION_PACK_M1_M2.md` | `0ce30719…089dd` | `0ce30719…089dd` | Yes |

### 2.5 Baseline claims re-verified

| Pack claim | Session HEAD | `main` | Verdict |
|---|---|---|---|
| Exactly 10 `.csproj` (5 source + 5 test) | 10 confirmed | 10 confirmed | Holds on both |
| CI requires exactly 5 TRX assemblies | `$trxFiles.Count -ne 5` confirmed | Same gate confirmed | Holds on both |
| Architecture tests assert 10 projects / 5 source projects | Confirmed (lines 43–51, 77) | Confirmed (lines 43–51, 77) | Holds on both |
| 5-second hook timeout is cooperative, not enforced | Confirmed (lines 26, 452–455) | Confirmed (lines 26, 513–516) | Holds on both; line numbers differ by history line |
| `Aeron.Security` free of `LibraryImport`/`DllImport` | Confirmed by test structure | Confirmed by test structure | Holds |
| No Rust/FFI artifacts exist | Confirmed | Confirmed | Holds |

### 2.6 Integrity conclusion

The repository is **intact but split across two history lines in this session**. The authoritative Mission 11 record is on `main`; the Mission 12 session branch is an older, clean snapshot that does not contain it. Mission 12's analysis is valid because it was performed against `main`, but this report — created on the session branch as instructed — must be reconciled onto the authoritative history line before it can serve as a governance record (see §8). No evidence of tampering, loss, or unauthorized modification was found. All existing files were preserved; the only write is this report.

---

## 3. Complete Owner decision analysis

For each decision: the exact question, why it matters, available alternatives, Mission 12's technically justified recommendation, risks and trade-offs, consequences of non-approval, and the earliest affected gate. **Recommendations are advisory only. No decision is approved by this review.**

### 3.1 RUST-OD-01 — Phase 1 scope and separate implementation authorization

- **Exact question:** Does the Owner approve the corrected Phase 1 foundation scope (16 exports, Windows x64 C ABI, foundation echo/schema 1 only, secure loader, bounded diagnostics, lifecycle integration, CI/packaging groundwork, no production feature migration) — and, separately, does the Owner authorize implementation now or defer that authorization to Gate B?
- **Why it matters:** This is the root gate. Scope approval without separate implementation authorization preserves the separation between design review and build authority. Collapsing them would let documentation completeness masquerade as build permission.
- **Alternatives:** (a) Approve scope at Gate A, authorize implementation later at Gate B (recommended). (b) Approve scope and implementation together. (c) Defer all scope approval.
- **Recommendation:** Approve the corrected scope at Gate A; do **not** authorize implementation in the same decision. Require a later dated authorization after Gate-B prerequisites (toolchain verification, BLUEPRINT reconciliation, reviewer sign-offs) are evidenced. Mission 12 concurs with the brief: the scope is narrow (echo-only, no memory/persistence/auth/tools), which is precisely what makes it safe to approve as a design while withholding build authority.
- **Risks and trade-offs:** Option (b) is faster but collapses independent review and risks treating unverified toolchain/ABI assumptions as approved facts. Option (c) avoids commitment but leaves the Gate-A corrections and reviewer work in limbo indefinitely.
- **Consequences of non-approval:** Phase 1 remains design-only. No Rust workspace, interop project, or runtime change may begin. The corrected design remains a proposal.
- **Earliest affected gate:** **A** (scope); **B** (implementation authorization).

### 3.2 RUST-OD-02 — Minimum BLUEPRINT reconciliation

- **Exact question:** Will the Owner authorize a separately reviewed `BLUEPRINT.md` change limited to future eligible Core-engine language placement, preserving WPF, .NET 10, Windows integration, desktop lifecycle, M2 security, and existing C# components?
- **Why it matters:** `BLUEPRINT.md` §1 states `Language = C# 14` globally while the hybrid ADR directs future Core-engine work to Rust. Two authoritative-seeming records that disagree invite implementers to infer unauthorized authority (e.g., that M2 security or lifecycle may move to Rust). Mission 12 verified `BLUEPRINT.md` is byte-identical on both history lines with zero Rust references — the conflict is real and unresolved.
- **Alternatives:** (a) Narrow reconciliation before implementation (recommended). (b) Leave BLUEPRINT unchanged and rely only on the ADR. (c) Broad BLUEPRINT rewrite.
- **Recommendation:** Approve the narrow reconciliation proposal at Gate A and require the actual minimal diff to be separately authorized and applied before Phase 1 implementation. The ADR §2.5 scope (a §1/§3 note on eligible future Core-engine responsibilities) is the correct minimal change. A broad rewrite risks accidental alteration of confirmed desktop/security decisions.
- **Risks and trade-offs:** Option (b) avoids a documentation change but preserves the ambiguity. Option (c) maximizes regression risk against confirmed decisions.
- **Consequences of non-approval:** The documentation conflict persists. Implementation must not begin, because implementers would work under contradictory authority records.
- **Earliest affected gate:** **B** for the actual change; proposal review at **A**.

### 3.3 RUST-OD-03 — Corrected ABI, operation dispatch, and shutdown order

- **Exact question:** Does the Owner approve the corrected 16-export Phase 1 ABI — `operation_kind` / `operation_schema_version` dispatch, foundation echo/schema 1 as the only workload, no native blocking wait or error-object exports, deterministic failure outputs, runtime required-symbol preflight plus CI/signed exact export-table enforcement, status-plus-state shutdown polling, and worker join before child-handle destruction?
- **Why it matters:** The ABI is the security and correctness boundary. The Mission 11 audit (F-01, F-06, F-07) found the original 21-export design carried a blocking wait, unused error handles, and ambiguous failure outputs into Phase 1. The corrected design freezes the 96-byte `AeronOperationStart`, the 16-symbol inventory, and per-export deterministic failure outputs. Mission 12 verified the C header, Rust declarations, and C# declarations in the pack each contain the same 16 exports with the five removed/deferred exports absent from all three.
- **Alternatives:** (a) 16-export foundation surface (recommended). (b) Retain 21 exports. (c) Reduce further by removing result handles.
- **Recommendation:** Approve the corrected §3 ABI as the Phase 1 design baseline, subject to engineering/security review and subsequent compiled conformance evidence. The reduction is technically sound: it removes an entire handle kind and a blocking-wait ambiguity while retaining variable-length result support via the two-call size/copy protocol. Option (c) would weaken ownership clarity for variable-length outputs and complicate the future DocumentChunker path.
- **Risks and trade-offs:** The 16-export surface still requires disciplined review of every layout, offset, and ownership rule. Runtime preflight proves required-symbol presence only; unexpected-export detection rests on CI exact-table enforcement plus signed-artifact binding (pack §3.6.1). If the Owner requires runtime unexpected-export detection, that is a materially larger design (PE parser) and must be separately designed, reviewed, and fuzzed.
- **Consequences of non-approval:** No ABI freeze. No implementation, no conformance tests, no loader work can be authorized against an unfrozen contract.
- **Earliest affected gate:** **A**.

### 3.4 RUST-OD-04 — Rust/MSVC/SDK pin and CI runner

- **Exact question:** Will the Owner provisionally select Rust 1.100.1, Rust 2024, `x86_64-pc-windows-msvc`, Visual Studio 2022 17.14 Build Tools, MSVC v143 14.44.35211, and Windows SDK 10.0.26100.0, conditional on exact runner verification before implementation?
- **Why it matters:** Reproducible builds and meaningful provenance require an exact toolchain. The current CI runs on `windows-latest` (a moving image), which cannot support release evidence. Mission 12 verified the pack's external claims are internally consistent (MSVC 14.44.35211 servicing through 2032-01-13 per the pack's cited Microsoft sources) but no build evidence exists.
- **Alternatives:** (a) Proposed VS2022/v143 pin (recommended). (b) Moving `windows-latest` image. (c) VS2026/MSVC 14.50. (d) Alternate SDK servicing revision.
- **Recommendation:** Approve the proposed pin as the design baseline with an explicit stop condition: if the approved runner cannot provide the exact toolset/SDK, return to the Owner rather than silently substituting `windows-latest` or another version. VS2022 17.14 is the right servicing choice (long support horizon); VS2026 shortens the servicing lifecycle. The real risk is not the pin but the runner — the exact image and Build Tools installation recipe remain unknown and must be verified before Gate B.
- **Risks and trade-offs:** Option (b) is less setup but non-reproducible and incompatible with release evidence. Option (d) may prove necessary if the runner cannot provide 10.0.26100.0, but requires an explicit reviewed substitution.
- **Consequences of non-approval:** No pinned toolchain. CI cannot produce reproducible native artifacts, and no binary-compatibility claim can be made.
- **Earliest affected gate:** **A** (provisional selection); **B** (exact verification).

### 3.5 RUST-OD-05 — Static CRT and dependency policy

- **Exact question:** Will the Owner approve static MSVC CRT for the initial DLL, a target of one first-party DLL with no non-system dependencies, a reviewed system-DLL/API-set allowlist, and mandatory PE/clean-VM evidence?
- **Why it matters:** An unspecified VC runtime dependency is a classic clean-machine load failure. Static CRT removes that dependency class but increases DLL size and requires import verification. Mission 12 verified no PE evidence exists (no DLL has ever been built).
- **Alternatives:** (a) Static CRT, minimal dependency set (recommended). (b) Dynamic CRT with app-local redistributable. (c) Allow unreviewed dependencies.
- **Recommendation:** Approve the policy at Gate A; require PE import/export evidence and clean-Windows validation before implementation acceptance/release. Option (c) is not acceptable — it expands supply-chain and load-hijacking risk. Option (b) is viable but adds runtime packaging, versioning, and dependency-search obligations that Phase 1 does not need.
- **Risks and trade-offs:** Static CRT does not remove native risk; every non-system dependency must still be signed, hashed, inventoried, and app-local, and system imports must be allowlisted. The allowlist itself is not yet written — it is a Gate-B/C evidence item.
- **Consequences of non-approval:** No packaging policy. Any DLL built without it cannot be loaded on a clean machine with confidence.
- **Earliest affected gate:** **A** (policy); **B/C** (evidence).

### 3.6 RUST-OD-06 — Signing publisher and manifest/catalog trust

- **Exact question:** What release trust mechanism will AERON use — signed manifest/catalog, approved Authenticode publisher, certificate custody, rotation, and update procedure?
- **Why it matters:** Hash equality alone is not trust. The loader design (pack §5) fails closed on missing/untrusted signatures, stale artifacts, and unexpected dependency-closure modules — but the trust anchor itself (publisher, custody, rotation) is an Owner decision that engineering cannot invent. Mission 12 verified no signing policy, publisher, or certificate record exists anywhere in the repository.
- **Alternatives:** (a) Signed catalog/manifest plus Authenticode against an Owner-approved publisher (recommended). (b) Hash-only local manifest. (c) No release signature requirement.
- **Recommendation:** Approve a signed manifest or catalog containing the approved artifact hashes, with Authenticode verification of the managed interop assembly, Rust DLL, and every non-system dependent DLL against an Owner-approved publisher. Permit only compile/configuration-isolated test trust for development. Option (b) lacks a trust anchor; option (c) is not recommended for a native in-process component.
- **Risks and trade-offs:** Option (a) requires certificate custody and rotation procedures — real operational burden, but the only option that makes the loader's fail-closed checks meaningful in release.
- **Consequences of non-approval:** No release trust. Development may proceed only under isolated test trust; no release candidate can be produced or accepted.
- **Earliest affected gate:** **A** (policy); **C** (operational evidence).

### 3.7 RUST-OD-07 — Supply-chain tooling, exceptions, SBOM, and provenance

- **Exact question:** Which audit/licence/SBOM tools and versions will be approved, what exception process applies, and what provenance/retention evidence is required?
- **Why it matters:** The Rust DLL runs in-process with M2. A compromised or ambiguously licensed dependency affects the entire desktop process and the release. The pack (§8.7) specifies the policy shape (committed lockfile, no floating git dependencies, pinned tools, reviewed exceptions with expiry, build provenance) but deliberately does not invent tool versions or approvals.
- **Alternatives:** (a) Pinned tooling and fail-closed exceptions (recommended). (b) Manual dependency review only. (c) Allow unreviewed exceptions.
- **Recommendation:** Approve the policy requiring a committed lockfile, no floating git dependencies, pinned `cargo audit`/`cargo deny`/SBOM tooling, transitive dependency inventory, reviewed exceptions with expiry, and build provenance. Select exact tool versions before implementation. Option (b) has weak transitive coverage and poor repeatability; option (c) undermines release evidence.
- **Risks and trade-offs:** Pinned tooling requires maintenance. The exact tool versions, SBOM schema, and retention policy are all still to be chosen — they are Gate-B/C items, not Gate-A blockers for design approval.
- **Consequences of non-approval:** No supply-chain policy. No dependency may be introduced, and no release evidence can be assembled.
- **Earliest affected gate:** **A** (policy); **B** (tool pins); **C** (artifacts).

### 3.8 RUST-OD-08 — Engineering reviewer appointment

- **Exact question:** Who is the named engineering reviewer responsible for the corrected ABI, loader, lifecycle, CI, and toolchain design?
- **Why it matters:** The corrected design has never been independently reviewed. The Mission 11 audit findings (F-01–F-12) were addressed by the design author; author self-review is not independent verification. Mission 12 verified no reviewer is named anywhere in the repository.
- **Alternatives:** (a) Named independent engineering reviewer before Gate-A approval (recommended). (b) Rely on the author alone. (c) Defer appointment until after implementation.
- **Recommendation:** The Owner appoints a named reviewer before Gate-A design approval and records the review scope and outcome. See §4.1 for qualification and responsibility requirements. Options (b) and (c) reverse the intended design gate and are not recommended.
- **Risks and trade-offs:** The reviewer must examine unsafe boundary code, handle lifetime, loader trust, lifecycle failure, and CI evidence — not only document formatting. A reviewer without FFI/Windows-native depth cannot discharge this role (see §4.1).
- **Consequences of non-approval:** Gate-A design approval cannot be granted. The design remains an unreviewed proposal.
- **Earliest affected gate:** **A**.

### 3.9 RUST-OD-09 — Independent security reviewer appointment

- **Exact question:** Who is the named independent security reviewer for the in-process trust boundary, loader, diagnostics, dependency policy, crash behavior, and supply chain?
- **Why it matters:** The Rust DLL is trusted first-party code running in-process with the M2 security kernel. It is not an OS sandbox. The security review must explicitly accept that boundary, the scoped D2-10 diagnostics policy, and the dependency/trust posture — and must remain engaged through Gate C for implementation/release evidence.
- **Alternatives:** (a) Independent security reviewer with A/C touchpoints (recommended). (b) Use the engineering reviewer only. (c) Defer security review to release.
- **Recommendation:** The Owner appoints the reviewer before Gate-A design approval, with a second sign-off on implementation/release evidence at Gate C. See §4.2 for requirements. Option (b) weakens independence; option (c) leaves high-risk design assumptions unchallenged until late.
- **Risks and trade-offs:** The reviewer must explicitly accept that in-process Rust is not an OS sandbox and that D2-04 (OS isolation between Owner and agents) remains relevant to future untrusted agents. A reviewer who treats the DLL as a sandbox would mis-approve the architecture.
- **Consequences of non-approval:** Gate-A design approval cannot be granted; Gate-C release cannot be granted either.
- **Earliest affected gate:** **A** (appointment/design review); **C** (final sign-off).

### 3.10 RUST-OD-10 — Performance, allocation, memory, and latency budgets

- **Exact question:** Will the Owner approve, replace, or reject the proposed §9.5 budget set — including the distinct 20 ms native-terminal-to-managed-continuation budget and the 50 ms authoritative-change-to-native-cancellation-request budget?
- **Why it matters:** Without approved numeric budgets, performance-driven migration and acceptance are untestable. The pack reconciles the hybrid ADR §12.3 budgets with the separate authority-propagation proposal and correctly keeps the 20 ms and 50 ms intervals distinct (sequential but different segments). Mission 12 verified no baseline measurements exist; all values are proposals.
- **Alternatives:** (a) Adopt §9.5 with separate intervals (recommended). (b) Use only one combined latency budget. (c) Defer all numeric budgets.
- **Recommendation:** Approve the ADR-derived thresholds and the separate 50 ms authority-monitor budget as distinct measurements. Require reporting of each distribution and the end-to-end distribution without inventing a combined pass/fail threshold. Option (b) hides which segment regressed; option (c) leaves migration untestable.
- **Risks and trade-offs:** Budgets are not security controls, but missed cancellation/shutdown deadlines can leave work running after Owner stop and must fail closed. DocumentChunker-specific budgets remain deferred to `RUST-OD-13`.
- **Consequences of non-approval:** No measurable acceptance. Any future migration-benefit claim would be subjective.
- **Earliest affected gate:** **A**.

### 3.11 RUST-OD-11 — Native shutdown failure semantics

- **Exact question:** If native shutdown cannot prove terminal operations, joined workers, and safe release within 4.5 seconds, will the Owner approve the proposed `Faulted` lifecycle path that suppresses clean-stopped claims and retains unresolved handles, the DLL, security, and logger until process exit?
- **Why it matters:** Mission 12 verified the underlying defect is real: `AppLifecycleCoordinator` creates a 5-second `CancellationTokenSource` but directly awaits the hook, so a non-cooperative hook can block teardown indefinitely — and the current catch-and-stop behavior can still transition to `Stopped`, falsely claiming clean shutdown after unresolved native work. The §6.7 proposal (transition to `Faulted`, skip remaining hooks by default, retain security/logger, never forcibly free) is the honest failure path.
- **Alternatives:** (a) `Faulted` plus resource/security/logger retention (recommended). (b) Keep current catch-and-stop behavior. (c) Forcibly destroy/unload after timeout.
- **Recommendation:** Approve the §6.7 proposal, including the required coordinator/host changes and acceptance tests. Option (b) can falsely report clean shutdown. Option (c) risks use-after-free, deadlock, or process crash and is not recommended.
- **Risks and trade-offs:** The recommended path may keep resources alive until process exit. It does not roll back external effects — but Phase 1 has none (echo-only), so this is acceptable for Phase 1 and must be revisited before any consequential workload.
- **Consequences of non-approval:** The lifecycle failure path remains undefined. The native hook cannot be implemented safely, because its failure behavior would be unspecified.
- **Earliest affected gate:** **A**.

### 3.12 RUST-OD-12 — Phase 1 acceptance and release requirements

- **Exact question:** Will the Owner approve the Phase 1 evidence matrix in design-pack §12 now, while deferring production-release requirements and concrete crash-supervision evidence to Gate C?
- **Why it matters:** A measurable matrix prevents documentation completeness from being mistaken for runtime/security validation. The pack's §12.3 requires compiled evidence (Release DLL tests, PE tables, loader negatives, 100,000-cycle handle stress, canary-secret scans, clean-VM smoke) — none of which can exist before authorized implementation.
- **Alternatives:** (a) Approve Phase 1 evidence now, release evidence later (recommended). (b) Require all release evidence before design approval. (c) Approve no measurable acceptance matrix.
- **Recommendation:** Approve the Phase 1 design/implementation evidence matrix at Gate A. Require a separate release gate for signing operations, clean-VM evidence, SBOM/provenance, crash supervision, and final security/Owner acceptance. Option (b) blocks foundation design on artifacts that cannot exist yet; option (c) makes completion subjective.
- **Risks and trade-offs:** The matrix is demanding (12 evidence groups). That is intentional — it is the mechanism that keeps "design complete" distinct from "implementation accepted."
- **Consequences of non-approval:** No acceptance criteria. Phase 1 completion would be judged by assertion rather than evidence.
- **Earliest affected gate:** **A** (Phase 1 evidence); **C** (release).

### 3.13 RUST-OD-14 — Scoped D2-10 native-diagnostics policy

- **Exact question:** Will the Owner approve the Phase 1 native-diagnostics subset in design-pack §7.4.1 while leaving broader D2-10 vault/state-file policy unresolved?
- **Why it matters:** `D2-10` (secret-shaped material in state files and diagnostics) is `UNRESOLVED` in the authoritative M2 register. Mission 12 verified the register entry: pattern redaction cannot reliably recognize opaque DPAPI/AES-GCM bytes, so structural exclusion (fixed fields only, no free text, no native error text, no payload/vault/secret/path/provider/panic data) is the correct primary boundary. The scoped proposal unblocks Phase 1 diagnostics design without pretending to resolve vault/state-file policy.
- **Alternatives:** (a) Scoped approval now (recommended). (b) Wait for full D2-10 resolution. (c) Rely on pattern redaction only.
- **Recommendation:** Approve the scoped structural policy: fixed fields only, no free text, no native error text, no payload/vault/secret/path/provider/panic data, C# redaction as secondary defense, and canary evidence. Option (b) unnecessarily blocks a foundation that has no vault/state-file write path. Option (c) is weak and is not recommended.
- **Risks and trade-offs:** The broader D2-10 questions — vault-byte ACL hardening, key fingerprints in diagnostics, opaque-material handling in every state file, diagnostic mode/retention/dump policy — remain open and are governed by the M2 register. The scoped approval must not be misread as resolving them.
- **Consequences of non-approval:** No native diagnostics design. Phase 1 cannot define its observability contract.
- **Earliest affected gate:** **A** (native subset); **C** (broader policy when vault/state capabilities ship).

---

## 4. Reviewer appointment requirements

Mission 12 establishes requirements only. **No reviewer is appointed by this review.** Appointments require an explicit Owner record (name/role, scope, date, outcome).

### 4.1 Engineering reviewer (RUST-OD-08)

**Responsibilities:**

- Review the corrected ABI (pack §3): header/layouts, 96-byte `AeronOperationStart`, 16-export inventory, status/error contract, deterministic failure outputs, version handshake, and shutdown ordering.
- Review handle encoding, ownership graph, destruction ordering, and the `SafeHandle` `DangerousAddRef`/`DangerousRelease` strategy (§§3.7, 3.14).
- Review the loader sequence, manifest/hash/signature policy, and dependent-DLL handling (§5).
- Review lifecycle/cancellation/shutdown budgets and the §6.7 failure proposal (§6).
- Review the CI/architecture-test plan, project graph, and native copy ordering (§8).
- Review the toolchain/CRT/packaging design (§4) and the performance-budget method (§9.5).
- Verify the F-01–F-12 disposition table (pack §12.1.1) against the design text.

**Qualifications:**

- Demonstrated Rust FFI experience: `repr(C)` layouts, `unsafe` boundary review, panic containment, `cdylib` export control.
- Windows-native experience: MSVC toolchain, PE imports/exports, DLL search order, Authenticode.
- .NET interop experience: source-generated `LibraryImport`, `SafeHandle` lifetime, `NativeLibrary` resolvers.
- CI/release-engineering experience sufficient to judge the §8 plan and the 12-project/six-TRX gate changes.
- No authorship of the design pack or the hybrid ADR corrections under review.

**Record required:** named reviewer, review scope covering F-01–F-12, signed/dated review record, and no unresolved critical/high engineering finding.

### 4.2 Independent security reviewer (RUST-OD-09)

**Responsibilities:**

- Review the in-process trust boundary: confirm the DLL is treated as trusted first-party code, not an OS sandbox, and that untrusted agents/plugins/model-generated native code are prohibited from loading.
- Review the loader trust sequence, manifest/catalog trust anchor, Authenticode policy, and fail-closed behavior (§5).
- Review the scoped D2-10 diagnostics policy (§7.4.1) and canary-test plan; confirm broader D2-10 remains open.
- Review dependency policy, supply-chain posture, crash behavior, and the Gate-C supervision requirement (§§4, 7, 8.7).
- Review the §6.7 lifecycle failure semantics for fail-closed correctness.
- Provide a second sign-off on implementation/release evidence at Gate C.

**Qualifications:**

- Demonstrated native-security review experience: threat modeling for in-process native components, DLL substitution/search-hijack analysis, supply-chain review.
- Familiarity with the M2 authority model (C-01–C-12, G1–G4, L0–L3) and the fail-closed defaults in the M2 register.
- Independence from the design author and from the engineering reviewer (separate person or, at minimum, separately recorded review with distinct accountability).

**Record required:** named reviewer, threat-model and loader review, diagnostics/D2-10 scoped review, dependency and crash-recovery review, signed/dated record, and no unresolved critical/high security finding. Final sign-off at Gate C covers implementation/release evidence.

### 4.3 Independence and conflict rules

- Neither reviewer may be the author of the artifacts under review.
- The security reviewer must be independent of the engineering reviewer; a single combined review does not satisfy both appointments.
- Reviewer findings must be recorded with severity; critical/high findings block Gate-A approval until resolved or explicitly accepted by the Owner in a dated record.
- Reviewer sign-off does not authorize implementation. Implementation requires the separate Gate-B authorization under `RUST-OD-01`.

---

## 5. Gate-A readiness matrix

Statuses: `COMPLETE` (design + evidence done) · `PROPOSED` (design documented, not approved) · `AWAITING OWNER` (next step is an Owner decision/appointment) · `BLOCKED` (cannot proceed until named dependencies resolve) · `DEFERRED` (later gate). A documented proposal is not an approved decision.

| # | Area | Status | Basis and next step |
|---|---|---|---|
| 1 | ABI architecture | `PROPOSED` | 16-export design frozen in pack §3 (header, layouts, status contract, failure outputs). Needs `RUST-OD-03` approval + engineering/security review + compiled conformance evidence. |
| 2 | Operation dispatch | `PROPOSED` | `operation_kind` / `operation_schema_version`, echo-only Phase 1, unknown-kind/schema refusal (§§3.8–3.9). Needs `RUST-OD-03`. DocumentChunker excluded. |
| 3 | Native handle lifetime | `PROPOSED` | Numeric generation-checked handles, ownership graph, destroy ordering, `SafeHandle` strategy (§§3.7, 3.14). Needs `RUST-OD-03` + review. |
| 4 | Lifecycle failure semantics | `AWAITING OWNER` | §6.7 `Faulted`/retention proposal documented; defect verified (cooperative timeout). Needs `RUST-OD-11`. |
| 5 | Diagnostics policy | `AWAITING OWNER` | Scoped D2-10 subset (§7.4.1) documented. Needs `RUST-OD-14`. Broader D2-10 remains `UNRESOLVED` in the M2 register. |
| 6 | Loader verification | `PROPOSED` | Full-path loader, manifest/hash/signature, preflight, closure checks (§5). Needs `RUST-OD-03`/`05`/`06` + security review. |
| 7 | Toolchain | `AWAITING OWNER` | Pin proposed (Rust 1.100.1, VS2022 17.14, MSVC 14.44.35211, SDK 10.0.26100.0). Needs `RUST-OD-04`; runner verification `BLOCKED` until image/recipe identified. |
| 8 | Signing and trust | `AWAITING OWNER` | Signed catalog/manifest + Authenticode policy proposed. Needs `RUST-OD-06`; no publisher/custody record exists. |
| 9 | Supply-chain security | `AWAITING OWNER` | Policy shape proposed (§8.7). Needs `RUST-OD-07`; tool versions, SBOM schema, retention all unselected. |
| 10 | Performance budgets | `AWAITING OWNER` | §9.5 budget set proposed (incl. distinct 20 ms / 50 ms intervals). Needs `RUST-OD-10`; no baselines measured. |
| 11 | CI architecture | `PROPOSED` | Additive 12-project/six-TRX plan (§8) verified against current gates. Implementation `BLOCKED` until authorized. |
| 12 | BLUEPRINT reconciliation | `AWAITING OWNER` | Conflict verified (file unchanged, no Rust mention). Needs `RUST-OD-02` + separately authorized diff before implementation. |
| 13 | Engineering review | `AWAITING OWNER` | No reviewer named. Needs `RUST-OD-08` appointment + review record. |
| 14 | Independent security review | `AWAITING OWNER` | No reviewer named. Needs `RUST-OD-09` appointment + review record; final sign-off at Gate C. |

**No area is `COMPLETE`.** No area is `DEFERRED` within the Gate-A scope (deferred items `RUST-OD-13` DocumentChunker parity and `RUST-OD-15` D2-11 memory/persistence are outside Gate-A and listed in §6).

---

## 6. Remaining governance blockers

1. **All 13 Gate-A decisions unresolved.** `RUST-OD-01`–`RUST-OD-12` and `RUST-OD-14` are `UNRESOLVED` / `AWAITING OWNER DECISION`. Gate-A design approval cannot be granted.
2. **No reviewers appointed.** `RUST-OD-08` and `RUST-OD-09` block Gate-A approval and Gate-C release.
3. **No implementation authorization.** Rust Phase 1 implementation is unauthorized (see §7). The recorded M2 BUILD authorization does not extend to Rust.
4. **BLUEPRINT reconciliation not applied.** `RUST-OD-02` blocks implementation; the file is unchanged.
5. **Lifecycle failure semantics unapproved.** `RUST-OD-11` blocks the native hook design; the current cooperative-timeout behavior is verified as insufficient for unresolved native shutdown.
6. **Scoped D2-10 policy unapproved; broader D2-10 unresolved.** `RUST-OD-14` blocks the diagnostics design; `D2-10` in the M2 register remains `UNRESOLVED` for vault/state-file policy.
7. **Toolchain runner unverified.** `RUST-OD-04` provisional selection is unapproved; the exact runner image and Build Tools recipe are unknown.
8. **Signing/trust and supply-chain policies unapproved.** `RUST-OD-06` and `RUST-OD-07` block release trust and dependency introduction.
9. **Performance budgets unapproved.** `RUST-OD-10` blocks measurable acceptance.
10. **Acceptance matrix unapproved.** `RUST-OD-12` blocks Phase 1 completion criteria.
11. **D2-11 / memory / real-document processing deferred.** `RUST-OD-15` and `RUST-OD-13` remain deferred; memory stays `Disabled`, no file-backed mode exists, and DocumentChunker parity semantics (UTF-16 surrogate splitting) are unresolved. No production memory or real-document capability may be enabled.
12. **Branch-placement reconciliation required.** This report was created on the session branch (`arena/fc38e490-aeron-core` at `b6101fe`), which does not contain the Mission 11 artifacts on `main` (`174a729`). The Owner must reconcile placement before this report is treated as an authoritative record (see §8).
13. **No compiled evidence exists.** No `dotnet`, `rustc`, `cargo`, MSVC, or `dumpbin` evidence was available or claimed. All ABI/loader/lifecycle claims remain design-level.

---

## 7. Implementation authorization status

**Rust Core Phase 1 implementation is NOT AUTHORIZED.**

Evidence:

- The hybrid ADR status is `CONFIRMED — Owner-selected target architecture` / `PROPOSED — corrected engineering contract` / `NOT IMPLEMENTED` / `PHASE 1 DESIGN CORRECTIONS DOCUMENTED — IMPLEMENTATION NOT AUTHORIZED`, and states: "Implementation authority: **Not granted by this ADR.**"
- The design pack verdict (§1.2, §14.7) is: "Phase 1 implementation is not authorized and is not yet implementation-ready" / "GATE-A CORRECTIONS DOCUMENTED; OWNER DECISIONS AND RE-REVIEW REQUIRED; PHASE 1 IMPLEMENTATION NOT AUTHORIZED."
- The Owner decision brief (§7) states: "Mission 11 remains design-only. No Rust/C# implementation, project, test, workflow, runtime behavior, memory/persistence capability, Owner authentication, tool activation, commit, push, or PR is authorized by this document."
- No authorization record for Rust Phase 1 was found in any governance document. The only recorded build authorization is the M2 (C# security kernel) authorization, which the Owner Decision Pack and Mission 10 audit explicitly state is implementation authority for the recorded M2 build only — not M2 acceptance and not resolution of any open D2 entry. It does not extend to Rust.
- No Rust implementation artifacts exist: no `.rs`, `Cargo.toml`, `Cargo.lock`, `rust-toolchain.toml`, or interop project on either history line.

**Prerequisites before implementation authorization (Gate B):**

1. Gate-A decisions recorded (`RUST-OD-01` scope at minimum; all Gate-A items in §5 resolved or explicitly waived by the Owner in a dated record).
2. Engineering and security reviewers named and design review completed with no unresolved critical/high findings (`RUST-OD-08`, `RUST-OD-09`).
3. `BLUEPRINT.md` reconciliation separately approved and applied (`RUST-OD-02`).
4. Lifecycle failure semantics approved (`RUST-OD-11`) and scoped D2-10 policy approved (`RUST-OD-14`).
5. Toolchain pin verified on the approved runner image (`RUST-OD-04`).
6. Signing/trust and supply-chain policies approved (`RUST-OD-06`, `RUST-OD-07`).
7. Performance budgets approved (`RUST-OD-10`) and acceptance matrix approved (`RUST-OD-12`).
8. A separate, explicit, dated implementation authorization issued by the Owner. Completed documentation must not be interpreted as implementation approval.

---

## 8. Recommended next actions

In order. None of these is authorized by this review; each requires the Owner action noted.

1. **Reconcile branch placement (Owner / platform).** Decide the authoritative history line for Mission 12 records. This report was created on `arena/fc38e490-aeron-core` (`b6101fe`) per instructions, but the Mission 11 artifacts it reviews live on `main` (`174a729`). Before this report is cited as a governance record, it must be placed on the authoritative line (e.g., via a reviewed PR to `main`) or the Owner must record why the session line is authoritative. Do not treat the session branch and `main` as interchangeable.
2. **Hold the Owner decision session for `RUST-OD-01`–`RUST-OD-12` and `RUST-OD-14`.** Use the brief (§3) as the question set and this review (§3) as the technical analysis. Record each decision in the brief's §6 template (option, date, record reference, gate released, conditions). Silence is not approval.
3. **Appoint the engineering and independent security reviewers** (`RUST-OD-08`, `RUST-OD-09`) per §4, and record their review scopes before Gate-A approval.
4. **Complete independent design review** of the corrected pack (ABI, loader, lifecycle, CI, toolchain) and record findings with severity. Resolve or explicitly accept all critical/high findings.
5. **Grant or withhold Gate-A design approval** in a dated record. If granted, record which `RUST-OD` items it releases and which Gate-B/C conditions remain.
6. **Apply the BLUEPRINT reconciliation** (`RUST-OD-02`) as a separately authorized, minimal diff before any implementation work.
7. **Verify the toolchain on the approved runner** (`RUST-OD-04`): record runner image identity, `rustc`/Cargo versions, MSVC 14.44.35211, and SDK 10.0.26100.0 installation evidence. If the runner cannot provide the exact toolset, return to the Owner — do not silently substitute.
8. **Issue a separate Gate-B implementation authorization** only after items 2–7 are evidenced. Until then, no Rust workspace, interop project, source, test, workflow, or runtime change is permitted.
9. **Keep deferred items deferred.** `RUST-OD-13` (DocumentChunker parity) and `RUST-OD-15` (D2-11 memory/persistence) must not be pulled into Phase 1. Memory remains `Disabled`; real-document processing remains prohibited.

---

## 9. Validation evidence

### 9.1 Commands executed (read-only, except the single authorized write)

- `git branch --show-current`, `git rev-parse HEAD`, `git status --porcelain`, `git log --oneline`, `git for-each-ref` — session branch/HEAD/status.
- `git ls-tree -r --name-only` (session HEAD and `main`), `git ls-files`, `git diff --stat`, `git show <ref>:<path>` — tree comparison and artifact extraction to `/tmp/m12/` (outside the repository).
- `git grep` on `main` for `RUST-OD`, implementation authorization, reviewer appointments, and Rust mentions in `BLUEPRINT.md` / `DECISION_LEDGER.md` / Owner Decision Pack.
- `sha256sum` recomputation of the four pack-cited inputs (all match; see §2.4).
- Direct reads of `DECISION_LEDGER.md`, `CONSTRAINTS.md`, `OWNER-DECISION-REQUIRED.md`, `ArchitectureTests.cs`, `ci-windows.yml`, and `AppLifecycleCoordinator.cs` in the session tree.
- `git ls-remote origin` — confirmed `origin/main` = `174a729` and the Mission 11 branch tip `bb30800a` on `origin`.
- `write_file` for this report (the sole authorized write). No stage, commit, push, or PR was performed.

### 9.2 Files inspected

- `docs/architecture/AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md` (589 lines, complete)
- `docs/architecture/AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md` (2,057 lines, complete)
- `docs/architecture/ADR-RUST-CORE-HYBRID.md` (1,218 lines; header, §2.5, §17.3, §19, and targeted searches)
- `docs/architecture/ADR-RUST-CORE-TECHNICAL-REVIEW.md` (731 lines; header, §1, verdict)
- `docs/specifications/M2/M2-DECISION-REGISTER.md` (429 lines, complete)
- `docs/architecture/BLUEPRINT.md` (63 lines, complete, both history lines)
- `docs/governance/DECISION_LEDGER.md`, `CONSTRAINTS.md`, `docs/specifications/M2/OWNER-DECISION-REQUIRED.md` (complete)
- `tests/Aeron.Architecture.Tests/ArchitectureTests.cs`, `.github/workflows/ci-windows.yml`, `src/Aeron.Core/AppLifecycleCoordinator.cs` (targeted sections)

### 9.3 Limitations (honest)

- The local clone is shallow (2 commits). The Mission 11 base HEAD `ab51800…` could not be verified locally. No fetch was performed per Mission 12 constraints.
- No compiled evidence was available or claimed (`dotnet`, `rustc`, `cargo`, MSVC, `dumpbin` not run). All ABI/loader/lifecycle assessments are design-level.
- The hybrid ADR and technical review were read in targeted sections, not line-by-line in full; all load-bearing claims (status, verdict, §2.5, §17.3, §19) were verified directly.
- Mission 12 verified the absence of approval/authorization records by searching `main`; it cannot prove a negative beyond the repository contents. If an Owner decision was recorded outside the repository, it must be entered into the repository to be authoritative.

### 9.4 Preservation statement

All existing files were preserved. No Mission 11 document, source file, project, test, workflow, ADR, BLUEPRINT, or decision register was modified. The only repository write is this report: `docs/architecture/AERON_MISSION_12_OWNER_DECISION_REVIEW.md` (untracked, uncommitted, per instructions).

---

## Appendix — Source map

| Mission 12 claim | Primary source |
|---|---|
| 16-export ABI, 96-byte `AeronOperationStart`, deterministic failure outputs | Pack §§3.2–3.8.1 |
| `SafeHandle` `DangerousAddRef` strategy | Pack §3.14 |
| Toolchain pin (Rust 1.100.1, VS2022 17.14, MSVC 14.44.35211, SDK 10.0.26100.0) | Pack §4.1 |
| Static CRT, one-DLL target, PE/clean-VM evidence | Pack §§4.3–4.8 |
| Loader sequence, manifest/hash/signature, closure checks | Pack §5 |
| 4.5 s hook, 3 s grace, 2 s cancellation, §6.7 `Faulted` proposal | Pack §§6.5–6.7 |
| Scoped D2-10 diagnostics policy (§7.4.1) | Pack §7.4.1 |
| 12-project / six-TRX CI plan | Pack §8 |
| §9.5 budget set (20 ms / 50 ms intervals) | Pack §9.5 |
| `RUST-OD` register (all unresolved) | Pack §10; Brief §§2–3, §6 |
| Acceptance evidence matrix | Pack §12 |
| Hybrid target direction; implementation not authorized | Hybrid ADR header, §§1, 17.3, 19 |
| Independent review verdict `APPROVED WITH REQUIRED CORRECTIONS` | Technical Review header, §1 |
| `D2-10` / `D2-11` unresolved; fail-closed defaults | M2 Decision Register (D2-10, D2-11) |
| C-01–C-12, G1–G4, L0–L3 binding | `CONSTRAINTS.md` |
| M2 BUILD authorization ≠ M2 acceptance; no Rust extension | Owner Decision Pack; Mission 10 audit |

---

**Mission 12 completion statement:** Repository integrity verified (§2). Owner decisions analyzed (§3). Reviewer requirements established (§4). Gate-A readiness documented (§5). Remaining blockers identified (§6). Implementation authorization verified as **not authorized** (§7). This report created and validated (§9). **Mission 12 stops here. Mission 13 is not begun. Awaiting explicit Owner instructions.**
