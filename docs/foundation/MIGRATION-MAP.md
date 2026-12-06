# AERON — Sir Thaddeus Migration Map

> Copyright (c) 2026 Avenox Studio. All Rights Reserved.

- **Status:** `PROPOSED` — every row below is a recommendation and no row authorizes implementation for its milestone. **Updated 2026-12-05 (R0):** the Phase 1 memory port (A3, A5-partial, A8) has since landed as an adapted, production-disabled prototype; see §1 for the current state and the landed markers in §3.
- **Upstream:** `raydeStar/sir-thaddeus` @ `845b50c9b450d77cf7d634dd90bc72bee37844b5` (Apache-2.0)
- **AERON baseline:** this table was written against `main` @ `33bbd6a96a074dadf0ee7f96a45412a83745c4eb`. The port landed on the development line and is now carried by the R0 integration branch `arena/r0-integration` (head `f8d0b9c`).
- **Basis:** [`SIR-THADDEUS-ADOPTION-AUDIT.md`](SIR-THADDEUS-ADOPTION-AUDIT.md)

## 1. Current state of this branch

> **Updated 2026-12-05 (R0).** This section originally described the audit-only branch
> that added the foundation documents, before the memory port existed. It is corrected
> here to the actual current state.

| Item | State |
|---|---|
| Upstream source imported | **The Sir Thaddeus memory store**, adapted. 13 files under `src/Aeron.Infrastructure/Memory/` carry the upstream attribution header (`raydeStar/sir-thaddeus` @ `845b50c`, Apache-2.0); the licence is bundled at `src/Aeron.Infrastructure/Memory/LICENSE-SIR-THADDEUS-APACHE-2.0.txt` and recorded in `THIRD_PARTY_NOTICES.md` |
| AERON source changed | **16 new production files** under `src/Aeron.Infrastructure/Memory/` (13 adapted from upstream, 3 AERON-owned), **7 new test files** under `tests/`, plus `src/Aeron.Core/AppLifecycleCoordinator.cs` (+61 lines, optional startup steps) and `src/Aeron.Core/FoundationHost.cs` (memory wiring) |
| Files added (documents) | `docs/foundation/SIR-THADDEUS-ADOPTION-AUDIT.md`, `MIGRATION-MAP.md`, `ADR-FOUND-001-PROPOSED.md`, `AERON-FOUNDATION-ROADMAP.md`, `ARCHITECTURE-INTEGRATION-PLAN.md`, `REPLACEMENT-AND-MIGRATION-PLAN.md`, `COMPLETE-COMPONENT-ADOPTION-MATRIX.md`, `MULTI-REPOSITORY-RESEARCH.md`, `REPOSITORY-COMPARISON-MATRIX.md`, `SECURITY-AND-LICENSING-REVIEW.md`, `PHASE-1.1-MEMORY-REMEDIATION.md`, `D2-10-DATA-PROTECTION-PROPOSAL.md`, `D2-10-SPIKE-REPORT.md`, `D2-10-SPIKE-COMPARISON-AND-MAINTENANCE.md`, `THIRD_PARTY_NOTICES.md` |
| Files modified | `README.md`, `src/Aeron.Core/AppLifecycleCoordinator.cs`, `src/Aeron.Core/FoundationHost.cs`, `.github/workflows/d2-10-spike-windows.yml` |
| Files removed | None |
| Production status of the port | **Disabled.** `MemoryStorageMode` has only `Disabled` (default) and `EphemeralInMemory`; there is no file-backed mode, because `D2-10` is unresolved and `D2-11` is open. The port is isolated from the security kernel and the contracts assembly by architecture test |

## 2. Reused — adopt with attribution (`PROPOSED`)

Nothing qualifies for **direct** reuse. The upstream memory code was **adapted** (section 3), not copied verbatim, so it is recorded under A3/A5/A8 below rather than here. Every other current candidate is either excluded or tied to a deferred milestone. Reuse becomes available only after an Owner decision.

## 3. Adapted — port and change to fit AERON (`PROPOSED`, all deferred)

