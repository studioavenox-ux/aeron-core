# AERON — Master Governance & Decision Ledger

> Copyright (c) 2026 Avenox Studio. All Rights Reserved.

Status vocabulary used strictly across all AERON records:
- **`VERIFIED`:** Directly verified from repository files, automated checks, or inspected non-secret environment artifacts.
- **`CONFIRMED`:** Explicitly directed or approved by the Project Owner.
- **`PROPOSED`:** Recommended architecture/design awaiting milestone-specific Owner authorization.
- **`UNRESOLVED`:** Canonical specification text or technical choice not yet available/decided; **never invented**.

---

## 1. Historical Governance Decisions

| ID | Title / Scope | Status | Record |
|---|---|---|---|
| **U-1** | Controlled evolution | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-2** | Intelligent adaptive modes | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-3** | Dynamic prioritization | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-4** | Adaptive scheduling | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-5** | Adaptive notifications | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-6** | Human-like agent team, realistic avatars, controlled autonomy, intelligent team communication, adaptive personalities | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-7** | Complete contextual memory | `CONFIRMED` (principle) / `UNRESOLVED` (canonical text) | [`U-01-TO-U-07.md`](U-01-TO-U-07.md) |
| **U-8** *(Original)* | Original Decision U-8 *(strictly separate from `U-8R`)* | `UNRESOLVED` (canonical text not yet supplied) | [`U-08-ORIGINAL.md`](U-08-ORIGINAL.md) |
| **U-8R** *(Replacement)* | Replacement Decision U-8R *(strictly separate from `U-8`)* | `UNRESOLVED` (canonical text not yet supplied) | [`U-08R-REPLACEMENT.md`](U-08R-REPLACEMENT.md) |
| **ADR-AUTH-001** | Core governance & ultimate Project Owner authority (Part 1) | `CONFIRMED` (intent) / `UNRESOLVED` (verbatim clauses) | [`ADR-AUTH-001.md`](ADR-AUTH-001.md) |
| **ADR-AUTH-002** | Permission, delegation & `G1–G4` / `L0–L3` authorization boundaries (Part 2) | `CONFIRMED` (intent) / `UNRESOLVED` (verbatim clauses) | [`ADR-AUTH-002.md`](ADR-AUTH-002.md) |
| **ADR-AUTH-003** | Consequential approval, override preemption & audit governance (Part 3) | `CONFIRMED` (intent) / `UNRESOLVED` (verbatim clauses) | [`ADR-AUTH-003.md`](ADR-AUTH-003.md) |

---

## 2. Approved Milestone 1 Decisions (`CONFIRMED` — 2026-11-17 and 2026-11-19)

| ID | Decision | Status | Record |
|---|---|---|---|
| **D-M1-01** | C# 14 + .NET 10 LTS + WPF native Windows desktop executable, modular architecture, stable non-experimental WPF `ResourceDictionary` dark styling under `TreatWarningsAsErrors=true` | `CONFIRMED` | [`ADR-TECH-001-DOTNET10-WPF.md`](ADR-TECH-001-DOTNET10-WPF.md) |
| **D-M1-02** | Minimum supported OS: Windows 11 Version 25H2 (Build 26200, `x64`) or newer (distinct from `APEX` dev host: Windows 11, Intel Core i5 13th Gen, 16 GB RAM, Intel integrated graphics) | `CONFIRMED` | [`ADR-TECH-001-DOTNET10-WPF.md`](ADR-TECH-001-DOTNET10-WPF.md) |
| **D-M1-03** | Closing the main window (`X`) minimizes AERON to the system tray by default (`Window.CloseToTray = true`) | `CONFIRMED` | [`ADR-TECH-001-DOTNET10-WPF.md`](ADR-TECH-001-DOTNET10-WPF.md) |
| **D-M1-04** | Private repository policy with Proprietary — All Rights Reserved, Avenox Studio designation | `CONFIRMED` | [`LICENSE`](../../LICENSE) |
| **D-M1-05** | Explicit Milestone 1 `BUILD` authorization on branch `arena/8ed7a07b-aeron-core` submitted via reviewable PR to `main` | `CONFIRMED` | [`../milestones/M1-FOUNDATION.md`](../milestones/M1-FOUNDATION.md) |
| **D-M1-06** | Owner accepts the approximately 280 MB Working Set deviation for M1 closure only; the original M1 target of ≤120 MB is preserved; the performance target is not achieved and must not be claimed as achieved; memory profiling and optimization remain future work; this acceptance does not extend to M2 or later milestones | `CONFIRMED` | Owner approval (source; decision date 2026-11-19) |