| # | Upstream source | AERON target | Milestone | Gate before work starts |
|---|---|---|---|---|
| A1 | `packages/llm-client` — OpenAI-compatible request/response shapes, `LlmClientFactory` | `Aeron.Gateway` (remote-only OmniRoute `CLIENT_API`) | M3 | Exact OmniRoute `CLIENT_API` endpoint, ₹0 provider/model allowlist, G2 disclosure baseline (all `UNRESOLVED`); new project needs an architecture-test change |
| A2 | `packages/llm-client` — `OpenAiEmbeddingClient` | `Aeron.Memory` embedding path | M5 | Pre-M5 FTS5-only vs hybrid decision; G2 for memory content sent remotely |
| A3 | `packages/memory-sqlite` — schema and FTS5 query patterns | **LANDED (Phase 1, adapted):** `src/Aeron.Infrastructure/Memory/Sqlite/` (`SchemaInitializer.cs`, `SqliteMemoryStore.cs`) — SQLite WAL, FTS5 external-content index with live-row triggers. Target project is `Aeron.Infrastructure`, **not** `Aeron.Memory` | M5 | `U-7` design; Memory reconciliation decision; retention policy. **Still open:** Owner inspect/edit/forget UI; retention policy; production persistence (D2-10/D2-11) |
| A4 | `packages/wiki` — Markdown page model, revisions, search | `Aeron.Memory` / wiki surface | M5+ | As A3, plus G4 for AI edits |
| A5 | `packages/document-reader` — PDF / DOCX / XLSX / CSV / Markdown extraction | **PARTIALLY LANDED (Phase 1, adapted):** `src/Aeron.Infrastructure/Memory/Documents/DocumentIngestion.cs` supports `.txt`, `.md`, `.markdown`, `.csv` (AERON-owned) and `.rtf` (upstream control-word stripping, adapted). **Not landed:** PDF / DOCX / XLSX readers — deliberately excluded | M5 | G2 for file content; **SmartReader licence check**; PdfPig and OpenXML are permissive |
| A6 | `packages/web-search`, `packages/mcp-tools-core` — HTML parsing helpers (AngleSharp, HtmlAgilityPack) | Read-only tool parsing | M7 | G1 approved provider; both parsers are MIT |
| A7 | `packages/mcp-shared`, `packages/mcp-tools-core` — MCP tool-definition patterns (ModelContextProtocol 1.3.0) | `Aeron.Execution` MCP adapter | M7 | **MCP SDK licence check for the pinned version**; each tool routed through `ActionDispatcher` |
| A8 | `packages/memory` — `RelevanceGate`, `MemoryRetriever`, scoring | **LANDED (Phase 1, adapted):** `src/Aeron.Infrastructure/Memory/` (`MemoryRetriever.cs`, `RelevanceGate.cs`, `Scoring.cs`, `Thresholds.cs`, `IntentClassifier.cs`) | M5 | Design review against U-7 and token budgeting. **Still open:** token budgeting, model-facing context assembly |
| A9 | `packages/personality-engine` — bounded personality model | `Aeron.Agents` persona constraints | M6 | Pre-M6 roster and personality-bounds decision |
| A10 | `packages/agent` — pipeline steps as design reference only | `Aeron.Agents` | M6 | Must be AERON-native (C-07); reference only, no code copied |
| A11 | `packages/config` — layered config shape | `SecureConfigStore` extension | M3 | Must keep C-12 (no inline credentials) and `ConfigPolicyValidator` |
| A12 | `packages/logging` — Serilog sink configuration | Behind `RedactingLogger` | Later | Redaction must remain unconditional and first in the pipeline |
| A13 | `src/Thaddeus.Runtime/Routines` — `Cronos` cron scheduling | `U-4` adaptive scheduler | M7 | Pre-M7 operational parameters; L2 approval for persistent schedule changes |

## 4. Replaced — AERON component supersedes the upstream component