> **D-M1-06 source:** Owner approval, decision date 2026-11-19. No signature or external record reference was supplied.

---

## 3. Deferred Decisions for Future Milestones (`UNRESOLVED`)

- **Pre-M2:** Supply canonical verbatim texts for `U-1`–`U-7`, original `U-8`, replacement `U-8R`, and `ADR-AUTH-001`–`003`.
- **Pre-M3:** Confirm exact OmniRoute `CLIENT_API` endpoint, approved ₹0 providers/models/combos for standing `G1` inference, and baseline `G2` disclosure rules.
- **Pre-M5:** Confirm SQLite FTS5-only retrieval vs. hybrid FTS5 + approved ₹0 remote embeddings via OmniRoute.
- **Pre-M6:** Confirm founding v1 specialist agent roster, delegation boundaries, and adaptive personality constraints (`U-6`).
- **Pre-M7:** Confirm compiled v1 built-in tool catalog, external connectors, and detailed `U-1`/`U-3`/`U-4`/`U-5` operational parameters.
- **Pre-M8:** Confirm approved ₹0 voice STT/TTS pipeline.
- **Pre-M10:** Confirm realistic avatar asset workflow and Intel-iGPU-targeted Virtual Headquarters rendering format.

---

## 4. Rust Core Phase 1 — Gate-A Owner Decisions (`CONFIRMED` — 2026-12-09)

Owner selections recorded in the Mission 14 Owner decision session and published by Mission 15. The identical record is maintained in [`AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md`](../architecture/AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md) §6.

**Recording a selection does not grant a gate.** Twelve of the thirteen selections are partial in scope (scope, direction, policy, targets, criteria, or semantics only); `RUST-OD-04` is deferred and open with no toolchain selected; and no engineering or security reviewer is appointed. **Gate-A design approval is not granted. Rust Core Phase 1 implementation is not authorized.**