| # | Upstream component | AERON replacement (already in `main`) | Reason |
|---|---|---|---|
| R1 | Photino shell + React workspace (`src/Thaddeus.Shell`, `web/`) | WPF `Aeron.Desktop` shell, `FoundationDark.xaml` theme, MVVM | C-02, ADR-TECH-001 |
| R2 | Kestrel loopback runtime, bearer-token API, WebSocket, IPC (`src/Thaddeus.Runtime/Program.cs`, `Hosting`, `Ipc`, `Ws`) | In-process `Aeron.Core` composition (`FoundationHost`, `SecurityComposition`) | C-02; zero localhost server; Desktop bans on HttpListener/TcpListener |
| R3 | `PermissionBroker` and `EnforcingToolRunner` | `SecurityPolicyEvaluator`, `ApprovalEngine`, `ActionDispatcher`, `PreemptionState` | C-10, C-11; ADR-AUTH-002/003; default-deny |
| R4 | `JsonLineAuditLogger` + regex `AuditSensitiveDataScrubber` | `DurableAuditLedger` (hash chain, truncation detection) | AERON audit requirement |
| R5 | `Settings` JSON store (`JsonFileSettingsStore`, `SirThaddeus.Settings.template.json`) | `SecureConfigStore` + `ConfigPolicyValidator` | C-12 |
| R6 | `RedactingLogger`-equivalent logging | AERON `RedactingLogger` (`Aeron.Infrastructure`) | C-12 unconditional redaction |
| R7 | Tray, single-instance, close-to-tray | `Win32SystemTrayService`, `SingleInstanceManager` (M1 complete) | ADR-TECH-001 D-M1-03 |
| R8 | Event bus and state machine (`Events`, `State`) | `CoreEventBus`, `AppLifecycleCoordinator` | Existing tested lifecycle |
| R9 | Stop / parent-watcher lifecycle | AERON `AppLifecycleCoordinator` and root cancellation | Existing tested lifecycle |
| R10 | Local inference clients (`LmStudioClient`, `CodexCliLlmClient`) | Remote-only OmniRoute gateway (A1) | C-03, C-04, C-06 |
| R11 | Local voice (Piper `.onnx`, Whisper.cpp GGML, KokoroSharp ONNX) | Approved ₹0 remote STT/TTS (pre-M8 decision) | C-04; no model-weight download |
| R12 | Managed SearXNG localhost search | Owner-approved remote search provider (decision required) | C-02, AGPL exclusion |
| R13 | Playwright browser automation | Deferred G-gated M7 tool (if approved) | G4/L2 |

## 5. Deferred — possible later, blocked by a decision or milestone

| # | Item | Blocked by |
|---|---|---|
| D1 | Contextual memory (`U-7`) | Memory reconciliation decision; M2 Owner authority; pre-M5 retrieval decision |
| D2 | Multi-agent engine and personalities (`U-6`) | Pre-M6 specialist roster; C-07 interpretation |
| D3 | Compiled v1 tool catalog (`U-1`, `U-3`, `U-4`, `U-5`) | Pre-M7 catalog; M2 dispatch path; M5 memory |
| D4 | Voice interaction, push-to-talk, wake word, Indian-accent voice | Pre-M8 approved ₹0 STT/TTS pipeline |
| D5 | Command Centre and avatars | M9/M10; pre-M10 avatar workflow |
| D6 | Owner MFA, recovery, vault storage | D2-01 T1/T2, D2-02, D2-05, D2-06 (all open; not changed here) |
| D7 | OmniRoute `CLIENT_API` gateway | Pre-M3 endpoint and ₹0 allowlist |
| D8 | Windows installer and publish | M11 |

## 6. Excluded — not carried into AERON

| # | Item | Reason |
|---|---|---|
| X1 | Entire upstream repository as a fork or subtree | Would replace AERON's kernel and history; conflicts with architecture tests |
| X2 | `web/` React workspace and npm dependencies | C-02 |
| X3 | `apps/searxng` bundle (AGPL-3.0-or-later) | Copyleft network-use obligations; localhost service |
| X4 | Benchmark and harness suites (`tools/`, `DirectEval`, `SirThaddeus.Harness`) | Product/research separation; AERON governance |
| X5 | Bundled model-download code (KokoroSharp auto-download) | C-04 |
| X6 | `CodexCliLlmClient` external-process provider | C-03, C-05; not an approved gateway |
| X7 | Upstream CI workflows (`ci-pr`, `ci-nightly`, `ci-promote`, `ci-release`, `ci-sbom`) | AERON's `ci-windows.yml` is stricter for this repo |
| X8 | Upstream `.agent/`, `.cursor/`, `.githooks/` tooling | Not AERON governance; not reviewed for reuse |

## 7. Forward sequence (`PROPOSED`)

1. **This branch:** audit, provenance, proposed ADR. Docs only.
2. **Owner decision:** approve or revise [`ADR-FOUND-001-PROPOSED.md`](ADR-FOUND-001-PROPOSED.md), especially the selective-adoption scope and the C-07 interpretation.
3. **M3 gateway** (A1, A11, R10): needs the pre-M3 OmniRoute and allowlist decisions. Adds `Aeron.Gateway`, which needs an architecture-test change.
4. **M5 memory and documents** (A2–A5, A8): needs the U-7 design, the retrieval decision, and the SmartReader licence check.
5. **M7 tools and scheduling** (A6, A7, A13): needs the MCP SDK licence check and compiled tool catalog approval.
6. **M8 voice** (D4): needs an approved remote STT/TTS provider. No upstream voice code is adopted.
7. **M9 Command Centre** (D5): AERON-native WPF. The upstream React UI is not reused.

Every step produces its own pull request, runs the full AERON CI gate, and leaves `main` unmodified until the Project Owner approves a merge.