| Decision ID | Owner option | Approval scope (what was actually approved) | Date | Gate affected | Remaining conditions and evidence | Authorization status |
|---|---|---|---|---|---|---|
| `RUST-OD-01` | **A** | Phase 1 foundation scope approved as design: 16 exports, Windows x64 C ABI, foundation echo/schema 1 only, secure loader, bounded diagnostics, lifecycle integration, CI/packaging groundwork, no production feature migration | 2026-12-09 | A (scope); B (implementation) | Implementation authorization requires a separate dated Gate-B record; named reviewers remain required pre-approval evidence under `RUST-OD-08`/`09` | **No implementation authorized** |
| `RUST-OD-02` | **A** | Narrow reconciliation approved in principle, limited to additive §1/§3 notes on future eligible Core-engine language placement; WPF, .NET 10, Windows integration, desktop lifecycle, M2 security, and existing C# components preserved | 2026-12-09 | A (review); B (application) | Exact diff requires separate Owner review before any write; `BLUEPRINT.md` remains byte-identical to its starting version | No BLUEPRINT change applied |
| `RUST-OD-03` | **A** | 16-export ABI approved as the Phase 1 design baseline: `operation_kind`/`operation_schema_version`, echo/schema 1 only, no blocking wait or error-object exports, deterministic failure outputs, symbol preflight plus CI/signed exact export table, status-plus-state shutdown polling, worker join before child destruction | 2026-12-09 | A | Engineering and security reviewer sign-off; compiled conformance evidence; 96-byte layout and exact 16-symbol PE table verification | Design baseline only; no implementation |
| `RUST-OD-04` | **D** | **No toolchain selected.** The Owner deferred the decision; no pin and no version is assumed | 2026-12-09 | A/B | Runner image identity, `rustc`/Cargo version proof, MSVC 14.44.35211 and Windows SDK 10.0.26100.0 installation evidence | Open — nothing assumed |
| `RUST-OD-05` | **A** | Static MSVC CRT (`+crt-static`), one first-party DLL, no non-system dependent DLLs, reviewed system-DLL/API-set allowlist, `panic = unwind` retained | 2026-12-09 | A (policy); B/C (evidence) | PE import/export evidence; dependency closure and manifest; clean Windows 11 x64 load without developer tools | Policy only; no packaging evidence exists |
| `RUST-OD-06` | **A** | Signed manifest/catalog of approved artifact hashes plus Authenticode verification of the interop assembly, Rust DLL, and every non-system dependency against an Owner-approved publisher; test-only trust isolated by build configuration | 2026-12-09 | A (policy); C (operations) | **Publisher and certificate custodian remain unnamed**; catalog schema, custody, rotation/revocation and update procedure; negative tests | Policy only; no signing performed |
| `RUST-OD-07` | **A** | Committed lockfile, no floating git dependencies, pinned `cargo audit`/`cargo deny`/SBOM tooling, transitive inventory, reviewed exceptions with expiry, recorded build provenance | 2026-12-09 | A (policy); B (pins); C (artifacts) | Exact tool versions, SBOM schema, retention period, and exception approver to be selected before implementation | Policy only |
| `RUST-OD-08` | **C** | Engineering reviewer appointment **criteria only**: scope covering the corrected ABI, loader, lifecycle, CI and toolchain; qualifications; independence rules; required review record | 2026-12-09 | A | **No reviewer appointed.** Named reviewer, dated review record covering F-01–F-12, and no unresolved critical/high engineering finding | No appointment exists |
| `RUST-OD-09` | **C** | Independent security reviewer appointment **criteria only**: in-process trust boundary, loader trust, scoped D2-10 diagnostics, dependency and crash posture, plus Gate-C sign-off | 2026-12-09 | A (appointment/review); C (sign-off) | **No reviewer appointed.** Named reviewer, threat-model/loader/diagnostics review, explicit acceptance that in-process Rust is not an OS sandbox | No appointment exists |
| `RUST-OD-10` | **A** | §9.5 budget set approved as targets: FFI p50 ≤1 ms / p95 ≤2 ms / p99 ≤5 ms; native-terminal→managed continuation p95 ≤20 ms; authority-change→native-cancellation p95 ≤50 ms as a distinct interval; cancellation ack ≤2 s; native grace ≤3 s; managed hook ≤4.5 s; ≥20% migration benefit gate; ≤5% memory regression | 2026-12-09 | A | **Approved targets, not verified results.** No baseline measured; hardware, method, and distribution reporting still required | No measurement exists |
| `RUST-OD-11` | **A** | `Faulted` lifecycle semantics approved as design requirements: no clean-stopped claim, remaining hooks skipped by default, unresolved handles/DLL/security/logger retained until process exit, no forced free or dynamic unload | 2026-12-09 | A | Coordinator/host changes, shutdown-hook contracts, and the nine acceptance tests require separate implementation authorization | Design only; current runtime code unchanged |
| `RUST-OD-12` | **A** | §12.3 twelve-group Phase 1 evidence matrix approved as the acceptance standard; production-release requirements deferred to Gate C | 2026-12-09 | A (matrix); C (release) | **No evidence group is completed.** All twelve require an authorized build | No evidence exists |
| `RUST-OD-14` | **A** | Scoped native-diagnostics subset approved: fixed structural fields only, no native free-text or error-message channel, structural exclusion of vault/secret/payload/private-path/provider/panic data, `RedactionFilter` secondary only, canary evidence required | 2026-12-09 | A (subset); C (broader policy) | **`D2-10` remains `UNRESOLVED`.** Vault/state-file ACL hardening and key fingerprints remain open; the M2 register is unamended | Design only; D2-10 unresolved |

> **Rust Phase 1 boundary (unchanged by this section):** `D2-10` and `D2-11` remain `UNRESOLVED` in [`M2-DECISION-REGISTER.md`](../specifications/M2/M2-DECISION-REGISTER.md); `BLUEPRINT.md` is unchanged; the Mission 11 design pack, hybrid ADR, and technical review are unchanged; `RUST-OD-13` and `RUST-OD-15` remain deferred. No implementation authorization, no reviewer appointment, and no production capability is created by recording these selections.
>
> **Source:** Owner decision session, 2026-12-09 (Season 2, Mission 14). Published by Season 2, Mission 15. Silent items are not approvals.
