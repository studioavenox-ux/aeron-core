# AERON — Season 2, Mission 01
# Repository Recovery & Comprehensive Technical Audit

> **Audit type:** Read-only. No file in the repository was modified except this document.
> **Audit date:** 2026-12-05
> **Audited branch:** `arena/68a93c3b-aeron-core` @ `ea7b46d636bc28502af1c923b4436939e2e09195` (tree `354c2f0`)
> **Audited repository:** `https://github.com/studioavenox-ux/aeron-core.git`
> **Authorisation state:** M2 spec pack is `PROPOSED`; `M2 BUILD` was authorised for the security kernel only. No implementation was started under this mission.
> **Branch-identifier discrepancy (read first):** the Mission 01 brief names `arena/e2d9942c-aeron-core` as the known workspace branch. **That branch does not exist on the remote.** Verified: `git ls-remote --heads origin` returns 13 heads and none matches `e2d9942c`. The session is bound to `arena/68a93c3b-aeron-core`, which is the branch audited here, per the session branch note and the `arena-system-message` block. All findings below are relative to `arena/68a93c3b-aeron-core` @ `ea7b46d`. Nothing in the audit depends on the stale identifier.

---

## 1. Executive summary

AERON is **not** the product described in the Season 2 brief. What exists in this repository is a **Windows application shell plus a security kernel, with a memory subsystem that is deliberately disabled in production.**

Concretely:

- **Implemented and CI-verified:** a native WPF/.NET 10 desktop shell (lifecycle, single instance, Win32 tray, isolated config, redacting logger, SQLite WAL foundation), a substantial fail-closed security kernel (identity authority, deterministic policy, HMAC-bound single-use approvals, hash-chained durable audit ledger, AES-256-GCM/DPAPI vault), and a **memory subsystem** (SQLite + FTS5 store, ingestion, retrieval, lifecycle) that is **in-memory only and off by default**.
- **Not started at all:** AI orchestration / provider abstraction / OmniRoute client, multi-agent execution, permission-controlled tool runner, voice, device integration, and any chat interface. There is **no** `HttpClient`, `Socket`, `TcpListener`, or `HttpListener` anywhere in `src/`, and no AI-provider code of any kind.
- **The single largest structural fact:** this branch and `main` have **diverged and never merged**. `main` (at `149c80f`) contains PR #9 and PR #10 — the S0.2 spike addendum and the S0.3 SQLite3MC integration prototype (49/49 passing). This branch contains the **entire memory subsystem**, the S0/S0.2 spike, and 11 foundation documents — none of which exist on `main`. Both sides modified `docs/foundation/D2-10-SPIKE-REPORT.md` and `.github/workflows/d2-10-spike-windows.yml`, so **a merge will conflict**. The S0.3 prototype on `main` had to *fetch the memory source by commit SHA* (`c8c9dc1`) precisely because `main` does not contain it.
- **Decisions, not code, are the bottleneck.** Ten register entries (`D2-01-T1`, `D2-01-T2`, `D2-02`…`D2-10`) are `UNRESOLVED`; `D2-11` (memory at rest) has been *proposed* but **not created**; 13 foundation `OD-*` decisions are open. The security kernel is composed in production with `UnapprovedOwnerFactorPolicy` and `UnapprovedVaultEncryptionPolicy`, so **no Owner session can be minted and the vault refuses to store** — every Owner-only control is unavailable by design.
- **Governance hygiene is weak in a way that is now measurable.** All 11 pull requests carry **zero reviews and zero inline comments**. `main` has **no branch protection** (`protected: false`, and the required-checks API returns 403 for this token). The repository is **public** while `D-M1-04` records a private-repository policy. All five `AT-M1-APEX` runtime rows still read `PENDING OWNER APEX RUN` on this branch, even though owner-verified results exist on unmerged PR #3.
- **Documentation has drifted from reality in ways that would mislead the next engineer.** `README.md` says "Current Milestone: Milestone 1". `AERON-FOUNDATION-ROADMAP.md` says "M1 and M2 complete … 142 tests" (actual: 223). `M2-BUILD-PROGRESS.md` cites run `45927284931` and 142 tests. `M2-ACCEPTANCE-CRITERIA.md` still marks gates 6–8 `PENDING CI` although CI has been green since 2026-12-01. `SECURITY-AND-LICENSING-REVIEW.md` says `RedactionFilter` has "3 static regexes"; it has **8**. `MIGRATION-MAP.md` says "AERON source changed: None" — no longer true.

**Overall completion assessment (no percentage is asserted):** the Windows foundation and security-kernel work are **near-complete and CI-verified but not Owner-accepted**; the memory subsystem is **implemented as a prototype and deliberately switched off in production**; everything the Season 2 brief calls "Season 2" — AI orchestration, multi-agent, tools, voice, device integration, and the cinematic chat UI — **does not exist in any form**. The repository is best described as a **finished foundation with a large, un-started product surface**, currently split across two unmerged branches.

**The single most important outstanding work** is not a feature: it is **reconciling the branch topology and the owner decision register**, because every subsequent milestone (memory-at-rest, gateway, agents, tools) depends on which tree is authoritative and on `D2-10`/`D2-11` being answered.

---

## 2. Actual repository status

### 2.1 Git topology (recovered, not assumed)

Local clone is **shallow** (2 commits, parents stripped), so all history below was recovered through the GitHub API rather than local `git log`.

| Ref | SHA | Date | Note |
|---|---|---|---|
| `arena/68a93c3b-aeron-core` (audited) | `ea7b46d` | 2026-12-03 | Merge PR #11 — tree `354c2f0` |
| `arena/64f6701f-aeron-core` (session base) | `ea7b46d` | 2026-12-03 | **Identical commit** to the audited HEAD |
| `arena/1a69006b-aeron-core` | `956402f` | 2026-12-02 | PR #11 head — tree `354c2f0` (same tree as `ea7b46d`) |
| `main` | `149c80f` | 2026-12-01 | Merge PR #10 — tree `811f71c` |
| merge-base (`main` ↔ audited) | `33bbd6a` | 2026-11-28 | PR #7 merge point |

`gh api .../compare/main...ea7b46d` → `status: diverged`, `ahead_by: 33`, `behind_by: 34`.

`git diff --name-status main..HEAD` → **70 files changed, +5413 / −4663**: 34 added, 23 deleted (i.e. present only on `main`), 13 modified or renamed.

**The audited branch is the PR #8 → #11 integration line.** It descends from `33bbd6a` (PR #7) and contains *none* of `main`'s PR #9 (`947df7a`) or PR #10 commits. Conversely `main` contains *none* of the memory port, the spike directory, or the 11 foundation documents.

Concretely, these exist **only on `main`** and are missing here:

```
.github/workflows/d2-10-repro-windows.yml
.github/workflows/d2-10-s0.3-windows.yml
docs/foundation/S0.3-AUDIT-AND-PLAN.md
docs/foundation/S0.3-SQLITE3MC-INTEGRATION-REPORT.md
prototypes/d2-10-sqlite3mc/**            (22 files)
```

and these exist **only on this branch**:

```
src/Aeron.Infrastructure/Memory/**        (16 files)
tests/**/Memory*Tests.cs, DocumentStoreTests.cs, DocumentIngestionTests.cs, MemoryTestDoubles.cs, MemoryIsolationArchitectureTests.cs
docs/foundation/{SIR-THADDEUS-ADOPTION-AUDIT, MIGRATION-MAP, ADR-FOUND-001-PROPOSED,
                 AERON-FOUNDATION-ROADMAP, ARCHITECTURE-INTEGRATION-PLAN,
                 REPLACEMENT-AND-MIGRATION-PLAN, COMPLETE-COMPONENT-ADOPTION-MATRIX,
                 MULTI-REPOSITORY-RESEARCH, REPOSITORY-COMPARISON-MATRIX,
                 SECURITY-AND-LICENSING-REVIEW, PHASE-1.1-MEMORY-REMEDIATION}.md
THIRD_PARTY_NOTICES.md
spikes/d2-10-sqlcipher/**                 (renamed from prototypes/d2-10-sqlite3mc)
```

The two sides also disagree on `D2-10-SPIKE-REPORT.md`: `main` carries a 53-line **§10 "S0.2 follow-up on the current assigned branch"** addendum recording runs `46341988154`, `46344479734`, `46346515367` and a `46348392849` production CI run; this branch's copy stops at §9. That addendum is the **newer** S0.2 evidence (SQLite3MC 49/49, SQLCipher 44/49) and is absent here.

13 remote branches, **no tags**. One branch (`arena/9c2318d0-aeron-core`, `5ea7e41`) is a **one-commit side branch** off the PR #3 line: its only commit (`docs(m1): record owner-verified APEX results for AT-M1-APEX-01`) touches `docs/milestones/M1-APEX-VERIFICATION.md` (+1/−1). It is 1 commit ahead of `main` and 61 behind it, and it does **not** contain the memory port. It is the APEX-01 record for `main` in isolation, not an independent candidate.

### 2.2 Pull requests (all 11)

| PR | Title | State | Merged | Notes |
|---|---|---|---|---|
| #1 | Milestone 1: Native Windows Application Foundation | OPEN | — | head `ffcabbb` on `arena/8ed7a07b-aeron-core`; 66 files / +8629; `mergeable_state: dirty`; 7 ahead / 63 behind `main` |
| #2 | fix(m1): report unavailable GPU counters as N/A on feature branch | MERGED | 2026-11-17 | |
| #3 | fix(m1): guarantee close-to-tray lifecycle | OPEN | — | head `857b320` on `fix/m1-tray-lifecycle`; 3 files / +189 −9; 6 commits; `mergeable_state: clean`; 6 ahead / 61 behind `main`; carries the owner APEX results for AT-M1-APEX-01…05 |
| #4 | M2: specification pack and preliminary security foundation | MERGED | 2026-11-21 | 48 files / +9936; introduces the 27-file `docs/specifications/M2/` pack |
| #5 | M2: bind approval identity and add authority foundations | MERGED | 2026-11-26 | |
| #6 | Milestone 2: Production Security Kernel | MERGED | 2026-11-27 | 142 tests; PR body lists 5 code defects fixed; the PR #6 evidence comment lists 6 further defects the red CI runs exposed |
| #7 | docs(m2): record conditional Owner approval of D2-01 Revision 3.10 | MERGED | 2026-11-28 | = merge-base with `main` |
| #8 | docs(foundation): Sir Thaddeus adoption audit | **DRAFT** | — | 49 files / +9308 / 33 commits; `mergeable_state: dirty`; head is this branch's HEAD |
| #9 | spike(D2-10): record isolated S0.2 evidence | MERGED | 2026-11-30 | `main` only |
| #10 | S0.3: SQLite3MC native encryption against real Phase 1 memory (non-production prototype, D2-10) | MERGED | 2026-12-01 | `main` only; 49/49 |
| #11 | fix(memory): F-1 and F-2 remediation; defer F-3 | MERGED | 2026-12-03 | head `956402f`; 223 passed, 0 failed |

**Process finding:** `gh api .../pulls/{n}/reviews` and `/comments` return **empty for all 11 PRs**. There is exactly **one** issue-level comment in the entire repository (on PR #6, reporting CI green and 142 tests). No PR has an approving review, and `main` carries **no branch protection** (`branches/main` → `protected: false`; the required-checks endpoint returns HTTP 403 for this token, so *required status checks specifically* could not be enumerated — reported honestly as unverifiable rather than absent).

### 2.3 CI state on the audited branch

| Run | SHA | Date | Conclusion | Notes |
|---|---|---|---|---|
| **47143810190** | `ea7b46d` | 2026-12-03 | **success** | 17/17 steps; the authoritative result for this branch |
| 46880860422 | `956402f` | 2026-12-02 | success | same tree content |
| 46668118262 | `3d9a399` | 2026-12-01 | success | after 5 consecutive failures on the F-3 restore work |
| 46565668065 | `149c80f` (`main`) | 2026-12-01 | success | `main` line |
| 46564275032 | `154510b` | 2026-12-01 | success | `D2-10 S0.3 SQLite3MC integration` — **49/49** |

Job-log blobs are **not retrievable** from this sandbox (`results-receiver.actions.githubusercontent.com` returns EOF). All test counts below therefore come from **check-run annotations**, which are authoritative and were read directly:

```
SDK=10.0.404 | TotalPassed=223 | Failed=0 | Suites(5):
  aeron.security.tests=96/96
  aeron.core.tests=13/13
  aeron.infrastructure.tests=93/93
  aeron.desktop.tests=12/12
  aeron.architecture.tests=9/9
SecurityTestsExecuted=96 | TotalPassed=223
Aeron.Desktop.exe verified (162816 bytes, win-x64 Release)
```

Artifacts on run 47143810190 exist and are **not expired**: `m1-test-results` (51,604 B) and `aeron-desktop-win-x64` (1,604,353 B).

The non-production D2-10 spike workflow on this branch: run `46287766779` (head `af502d0`, 2026-11-29) — SQLite3MC **44 pass / 1 fail / 1 partial**, SQLCipher **40 pass / 5 fail / 1 partial**; and run `46274363108` (head `ffc95fa`) — **21/22 on both candidates**. **Every one of the workflow's 15 most recent runs failed** (runs `46270704996` … `46346515367`), and no run of this workflow has ever gone green. On `main`, the newer S0.2 line reached SQLite3MC **49/49** and SQLCipher **44/49** (`46346515367`, head `e7832c2`).

### 2.4 Repository hygiene and governance posture

- `scripts/verify-repo-hygiene.ps1` runs in CI (job step 5, "Run repository hygiene, secret & policy scan") and enforces: no `.env`/`aeron.config.json`, no binary/model-weight extensions, 8 secret regexes, no `#pragma warning disable`, no experimental `WPF0001`, and 16 required governance files.
- **The repository is public** (`visibility: public`, `private: false`, `license: NOASSERTION` on GitHub while `LICENSE` is proprietary) — a direct conflict with `D-M1-04` "Private repository policy".
- `.gitignore` **does** contain .NET rules (lines 227–249: `[Bb]in/`, `[Oo]bj/`, `artifacts/`, `[Tt]est[Rr]esult*/`, `*.trx`, `.vs/`, plus secret and model-weight extensions). It is the Python template *plus* an AERON-specific .NET section — the earlier reading of "Python template only" was wrong.
- 7 root `.patch` files (54 KB–184 KB) and 2 root validation `.md` files are historical artifacts, superseded by the committed content they generated.
- `src/` is 16,247 lines of C# across 5 projects; `tests/` is ~5,700 lines across 5 suites + `tests/shared/KernelTestHarness.cs`.

### 2.5 Build and test configuration

`global.json` (SDK 10.0.100, `latestFeature`), `Directory.Build.props` (C# 14, nullable, `TreatWarningsAsErrors`, `AnalysisLevel 10.0`), `Directory.Build.targets` (`net10.0`/`net10.0-windows` only), `Directory.Packages.props` (Microsoft.Data.Sqlite 10.0.15, xunit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1, xunit.runner.visualstudio 3.1.5).

CI gate (`.github/workflows/ci-windows.yml`): exactly **5** TRX assemblies, **0** failures, `Aeron.Security.Tests` executed **≥ 60**, total passed **≥ 110**. Actual: 5 suites, 0 failures, security 96, total 223 — **every gate is exceeded**, and none has been weakened.

### 2.6 Honest limits of this audit

| Limit | Consequence |
|---|---|
| No .NET SDK in the sandbox (`dotnet` absent) | No local build or test run. All test evidence is from CI records. |
| GitHub Actions job logs unreadable (EOF) | Per-test detail comes from step annotations and PR bodies, not raw logs. |
| Local clone is shallow (2 commits) | Per-branch commit history read through the GitHub API. |
| Branch-protection required-checks API returns 403 | Required status checks could not be enumerated; only `protected: false` is confirmed. |
| `main`'s S0.3 prototype compiles branch code fetched by SHA | Cross-branch interaction was verified by reading the report, not by re-running it. |

---

## 3. Architecture overview

### 3.1 Solution shape

`Aeron.sln` — 5 source projects + 5 test projects = **exactly 10 `.csproj`**, asserted by `ArchitectureTests.cs:77` (`Assert.Equal(10, allProjects.Length)`).

| Project | TFM | Lines | Responsibility |
|---|---|---|---|
| `Aeron.Contracts` | `net10.0` | 1,486 | Zero-dependency contracts: `Result`, config, identity, approval, audit, memory interfaces |
| `Aeron.Security` | `net10.0` | 5,734 | Redaction, config policy, identity authority, policy evaluator, approvals, audit ledger, vault |
| `Aeron.Infrastructure` | `net10.0` | 5,689 | `AppPaths`, `SecureConfigStore`, `RedactingLogger`, SQLite persistence + migrations, DPAPI, ACLs, **Memory subsystem** |
| `Aeron.Core` | `net10.0` | 1,078 | `AppLifecycleCoordinator`, event bus, health service, composition root |
| `Aeron.Desktop` | `net10.0-windows` (WPF) | 2,260 | Single instance, Win32 tray, MVVM, dark theme |

Dependency graph (verified by `ArchitectureTests.cs:125–152` and `docs/specifications/M2/M2-DEPENDENCY-GRAPH.md`):

```
Contracts ──▶ Security ──▶ Infrastructure ──▶ Core ──▶ Desktop
    │            │                                ▲        │
    └────────────┴────────────────────────────────┘        │
                                     (Desktop also → Security directly)
```

Acyclic, unidirectional, and enforced by test. `Aeron.Contracts` has **no** project or package references.

### 3.2 Composition root

`src/Aeron.Core/FoundationHost.cs` is the single composition point. On this branch it additionally wires the memory subsystem as an **isolated optional startup step** — new in this branch:

```csharp
var memory = new MemoryService(MemoryOptions.Default, logger, clock);
lifecycle.RegisterOptionalStartupStep(nameof(MemoryService), ct => memory.StartAsync(ct));
lifecycle.RegisterShutdownHook(ct => memory.DisposeAsync().AsTask());
```

`src/Aeron.Core/AppLifecycleCoordinator.cs` gained `RegisterOptionalStartupStep` (+61 lines on this branch): steps run after `Running`, are isolated — a failure is logged as a warning and **cannot fault AERON or the security kernel** — and must be registered before `StartAsync`.

### 3.3 Security kernel composition (production posture)

`src/Aeron.Core/SecurityComposition.cs:73` → `SecurityKernel.Create(...)` with:

- `FactorPolicy = new UnapprovedOwnerFactorPolicy()` — **never authenticates**. No Owner session can exist in production.
- `UnapprovedVaultEncryptionPolicy` — `IsApproved => false`; the vault **refuses to store**.
- `FileAuditCheckpointStore` — a 40-byte same-user anchor, `ProtectionLevel.WeakSameUser` (D2-07 open; rollback resistance explicitly *not* claimed).
- `DpapiDataProtector` for the operation-binding key (`operation-binding.key`), with a **volatile fallback** if DPAPI is unavailable — which invalidates outstanding approvals on restart (fails closed).
- `WindowsAccountIdentitySource`, `EcdsaAgentSignatureVerifier`, `InMemoryNonceStore`, `SessionPolicy.Default`.

### 3.4 Memory architecture as built on this branch

```
Aeron.Infrastructure/Memory/
  IMemoryStore.cs (225)   IMemoryResetStore.cs (16)   MemoryService.cs (222)
  MemoryRetriever.cs (383)   MemoryOptions.cs (79)   MemoryExtractionPolicy.cs (55)
  Models.cs (282)   Scoring.cs (80)   Thresholds.cs (43)   RelevanceGate.cs (75)
  IntentClassifier.cs (113)   MemoryDocument.cs (25)
  Documents/DocumentIngestion.cs (316)
  Sqlite/SchemaInitializer.cs (291)   Sqlite/SqliteMemoryStore.cs (1595)
  LICENSE-SIR-THADDEUS-APACHE-2.0.txt
```

Ported from `raydeStar/sir-thaddeus` @ `845b50c9b450d77cf7d634dd90bc72bee37844b5` (Apache-2.0), with attribution headers and a bundled licence; `THIRD_PARTY_NOTICES.md` records it. `SqliteMemoryStore.cs` is a rename-tracked descendant of `prototypes/d2-10-sqlite3mc/src/Prototype.TestKit/Forked/EncryptedSqliteMemoryStore.cs` (R096).

Two storage modes exist and only two: `Disabled` (**default**) and `EphemeralInMemory` (`:memory:`). **There is no file-backed mode.** `MemoryOptions.cs` has no file-backed enum member, and `MemoryServiceTests.cs:30` (`StorageModes_HaveNoFileBackedOption_UntilD210IsDecided`) asserts that deliberately.

### 3.5 Architecture invariants that are actually enforced

`tests/Aeron.Architecture.Tests/ArchitectureTests.cs` (7 `[Fact]`s) and `MemoryIsolationArchitectureTests.cs` (2 `[Fact]`s) — **9 architecture facts total**, matching the CI figure `aeron.architecture.tests=9/9`:

1. C# 14 / .NET 10 / warnings-as-errors / no blanket suppressions.
2. No experimental `WPF0001` theming, no `#pragma warning disable`.
3. Unidirectional module graph; exactly 10 `.csproj`; only `net10.0`/`net10.0-windows`; no premature gateway/agent/voice/memory/execution projects.
4. Zero forbidden agent/LLM/model-weight packages and zero weight files.
5. `Aeron.Desktop` contains **no** direct `Microsoft.Data.Sqlite`, `HttpListener`, `TcpListener`, `HttpClient`, or `System.Net.Sockets` reference.
6. Security kernel dependency and runtime-dependency hygiene.
7. M2 documentation/decision-register presence; governance separation of `U-8`/`U-8R`; Windows 11 25H2 baseline.
8. **Memory isolation:** `Aeron.Security` and `Aeron.Contracts` must not reference memory types; `Aeron.Security` must not reference `Aeron.Infrastructure`.

---

## 4. Subsystem-by-subsystem audit

Status vocabulary: **COMPLETE** · **PARTIALLY COMPLETE** · **BLOCKED** · **NOT STARTED** · **UNVERIFIED**.
A COMPLETE claim requires file paths, implementation detail, test results, commit refs, and CI results. All CI evidence below is from run **47143810190** (`ea7b46d`) unless stated otherwise.

### 4.A Application foundation — **PARTIALLY COMPLETE**

| Area | Status | Evidence |
|---|---|---|
| Windows application lifecycle | COMPLETE | `src/Aeron.Core/AppLifecycleCoordinator.cs`. Explicit state machine `Uninitialized→Starting→Running→Stopping→Stopped`/`Faulted` with `IsTransitionAllowed` guard; LIFO shutdown hooks; root `CancellationTokenSource`; rollback to `Faulted` on startup failure; `TriggerEmergencyStop` (`:395`). Tests: `tests/Aeron.Core.Tests/CoreTests.cs` — `LifecycleCoordinator_TransitionsCleanlyExecutesLifoHooksAndProvidesVerifiedSnapshot`, `LifecycleCoordinator_StartupPolicyFailure_RollsBackToFaultedAndCancelsToken`, `TriggerEmergencyStop_CancelsAwaitingBackgroundWorkPromptly`, `CoreEventBus_SupportsConcurrentDeliveryUnsubscribeAndSubscriberFaultIsolation`. CI: `aeron.core.tests=13/13`. |
| Startup and shutdown | COMPLETE (code) / UNVERIFIED (runtime) | `src/Aeron.Desktop/App.xaml.cs:28` `OnStartup`; `DispatcherUnhandledException` + `AppDomain.UnhandledException` handlers; `ShutdownApplicationRequested` → `App.Shutdown(0)`; `AppLifecycleCoordinator.StopAsync` (`:330`). **Runtime** startup/shutdown is only owner-verified on unmerged PR #3 — this branch's `AT-M1-APEX` rows still read `PENDING OWNER APEX RUN`. |
| System tray integration | PARTIALLY COMPLETE | `src/Aeron.Desktop/Tray/Win32SystemTrayService.cs` — real `Shell_NotifyIcon` P/Invoke (`NIM_ADD/MODIFY/DELETE`), `WM_TRAYCALLBACK` (`WM_APP+42`), `WM_CONTEXTMENU`, `WM_LBUTTONDBLCLK`, `WM_RBUTTONUP`, `TaskbarCreated` recovery, tooltip update, idempotent cleanup. `src/Aeron.Desktop/SingleInstance/SingleInstanceManager.cs` — user-scoped named `Mutex` on a dedicated thread with abandoned-mutex recovery **plus** a current-user-SID-ACL `NamedPipe` activation channel (`CreateCurrentUserPipeSecurity`, `:183`); `ActivateCommand = "AERON:ACTIVATE"`. **Gap:** `MainWindow.xaml.cs:27 OnClosing` delegates the whole decision to `MainWindowViewModel.HandleWindowClosing()`; the view layer has **no defensive guarantee** that X hides rather than exits. The fix exists **only on unmerged PR #3** (head `857b320`, `mergeable_state: clean`), together with two new desktop tests (`ViewModel_RepeatedHideRestoreCyclesKeepProcessRunningAndNoDuplicateIcons`, `MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive` — a real WPF `Window` close event on an STA thread). |
| Background operation | PARTIALLY COMPLETE | Optional startup steps + shutdown hooks + event bus exist. No scheduler, no agent loop, no adaptive prioritisation (`U-3`/`U-4`), no notification broker (`U-5`) — all M4/M7 work. |
| Configuration management | COMPLETE | `src/Aeron.Infrastructure/SecureConfigStore.cs` — atomic write-replace, strict UTF-8 no-BOM, `ConfigPolicyValidator` fail-closed, camelCase, `MaxDepth=16`, comments disallowed; no secrets in `aeron.config.json`. `src/Aeron.Infrastructure/AppPaths.cs` — isolated `%LOCALAPPDATA%\Aeron{config,data,logs}`, **rejects** any path inside the user's `Documents` folder (cloud-sync exposure), `WindowsAclHelper.SecureDirectory` on Windows. `src/Aeron.Infrastructure/Migrations/001_foundation.sql` — SHA-256 checksum-verified transactional migrations with pre-upgrade backup. |

**Evidence summary:** M1 foundation is implemented and CI-verified (223/223 total, 0 failures) but its **runtime acceptance on the reference host is not recorded in this branch**, and one lifecycle defect fix sits unmerged in PR #3.

### 4.B Memory architecture — **PARTIALLY COMPLETE** (prototype-grade, production-disabled)

| Area | Status | Evidence |
|---|---|---|
| Persistent memory | NOT STARTED (by design) | `MemoryStorageMode` has exactly two members: `Disabled` (default, `MemoryOptions.cs:34`) and `EphemeralInMemory`. **No file-backed mode exists.** `MemoryService.StartAsync` (`:55`) returns `MEMORY_DISABLED` and opens no store when disabled; every operation fails closed. Asserted by `MemoryServiceTests.DefaultOptions_AreDisabled_SoNoStoreIsOpened` and `StorageModes_HaveNoFileBackedOption_UntilD210IsDecided`. Enabling persistence requires `D2-10` + `D2-11` (both open). |
| Search and retrieval | PARTIALLY COMPLETE | SQLite FTS5 is implemented and working: `SchemaInitializer.cs:257–284` creates `memory_chunks_fts` as an external-content FTS5 table over `memory_chunks_fts_content` with `memory_chunks_ai/ad/au` triggers and a legacy-index rebuild; `MemoryRetriever.cs` (383) does BM25/rules scoring. **Gaps:** (a) **no embeddings, no vector search, no local model** — retrieval is lexical/rules only, deliberately consistent with C-03/C-04; (b) `MemoryExtractionPolicy.cs` is **prompt text only** — its docstring says it is "used by the AutoMemoryExtractor and consolidation background jobs", but **no extractor is wired** (upstream's `AutoMemoryExtractor` was deliberately excluded, per `THIRD_PARTY_NOTICES.md`, because it stores without consent). |
| Context management | PARTIALLY COMPLETE | `RelevanceGate` / `Scoring` / `Thresholds` / `IntentClassifier` implement gating and scoring; there is no token budgeting, no conversation window assembly, and no model-facing context builder (there is no model). |
| SQLite integrity | COMPLETE (store level) | WAL enabled (`SqliteMemoryStore.cs:1569`), idempotent `CREATE TABLE IF NOT EXISTS` schema, ordered `Migrations` array with transactional application, post-migration indexes, FTS rebuild on schema change, rollback on failure (`FailedLegacyIndexMigrationRollsBackAndCanBeRetried`). |
| FTS5 synchronization | COMPLETE | F-2 remediated in commit `48104f4` ("fix(memory): remediate secret exposure and index consistency"). `SchemaInitializer.cs:272–284`: `AFTER INSERT` / `AFTER DELETE` / `AFTER UPDATE` triggers keep the index aligned with live rows; legacy indexes are rebuilt from non-deleted rows; `ChunkIndexTracksDeleteReplaceRestoreAndReopen`, `LegacyIndexIsRebuiltWithoutDeletedRows`, `DeletedChunkUpdatesStayOutOfIndexAndResetLeavesItConsistent`. |
| Secret-data exclusion | PARTIALLY COMPLETE | **F-1 remediated** in `48104f4`. Facts/events/chunks exclude `sensitivity COLLATE NOCASE != 'secret'` in search, lookup, browse **and counts** — `SqliteMemoryStore.cs:87,139,184,253,280,613,616,631,641,671,674,689,699,729,732,746,755`. Tests: `SecretFactsAreExcludedFromSearchLookupsAndBrowseCounts`, `LegacySecretCaseVariantsAreNeverReturnedByFactApis`, `LegacySecretEventAndChunkBrowseAndSearchAreFiltered`. **Open gap — nugget surface:** the five nugget APIs apply **no `secret` exclusion** — `GetGreetingNuggetsAsync` filters `sensitivity = 'low'` (`:972`), `SearchNuggetsAsync` filters `sensitivity != 'high'` (`:1017`), and `ListNuggetsAsync` / `FindNuggetByIdAsync` / `ListPinnedNuggetsAsync` filter **nothing at all**. The nugget vocabulary is also a different, unenforced string (`low`/`med`/`high`, `Models.cs:161`) rather than the `Sensitivity` enum (`Public`/`Personal`/`Secret`, `Models.cs:13`). **There are zero nugget tests anywhere in `tests/`** (grep: 0 hits). `docs/foundation/PHASE-1.1-MEMORY-REMEDIATION.md` records this as "a separate security follow-up requiring Owner review". |
| Memory deletion and retention | PARTIALLY COMPLETE | Soft delete (`is_deleted`) is honoured in every read path; `IMemoryResetStore.ResetAllAsync` provides hard reset (`ResetRemovesAllStoredMemory`, `ResetAll_ClearsDocumentsAsWellAsChunks`). **No retention policy, no TTL, no size cap on the store, no physical-erasure guarantee** — `PHASE-1.1-MEMORY-REMEDIATION.md` states plainly that logical deletion and FTS removal "do not guarantee physical erasure. SQLite historical pages, WALs and backups may retain content." |
| Backup and recovery | NOT STARTED | **F-3 was deliberately deferred.** The experimental foundation restore path was *removed* in commit `956402f` ("refactor: defer experimental foundation restore") after a race between validation and replacement was found (`1aba38e` → `3d9a399` are the seven hardening commits that were then reverted by the deferral). `PHASE-1.1-MEMORY-REMEDIATION.md` states: *"Do not restore databases using that unverified path."* No memory backup, no memory restore, no encrypted snapshot exists. |
| Memory UI | NOT STARTED | `src/Aeron.Desktop` contains **no reference** to any memory type (grep confirmed). `src/Aeron.Desktop/ViewModels/SecurityViewModel.cs` exposes security state only. |
| Memory isolation | COMPLETE | `MemoryIsolationArchitectureTests.SecurityKernelAndContracts_DoNotReferenceMemory` and `SecurityKernelProject_DoesNotReferenceInfrastructure` — memory types cannot reach the security kernel or the contracts assembly. `MemoryLifecycleTests` (5 facts) prove the memory service starts as an optional step, disposes through the shutdown hook, cannot fault the lifecycle or the kernel, and cannot be registered after startup. |

**Evidence summary:** the memory subsystem is a **well-tested, correctly-isolated prototype** whose production persistence is switched off pending `D2-10`/`D2-11`. It is not a working product feature.

### 4.C AI orchestration — **NOT STARTED**

| Area | Status | Evidence |
|---|---|---|
| Provider abstraction | NOT STARTED | No provider interface, no provider registry, no request/response contract. Grep for `HttpClient`, `HttpListener`, `TcpListener`, `Socket`, `System.Net.Sockets` across `src/` returns **zero** hits. No `Aeron.Gateway` project; `ArchitectureTests` explicitly forbids adding one before the milestone. |
| OmniRoute integration | NOT STARTED | The only occurrences of "OmniRoute" in `src/` are a **redaction pattern name** (`omniroute_api_key` in `RedactionFilter.cs:52,57`) and one test fixture in `InfrastructureTests.cs:154`. There is **no client, no endpoint, no model allowlist**. OmniRoute remains untouched, as required. |
| Model selection | NOT STARTED | No model registry, no capability routing, no ₹0 allowlist. The approved allowlist is an open Owner decision (`OD-3`). |
| Request handling | NOT STARTED | No streaming client, no request envelope, no timeout/retry policy. |
| Error handling / fallback | NOT STARTED | No quota handling, no fail-closed pause/queue behaviour (C-06), no provider-unavailable notice path. |

**Consequence:** with no gateway, none of M3/M4/M6/M7/M8/M9/M10 has a foundation. The planned design exists only on paper in `docs/foundation/ARCHITECTURE-INTEGRATION-PLAN.md` §3 (M3 → `Aeron.Gateway`, option E+F) and `docs/architecture/BLUEPRINT.md` §4.

### 4.D Multi-agent architecture — **NOT STARTED** (only the *security* primitives exist)

| Area | Status | Evidence |
|---|---|---|
| Agent registration | PARTIALLY COMPLETE | `src/Aeron.Security/AgentRegistry.cs` (`InMemoryAgentRegistry`) + `IdentityAuthority.TryRegisterAgent` with Owner-authorised provisioning; ECDSA P-256 agent signatures; per-agent revocation; nonce replay defence. **Volatile and Owner-provisioned** — no durable registry, no self-service enrolment. This is an *identity* facility, not an agent runtime. |
| Task delegation | NOT STARTED | No delegator, no task graph, no budget. |
| Agent communication | NOT STARTED | No message bus, no `Aeron.Agents`, no `U-6` structured team communication. |
| Execution coordination | NOT STARTED | No scheduler, no worker pool, no sandbox. |
| Result verification | NOT STARTED | No verifier, no reconciliation of partial outcomes. |
| Permission enforcement | PARTIALLY COMPLETE | **The enforcement machinery is real** — `SecurityPolicyEvaluator` (deterministic default-deny, versioned `aeron-m2-1`), `ApprovalEngine` (HMAC-bound single-use), `ActionDispatcher` (audit-before-effect, 30-second one-shot permit, epoch guard), `PreemptionState` (emergency stop). **But there is no dispatcher path for `G1`–`G4` or `L2` mutation**, because no agents and no tools exist to dispatch. The security rail is built; the train is not. |

### 4.E Security — **PARTIALLY COMPLETE** (substantial, correct, and deliberately fail-closed)

| Area | Status | Evidence |
|---|---|---|
| Authentication | PARTIALLY COMPLETE | `src/Aeron.Security/IdentityAuthority.cs` is complete in behaviour: a Windows SID match **never authenticates alone**; the nonce is consumed **before** signature verification; sessions expire; Owner preemption revokes every agent session; Owner evidence is the raw 16 session-id bytes and is not transferable; emergency stop latches authentication and dispatch. `M2/IdentityAuthorityTests.cs` (7 facts) covers exactly this. **Production, however, uses `UnapprovedOwnerFactorPolicy`** (`IdentityStores.cs:189`) which returns `false` unconditionally — so **no Owner session exists in production** and every Owner-only control is unavailable by design. Blocked on `D2-01-T1`/`D2-01-T2` (WebAuthn trust anchors and credential-cleanup applicability). |
| Authorization | COMPLETE (in-scope) | `M2/AuthorizationTests.cs` (8 `[Fact]`s): `DefaultDenyHoldsForEveryUnmappedUnversionedOrSecretOperation`, `AgentsCannotGrantThemselvesCapabilitiesOrElevateToOwner`, `PermissionRevocationTakesEffectImmediatelyAtTheDispatchBoundary`, `AgentIsolationPreventsOneAgentUsingAnotherAgentsSessionOrAuthority`, `DirectDispatchRefusesOperationsThatRequireOwnerApproval`, `ExpiredOrRevokedSessionCannotDispatchEvenWithAGrant`, `PrivateDataAlwaysRequiresOwnerApprovalEvenForAnOrdinaryRead`, `EveryPolicyDecisionCarriesAVersionAndARuleCode`. **Two policy engines coexist**: `PolicyDecisionEngine` (`m2-boundary-1`, legacy boundary, wired in `FoundationHost.cs:195` with `identityProvider: null, grants: null`) and `SecurityPolicyEvaluator` (`aeron-m2-1`, the live one). Two authority components coexist: `AuthorityState.cs` (PR #5 era, **referenced by no production code outside its own file** — only by `tests/Aeron.Security.Tests/AuthorityStateTests.cs`) and `IdentityAuthority.cs` (live). This is dead-but-present surface area that should be reconciled. |
| Secret filtering | COMPLETE | `src/Aeron.Security/RedactionFilter.cs` — **8** compiled regexes (PEM block, auth header, standalone bearer, JWT, known API-key prefix, URL user-info, JSON secret field, key-value secret) plus a sensitive-key-term list and runtime-registered values; `src/Aeron.Infrastructure/RedactingLogger.cs` scrubs messages, structured properties and nested exceptions; `ConfigPolicyValidator` rejects inline credentials. Tests: `ShortSecretRedactionTests.cs`, `ShortSecretLoggerTests.cs`, plus the M2 vault/audit tests. **Doc drift:** `SECURITY-AND-LICENSING-REVIEW.md` I12 says "3 static regexes" — the code has 8. |
| Encryption | BLOCKED | `WindowsCredentialVault.cs` is implemented and tested: random 256-bit data key, AES-256-GCM envelopes with authentication, DPAPI `CurrentUser` protection of the data key, rotation that deletes prior ciphertext before linking the new file (interrupted rotation fails closed), 64 KiB secret cap, conservative secret-name alphabet, no raw secret in filenames/logs/audit. `M2/VaultTests.cs` (7 facts) verifies round-trip, rotation, deletion, tamper detection, plaintext absence, invalid names, key-protection failure, and vault-seeded binding key. **But `UnapprovedVaultEncryptionPolicy` (`:444`) sets `IsApproved => false`**, so storage is refused pending `D2-05`/`D2-06`. |
| Activity logging | COMPLETE (as built) | `src/Aeron.Security/DurableAuditLedger.cs` — 160-byte fixed records, SHA-256 chain, contiguous sequence, exclusive file handle, full verification on append, flush-to-disk, a separate checkpoint contract, unhealthy-latch on any failure, explicit owner-visible recovery that never auto-trusts an unanchored tail, and detail codes drawn from a validated machine-code alphabet so free text cannot be represented. `M2/DurableAuditLedgerTests.cs` (8 facts) covers modify/reorder/delete detection, truncation, whole-file replacement, checkpoint-missing, unanchored tail, and tamper-refusal. **Limitation:** the checkpoint is a 40-byte same-user file (`ProtectionLevel.WeakSameUser`) — **rollback resistance is not claimed** (`D2-07` open). |
| Backup security | NOT STARTED | No backup engine, no key custody, no retention policy, no restore path. Blocked on `D2-06`. |
| Emergency shutdown | PARTIALLY COMPLETE | `PreemptionState.cs` — coupled latch + epoch; `EmergencyStopBlocksNewApprovalsAndDispatch`, `PreemptionEpochInvalidatesAnAlreadyIssuedPermit`, `EmergencyStopLatchesAuthenticationAndDispatchUntilTheOwnerClearsIt`. **Limits (documented):** emergency stop revokes agent sessions but **preserves the Owner session and Owner authentication**; it **cannot kill processes** (`D2-09`); it cannot reverse an already-started external side effect. |
| Device authorization | NOT STARTED | `D2-03` open; no device trust store, no device enrolment. |
| Durable single-use approval across restart | UNVERIFIED | `ApprovalStateSurvivesRestartAndIsStillSingleUse` proves the record persists and that consumption is refused without a live session — but it **never consumes after restart**, so the "consumed" transition surviving restart is **not proven by any test**. `SECURITY-AND-LICENSING-REVIEW.md` V-01/V-02 remain open for exactly this. The underlying primitive (CAS `Approved→Consumed` in `DurableApprovalStore.TryConsume`) exists; the *proof* does not. |

### 4.F Voice — **NOT STARTED**

No voice code of any kind exists. Grep for wake-word, push-to-talk, STT, TTS, Whisper, Piper, Kokoro, `Audio`, `SpeechRecognition` across `src/` and `tests/` returns nothing.

This is architecturally correct, not an omission: `SIR-THADDEUS-ADOPTION-AUDIT.md` §1 documents that upstream's voice path is Whisper.cpp (local GGML/GGUF), Piper (local `.onnx`), and Kokoro via `KokoroSharp.CPU` with `AutoDownloadModel = true` — all of which violate C-04 (no local model weights) and C-06. The approved design is **remote ₹0 STT/TTS** at M8, gated on `OD-11` (an approved ₹0 remote provider). No code may be written until a provider is approved.

### 4.G Desktop interface — **PARTIALLY COMPLETE**

| Area | Status | Evidence |
|---|---|---|
| Black / cyan / silver visual identity | PARTIALLY COMPLETE | `src/Aeron.Desktop/Themes/FoundationDark.xaml` defines the palette: black/navy grounds `#0B0F17 #0F1623 #111827 #182234`, **cyan `#38BDF8`**, silver/neutral greys `#6B7280 #9CA3AF #F3F4F6`, plus semantic `#22C55E`/`#F59E0B`/`#EF4446`. `src/Aeron.Desktop/Tray/BrandIconFactory.cs:127` draws the cyan "A" chevron glyph. **Gap:** the words "cyan"/"silver"/"brand identity" appear nowhere in the specification or documentation — the palette exists but there is **no written identity spec**, no contrast/typography scale, no motion language. Nothing named "cinematic" exists. |
| Chat interface | NOT STARTED | The window has exactly **two** tabs: `Foundation` and `Security` (`MainWindow.xaml:138,220`). No message list, no composer, no conversation model, no streaming surface. Grep for chat/message/conversation/prompt in the desktop sources returns only `StatusMessage`. |
| Voice controls | NOT STARTED | No microphone, wake-word indicator, push-to-talk affordance, or TTS playback control. |
| System monitoring | PARTIALLY COMPLETE | The Foundation tab shows real state: lifecycle state, SQLite health (WAL / FK / schema version), migration count, config policy status, storage root, OS-baseline badge. **Not present:** live CPU / GPU / RAM / disk metrics, process monitoring, or a command centre. `scripts/measure-apex-m1.ps1` measures externally on the host, not from within the app. |
| Settings and configuration | PARTIALLY COMPLETE | The close-to-tray checkbox, Refresh, Minimize to Tray and Exit AERON actions are wired to real services. There is **no settings surface** for memory, security policy, providers, agents, or voice — because those subsystems do not exist. |
| Responsive desktop experience | PARTIALLY COMPLETE | `MainWindow.xaml` uses `UseLayoutRounding`, `SnapsToDevicePixels`, `TextOptions.TextFormattingMode=Display`, `MinWidth=760`/`MinHeight=540`, `WindowStartupLocation=CenterScreen`. **No per-monitor DPI manifest / `ApplicationHighDpiMode`** is configured, so high-DPI behaviour is the .NET default rather than an engineered decision — relevant given AT-M1-APEX-01 explicitly checks "DPI clarity". |

---

## 5. Completed work with evidence

Every row below is supported by code **and** a green CI run. "Evidence class" = code + tests + CI (all three present).

| # | Deliverable | Files | Tests | Commit / PR | CI |
|---|---|---|---|---|---|
| 1 | Solution architecture, 5 projects, 10 `.csproj`, acyclic graph | `Aeron.sln`, `src/*`, `tests/*` | `ArchitectureTests` (7) + `MemoryIsolationArchitectureTests` (2) = 9 | M1 line, PR #1 (open, dirty) | `aeron.architecture.tests=9/9` |
| 2 | Lifecycle state machine, LIFO hooks, rollback, emergency stop | `src/Aeron.Core/AppLifecycleCoordinator.cs` | `CoreTests` (4) | `ea7b46d` tree | `13/13` |
| 3 | Single instance: user-scoped Mutex + SID-ACL NamedPipe activation | `src/Aeron.Desktop/SingleInstance/SingleInstanceManager.cs` | `DesktopTests` (4 instance-related facts) | M1 line | `12/12` |
| 4 | Win32 system tray (Shell_NotifyIcon, menu, TaskbarCreated recovery) | `src/Aeron.Desktop/Tray/Win32SystemTrayService.cs` | `DesktopTests` | M1 line | `12/12` |
| 5 | Isolated `%LOCALAPPDATA%\Aeron` storage, Documents rejection, ACLs | `src/Aeron.Infrastructure/AppPaths.cs`, `WindowsAclHelper.cs` | `InfrastructureTests` | M1 line | `93/93` |
| 6 | Atomic, fail-closed, secret-free configuration store | `src/Aeron.Infrastructure/SecureConfigStore.cs`, `src/Aeron.Security/ConfigPolicyValidator.cs` | `InfrastructureTests` | M1 line | `93/93` |
| 7 | Unconditional redaction (8 regexes + key terms) and redacting logger | `src/Aeron.Security/RedactionFilter.cs`, `src/Aeron.Infrastructure/RedactingLogger.cs` | `ShortSecretRedactionTests`, `ShortSecretLoggerTests` | M1 line | `96/96`, `93/93` |
| 8 | SQLite WAL foundation + checksum-verified migrations + pre-upgrade backup | `src/Aeron.Infrastructure/SqlitePersistence.cs`, `Migrations/001_foundation.sql` | `InfrastructureTests` | M1 line | `93/93` |
| 9 | M2 specification pack v1.1.1 (27 markdown documents) | `docs/specifications/M2/**` | `ArchitectureTests.Milestone2Documentation_RecordsTheOwnerDecisionRegisterAndRuntimeStatus` | PR #4 | `9/9` |
| 10 | Security kernel: identity authority, sessions, revocation, emergency stop | `src/Aeron.Security/IdentityAuthority.cs`, `IdentityStores.cs`, `PreemptionState.cs` | `M2/IdentityAuthorityTests` (7) | PR #6 | `96/96` |
| 11 | Deterministic default-deny policy, versioned decisions | `src/Aeron.Security/SecurityPolicyEvaluator.cs` | `M2/AuthorizationTests` (8) | PR #6 | `96/96` |
| 12 | HMAC-bound, expiring, single-use approval engine | `src/Aeron.Security/ApprovalEngine.cs`, `OperationBinding.cs`, `DurableApprovalStore.cs` | `M2/ApprovalEngineTests` (12), `M2/PolicyVersionAndSessionTests` (5) | PR #6 | `96/96` |
| 13 | Hash-chained durable audit ledger with checkpoint verification | `src/Aeron.Security/DurableAuditLedger.cs` | `M2/DurableAuditLedgerTests` (8) | PR #6 | `96/96` |
| 14 | AES-256-GCM / DPAPI credential vault (implementation) | `src/Aeron.Security/WindowsCredentialVault.cs`, `src/Aeron.Infrastructure/DpapiDataProtector.cs` | `M2/VaultTests` (7) | PR #6 | `96/96` |
| 15 | Fail-closed production composition + honest desktop security surface | `src/Aeron.Core/SecurityComposition.cs`, `src/Aeron.Desktop/ViewModels/SecurityViewModel.cs` | `SecurityKernelCompositionTests` (3), `SecuritySurfaceTests` (5) | PR #6 | `13/13`, `12/12` |
| 16 | Sir Thaddeus foundation audit + 8 foundation documents + `THIRD_PARTY_NOTICES.md` | `docs/foundation/**` (11 files) | — | PR #8 (draft, **unmerged**) | — |
| 17 | Memory subsystem: SQLite/FTS5 store, ingestion, retrieval, lifecycle | `src/Aeron.Infrastructure/Memory/**` (16 files) | `MemoryStoreTests` (13), `MemoryServiceTests` (11 + 1 theory × 5 cases), `DocumentStoreTests` (8), `DocumentIngestionTests` (14 + 5 theories), `MemoryLifecycleTests` (5) | `dab7ca4`→`134324b`, `48104f4`, `c5829b3`…`956402f` | `93/93`, `13/13` |
| 18 | F-1 secret exclusion + F-2 FTS5 index consistency (F-3 deferred) | `src/Aeron.Infrastructure/Memory/Sqlite/SqliteMemoryStore.cs`, `Sqlite/SchemaInitializer.cs` | `SecretFactsAreExcludedFromSearchLookupsAndBrowseCounts`, `LegacyIndexIsRebuiltWithoutDeletedRows`, `ChunkIndexTracksDeleteReplaceRestoreAndReopen` | PR #11 (`956402f` → `ea7b46d`) | `93/93` |
| 19 | Memory isolation from the security kernel | `tests/Aeron.Architecture.Tests/MemoryIsolationArchitectureTests.cs` | 2 facts | `ea7b46d` | `9/9` |
| 20 | D2-10 S0/S0.2 encryption spike (SQLCipher + SQLite3MC, self-built, pinned) | `spikes/d2-10-sqlcipher/**`, `docs/foundation/D2-10-SPIKE-REPORT.md`, `D2-10-SPIKE-COMPARISON-AND-MAINTENANCE.md` | 40+ test IDs across the S0/S0.2 harness (`P`, `S`, `W`, `R`, `B`, `D` series) | `457bdf4`…`c8c9dc1` | runs `46274363108`, `46287766779` — **all failed** |
| 21 | D2-10 S0.3 SQLite3MC integration prototype vs **real** Phase 1 memory | `prototypes/d2-10-sqlite3mc/**` (**`main` only**) | 49 tests incl. X-01 same-process | PR #10 (`154510b`) | run `46564275032` — **49/49** |

**Also complete but not yet claimed as such:** the full five-suite Windows CI pipeline with hygiene scan, warnings-as-errors build, `win-x64` publish and executable verification (`.github/workflows/ci-windows.yml`, 17 steps) — green on both `main` and this branch.

---

## 6. Incomplete work

### 6.1 Implemented but deliberately switched off

| Item | Why it is off | How to enable |
|---|---|---|
| Persistent (file-backed) memory | `D2-10` UNRESOLVED, `D2-11` not created | Owner decision + a new storage mode + at-rest encryption design |
| Credential vault storage | `D2-05`/`D2-06` UNRESOLVED → `UnapprovedVaultEncryptionPolicy` | Owner approval of envelope algorithm, key custody, backup scope |
| Owner authentication / MFA | `D2-01` CONDITIONAL, `D2-01-T1`/`T2` OPEN | TPM trust anchors + cleanup applicability + `M2 BUILD` authorisation for `MakeCredential`/`GetAssertion` |
| Memory extraction / consolidation | `MemoryExtractionPolicy` is prompt text with no wired extractor | Owner approval of consent semantics, then an extractor implementation |
| Memory backup / restore | F-3 deferred after a validation→replacement race | New restoration architecture + separate security review |
| Emergency stop reaching processes | `D2-09` UNRESOLVED | Owner decision on the irreversibility boundary |

### 6.2 Not started, with the reason

| Item | Reason | Depends on |
|---|---|---|
| AI gateway / provider abstraction | Out of M2 scope by design | `D2-10`/`D2-11`, `OD-3` (OmniRoute endpoint + ₹0 allowlist) |
| Multi-agent runtime (`Aeron.Agents`, `U-6`) | M6 | M4, M5 |
| Permission-controlled tool runner (`Aeron.Execution`, MCP) | M7 | `OD-7` (MCP SDK licence), compiled tool catalogue |
| Windows sandbox | M7 conditional | `OD-9` spike authorisation |
| Scheduler (`U-4`), notifications (`U-5`), controlled evolution (`U-1`) | M7 | M2, M5, M6 |
| Voice (wake word, PTT, STT, TTS, Indian English) | M8 | `OD-11` (₹0 remote provider); local models forbidden |
| Command Centre UI, avatars, virtual HQ | M9/M10 | M5–M8 |
| Memory Owner UI (inspect / edit / forget) | M5 | `U-7` design, `OD-5` |
| Device integration / trust | `D2-03` | Owner device policy |
| Installer and v1.0 release | M11 | M1–M10 |

### 6.3 Documentation that is now wrong (must be corrected before it misleads a build agent)

| File | Claim | Reality |
|---|---|---|
| `README.md` | "Current Milestone: Milestone 1" | M2 kernel code exists and CI is green at 223 tests |
| `docs/foundation/AERON-FOUNDATION-ROADMAP.md:6` | "M1 and M2 complete, with M2 CI at 142 tests passing" | 223 tests; M2 not accepted (10 open register entries) |
| `docs/milestones/M2-BUILD-PROGRESS.md:39-40` | "142 executed, 142 passed", run `45927284931` | 223 passed at run `47143810190` |
| `docs/specifications/M2/M2-ACCEPTANCE-CRITERIA.md` §4 | Gates 6–8 `PENDING CI` | Satisfied by runs `47143810190` / `46565668065` |
| `docs/specifications/M2/README.md` | "Implementation status: `BLOCKED`" | The kernel is implemented; the *spec lock* is still open |
| `docs/foundation/MIGRATION-MAP.md:15` | "AERON source changed: **None**" | 16 memory files + 7 test files were added |
| `docs/foundation/SECURITY-AND-LICENSING-REVIEW.md:104` | `RedactionFilter` has "3 static regexes" | 8 compiled regexes |
| `docs/milestones/M2-PREPARATION.md:9,12` | "Current session branch: `arena/e01239ac-aeron-core`"; "CI run `44538313577` is `SUCCESS` with 48/48 tests" | A different branch and a much older, smaller test run |
| `docs/foundation/D2-10-SPIKE-REPORT.md` | Ends at §9 | `main` has a newer §10 (runs through `46346515367`) |
| `docs/milestones/M1-APEX-VERIFICATION.md` | 5 × `PENDING OWNER APEX RUN` | Owner-verified results exist on PR #3 (APEX-01…05, zero `PENDING` rows on its head) |

---

## 7. Security assessment

### 7.1 What is genuinely strong

1. **Fail-closed by construction, not by convention.** Unapproved factor policy, unapproved vault policy, missing policy state, unknown action, stale policy version, malformed record — all deny. The desktop surface reports the real reason rather than faking success (`SecuritySurfaceTests.SecuritySurfaceIsHonestWhenTheKernelCouldNotBeConstructed`, `SecuritySurfaceReportsOwnerLockOutAndNeverFakesAnUnlock`).
2. **Audit-before-effect.** `ActionDispatcher` writes the audit record before the side effect and binds every permit to the preemption epoch.
3. **Approval binding.** `OperationBinding` V3 uses length-framed HMAC-SHA-256 over identity kind, action, id, target, policy version and exact parameter bytes; payload bytes are never stored, logged or displayed; the key is DPAPI-protected in production with a volatile fail-closed fallback; verification uses `CryptographicOperations.FixedTimeEquals`.
4. **Replay resistance.** Nonce consumed *before* signature verification; CAS `Approved→Consumed`; 64 KiB payload cap; 15 s–30 min bounded lifetime; approver trust registry; self-approval impossible.
5. **Tamper evidence.** 160-byte fixed audit records, SHA-256 chain, checkpoint comparison, unhealthy-latch, no auto-repair, and detail codes from a validated machine-code alphabet so free text and secrets cannot be structurally represented.
6. **Structural isolation.** Memory cannot reach the security kernel or contracts (architecture test). The desktop cannot touch SQLite, sockets or `HttpClient` directly. The dependency graph is acyclic and enforced.
7. **Secret hygiene.** Unconditional redaction before logging, config-level inline-secret rejection, `Documents`-folder refusal, current-user ACLs, and a CI hygiene scan of every tracked file.

### 7.2 Concrete weaknesses

| # | Weakness | Evidence | Impact |
|---|---|---|---|
| W1 | **The production posture is "everything Owner-only is unavailable."** `UnapprovedOwnerFactorPolicy` never authenticates; `UnapprovedVaultEncryptionPolicy` refuses storage. | `IdentityStores.cs:189`, `WindowsCredentialVault.cs:444`, `SecurityComposition.cs:79` | By design and honestly surfaced, but the product cannot be used for its stated purpose until `D2-01`/`D2-05`/`D2-06` are answered. |
| W2 | **Rollback resistance is not claimed.** The audit checkpoint is a 40-byte same-user file. | `SecurityKernel.cs:17-34`, `ProtectionLevel.WeakSameUser` | A same-user attacker can roll the ledger back. `D2-07` open. |
| W3 | **Approver trust and permission grants are in-process and volatile.** | `SecurityKernel.cs:188,196` | Restart loses grants and approvers; `D2-08` open (no cross-process exclusion). |
| W4 | **Agents run as the Owner Windows user.** No isolation mechanism exists. | `D2-04` UNRESOLVED | A compromised agent has the Owner's filesystem identity. |
| W5 | **Emergency stop cannot kill processes** and cannot reverse a started side effect. | `D2-09` UNRESOLVED; `M2-IMPLEMENTED-ARCHITECTURE.md` §4.7 | Emergency stop is a logical latch, not a containment boundary. |
| W6 | **Nugget read APIs do not exclude `secret`.** | `SqliteMemoryStore.cs:972,1017,1043,1101,1122` | Secret-classified nuggets are returned by search, browse, get-by-id and pinned listing. **Zero nugget tests exist.** |
| W7 | **Nugget sensitivity is an unenforced free string** (`low`/`med`/`high`) while facts use the `Sensitivity` enum (`Public`/`Personal`/`Secret`). | `Models.cs:13,161` | Two incompatible sensitivity vocabularies in one store; a nugget can be written with any string, including `secret`, and no contract governs it. |
| W8 | **Durable single-use across restart is unproven.** The restart test never consumes after restart. | `M2/ApprovalEngineTests.cs:271-289` | V-01/V-02 remain open; the strongest approval guarantee is unproven. |
| W9 | **No backup, no restore, no key custody.** | F-3 deferred; `D2-06` open | Total loss of a memory database is unrecoverable; `PHASE-1.1` warns against the removed restore path. |
| W10 | **Two policy engines and two authority components coexist**; `AuthorityState.cs` is wired into no production path (only its own test file touches it). | `PolicyDecisionEngine.cs:12` vs `SecurityPolicyEvaluator.cs:20` | Divergent policy semantics and dead security surface; a future change could plausibly touch the wrong one. |
| W11 | **The repository is public** while `D-M1-04` records a private-repository policy, and `main` has **no branch protection**, and **no PR in the project has ever received a review.** | GitHub API; `protected: false`; zero reviews on 11 PRs | Proprietary source is exposed; unreviewed changes merge without any human gate. |
| W12 | **Logical deletion is not erasure.** | `PHASE-1.1-MEMORY-REMEDIATION.md` | SQLite pages, WAL and any future backup retain deleted content. |

### 7.3 Licensing and third-party posture

`THIRD_PARTY_NOTICES.md` is accurate and complete for what is actually incorporated: Sir Thaddeus @ `845b50c9…` (Apache-2.0), with the licence bundled at `src/Aeron.Infrastructure/Memory/LICENSE-SIR-THADDEUS-APACHE-2.0.txt`, per-file attribution headers on every ported file, and an explicit statement that the embedding and LLM-client paths, `AutoMemoryExtractor`, model downloads and the PDF/Office readers were **excluded**. SearXNG (AGPL-3.0) is excluded; Kokoro/Piper/Whisper weights are excluded. **Unverified and still open:** the exact transitive `SQLitePCLRaw` set (no NuGet restore possible in the audit environment), the pinned `ModelContextProtocol` SDK version and licence, and `SmartReader`.

---

## 8. Outstanding blockers

### 8.1 Owner decisions blocking code

| ID | Decision | Blocks |
|---|---|---|
| `D2-01-T1` | TPM attestation trust anchors | Owner authentication |
| `D2-01-T2` | Credential-cleanup applicability | Owner authentication |
| `D2-02` | Owner secure recovery procedure | Recovery design |
| `D2-03` | Device identity and trust policy | Device authorisation |
| `D2-04` | Windows isolation between Owner and agents | Multi-agent runtime |
| `D2-05` | Vault envelope encryption and algorithm policy | Vault storage, memory at rest |
| `D2-06` | Vault key recovery and backup scope | Vault storage, backup/recovery |
| `D2-07` | Independently protected audit checkpoint | Audit rollback resistance |
| `D2-08` | Approval role separation / cross-process exclusion | Durable approvals, permissions |
| `D2-09` | Emergency-stop reach and irreversibility | Containment claims |
| `D2-10` | Secret-shaped material in state files and diagnostics | Foundation DB encryption |
| **`D2-11`** | **Memory and document at-rest encryption — PROPOSED, NOT CREATED** | Persistent memory |
| `OD-1`…`OD-13` | Foundation programme decisions (ADR-FOUND-001 Option C; OmniRoute endpoint + ₹0 allowlist; FTS5 vs hybrid; MCP SDK and SmartReader licences; ₹0 STT/TTS provider; sandbox spike; Playwright) | M3 onward |
| `ADR-FOUND-001` | Option C — **PROPOSED, not confirmed** | Selective adoption |
| Spec lock + `M2 BUILD` | The M2 spec pack is still `PROPOSED / OWNER REVIEW REQUIRED` | Any further M2/M3 work |
| `U-8` originals, `ADR-AUTH-001..003` canonical wording | `UNRESOLVED`; H1–H4 never independently verifiable by Arena | Governance completeness |

### 8.2 Engineering / repository blockers (no Owner decision needed)

| # | Blocker | Consequence |
|---|---|---|
| B1 | **`main` and this branch have diverged** (33 ahead / 34 behind) with **two files modified on both sides**. | Any merge conflicts. Until reconciled there is no single authoritative tree, and the S0.3 prototype on `main` validates branch code it does not contain. |
| B2 | **PR #3 (close-to-tray fix + owner APEX evidence) is unmerged** and 61 commits behind `main`. | The five `AT-M1-APEX` rows on this branch still read `PENDING OWNER APEX RUN`; the tray defect fix is absent from the merged tree. |
| B3 | **PR #1 is `dirty`** and 63 behind `main`; **PR #8 is a draft whose head is this branch's HEAD**. | The PR queue is noise; a future agent may re-open work that already exists. |
| B4 | **PR #1 and PR #3 also diverge from `main` in `docs/milestones/M1-APEX-VERIFICATION.md`** and `src/Aeron.Desktop/MainWindow.xaml.cs`. | Merging both requires a deliberate, ordered sequence, not a bulk merge. |
| B5 | **Nugget secret exclusion and the sensitivity-vocabulary split are unfixed and untested** (W6, W7). | A latent secret-exposure path inside the memory subsystem. |
| B6 | **Durable single-use across restart is unproven** (W8). | The kernel's strongest claim is unbacked by a test. |
| B7 | **No branch protection and no reviews on any PR** (W11). | No quality gate on merges; the CI gate is the only gate. |
| B8 | **No backup/restore path at all**, and the previously attempted one is explicitly marked unsafe (W9). | No recovery capability; a real risk the moment memory becomes persistent. |
| B9 | **Documentation drift in ten places** (§6.3). | Any agent or engineer reading the repo is misinformed about milestone, test counts, and design status. |
| B10 | **Native SQLite is a process-wide singleton.** | The S0.3 X-01 test proves *one* SQLite3MC engine can serve both the unkeyed foundation DB and a keyed memory DB in one process — but only for the candidate build; it does not prove the same for a production build of the foundation's own `e_sqlite3`. Any design that needs both an encrypted memory store and the unkeyed foundation DB in one process must settle this explicitly. |

---

## 9. Technical risks

| # | Risk | Likelihood | Impact | Mitigation / owner decision |
|---|---|---|---|---|
| R1 | **Divergent-branch merge conflict** in `D2-10-SPIKE-REPORT.md` (53-line §10 present only on `main`) and `d2-10-spike-windows.yml` (different path roots: `spikes/d2-10-sqlcipher/**` vs `prototypes/d2-10-sqlcite3mc/**`, and different trigger branches) | High | High | Reconcile deliberately; keep one canonical spike path; do not bulk-merge. |
| R2 | **The S0.2 evidence sets disagree.** This branch (run `46287766779`): SQLite3MC 44 pass / 1 fail / 1 partial, SQLCipher 40 pass / 5 fail / 1 partial. `main` (run `46346515367`): SQLite3MC 49/49, SQLCipher 44/49. Same candidates, different builds, different harness revisions and different work paths. | Certain | Medium | Treat `main`'s `46346515367` as the later evidence; the branch's §10 absence is a merge artefact. |
| R3 | **S0.3 validates branch code it does not contain.** The prototype fetched `c8c9dc1` by SHA because `main` lacks the memory source. | Certain | High | Merge the memory code into `main` (or merge `main` into the integration branch) **before** any D2-11 decision is taken on S0.3 evidence. |
| R4 | **SQLCipher leaks plaintext into sorter spill files** (S-09a/S-09f fail in 5/5 runs) and **writes the database on dispose** (R-01/R-07). | High (if SQLCipher chosen) | High | `D2-10-SPIKE-COMPARISON-AND-MAINTENANCE.md` already ranks SQLite3MC ahead; this is now the dominant technical argument for that choice. |
| R5 | **`Password=` keyword unsupported** by both candidates in the spike build (S-05c). | High | Medium | Any production path must use an explicit `PRAGMA key` wrapper. Note `main`'s later run passes S-05c for both using candidate-specific provider identity — the constraint is build-dependent, not absolute. |
| R6 | **Native codec diagnostics reach native stderr**, outside the managed redacting logger. | Medium | Medium | Must route or suppress native stderr before any production use. Untested for either candidate. |
| R7 | **Build reproducibility is path- and image-dependent**, not arbitrary-environment reproducible; toolchain pins are runner-default and unsigned, no SBOM/attestation. | Medium | Medium | Treat the native artefact as untrusted until signed; pin and verify by hash per build (S0.3 does assert the SHA-256 per run). |
| R8 | **Nugget secret exposure (W6/W7)** becomes exploitable the moment memory persistence is enabled. | Medium | High | Fix before `D2-11`; add nugget tests. |
| R9 | **Enabling persistent memory without a backup/restore design** (W9, B8) creates an unrecoverable store. | Medium | High | `D2-06` must be answered before `D2-11` implementation starts, not after. |
| R10 | **Unproven durable single-use (W8)** undermines the approval guarantee that all later tool execution will depend on. | Medium | High | Add the restart-consume test (V-01/V-02) before M7 tools. |
| R11 | **Two live policy engines + dead `AuthorityState` surface** invites a change to the wrong component. | Medium | High | Reconcile or explicitly quarantine with an architecture test. |
| R12 | **Public repository + no branch protection + zero reviews** means an unreviewed commit can become `main`. | Medium | High | Make the repo private per `D-M1-04`; enable required checks and at least one required review. |
| R13 | **APEX runtime verification is not recorded in the merged tree.** Every M1 claim is code-level only. | Medium | Medium | Merge PR #3's APEX results (`AT-M1-APEX-01…05`, all five non-`PENDING` on its head). |
| R14 | **Zero-concurrency coverage for the memory store** (no `Task.WhenAll`, no parallel writers/readers in `MemoryStoreTests`/`MemoryServiceTests`/`DocumentStoreTests`); S0.3's I-12 concurrency check only exists on `main`. | Medium | Medium | Add concurrency tests once memory is a supported feature. |
| R15 | **No DPI-awareness configuration** in the WPF host. | Low | Medium | Decide `ApplicationHighDpiMode` explicitly; AT-M1-APEX-01 checks DPI clarity. |
| R16 | **Approver trust and permissions are volatile** — a restart silently drops them. | Low | Medium | `D2-08`; persists the Owner experience. |
| R17 | **No CI gate blocks the D2-10/D2-11 approval.** The spike workflows are explicitly non-production and not release gates, and nothing prevents someone enabling a file-backed memory mode without an Owner decision. | Low | High | Add an architecture/architecture-test assertion that no file-backed memory mode exists until `D2-11` is resolved. |
| R18 | **Unverified transitive dependency licences** (`SQLitePCLRaw` set, MCP SDK, SmartReader). | Low | Medium | Restore in a Windows environment and capture the resolved graph. |

---

## 10. Dependency-aware implementation roadmap

Ordered by the Season 2 priority list, with the true technical dependencies made explicit. Each stage names its entry gate — **no stage may start before its gate is met.**

```
STAGE 0  Repository & specification recovery        ← no dependencies (start here)
   │      reconcile branches · land PR #3 APEX · purge stale PRs · fix doc drift
   │      create D2-11 entry · lock the M2 spec pack
   ▼
STAGE 1  Memory foundation & data security           ← needs Stage 0 (single tree + D2-10/D2-11)
   │      fix nugget secret exclusion · unify sensitivity vocabulary
   │      V-01/V-02 restart-consume proof · backup/restore design
   │      THEN: file-backed encrypted memory behind D2-11
   ▼
STAGE 2  Windows application foundation             ← needs Stage 0 (PR #3 close-to-tray + DPI decision)
   │      single-instance hardening · per-monitor DPI · tray/Explorer-restart edge cases
   ▼
STAGE 3  AI orchestration (remote-only gateway)      ← needs Stage 1 (D2-10/D2-11) + OD-3 + Stage 2
   │      Aeron.Gateway · OmniRoute CLIENT_API · ₹0 allowlist · provider abstraction
   │      egress guard · quota fail-closed pause/queue
   ▼
STAGE 4  Multi-agent execution                       ← needs Stage 3 (M4 slice) + Stage 1 (M5 memory)
   │      Aeron.Agents · delegation · message bus · result verification
   │      (Stage 5 tools need this: agents must exist to exercise the approval rail)
   ▼
STAGE 5  Permission-controlled tools                 ← needs Stage 4 + OD-7 (MCP licence) + Stage 2
   │      Aeron.Execution · compiled tool registry · allowlisted environment builder
   │      path policy · command policy · Windows sandbox spike (OD-9)
   ▼
STAGE 6  Voice interaction                           ← needs Stage 3 + OD-11 (₹0 remote STT/TTS)
   │      remote STT/TTS · wake word · push-to-talk · voice-gated approvals
   ▼
STAGE 7  Desktop interface                           ← needs Stages 3–6
   │      chat surface · voice controls · system monitoring · settings
   │      Command Centre · identity spec for black/cyan/silver
   ▼
STAGE 8  Device integration                          ← needs D2-03 + Stage 4
   ▼
STAGE 9  Comprehensive testing & release             ← needs all of the above
          adversarial suite · soak · installer (M11) · v1.0
```

**Notes on the ordering, and where it deviates from the brief:**

- **Stage 0 is not optional and is currently undone.** The brief lists "repository and specification recovery" first; the evidence shows this is genuinely the blocking stage — two unmerged trees, three unmerged PRs, an unmerged draft whose head *is* the current branch, and ten pieces of false documentation.
- **Stage 1 must precede Stage 3 in practice, even though "memory" and "AI orchestration" are separate brief items.** The gateway will write to memory, and memory-at-rest cannot be designed until `D2-10`/`D2-11` are answered; a gateway built before that would produce plaintext long-term memory by accident.
- **Stage 4 must precede Stage 5.** The approval rail is built and tested, but it can only be *exercised* by real agents and real tools. Building a tool runner before an agent runtime would produce a rail with no traffic — and the D2-08/D2-09 weaknesses would go unnoticed until the tools exist.
- **Stage 2 is cheap and unblocked** and can be executed in parallel with Stage 1's nugget/V-01 work once Stage 0 lands.
- **Stage 9 cannot be compressed.** The v1.0 gate needs an adversarial suite against a real gateway, real agents and real tools.

---

## 11. Recommended next development task

> **Do not begin implementation until the Owner has reviewed this audit.**
> The recommendation below is the *first* task after that review. It is a **repository-and-decision** task, not a feature.

### Recommended task — **R0: Reconcile the AERON branch topology and rebase the decision register onto reality**

**Why this and not a feature.** Every subsystem that follows depends on it. A build agent that starts at Stage 3 (the gateway) on the current tree would: build against a `main` that has no memory subsystem; consume a spike report that is missing its own newest §10; and inherit a security kernel whose durable-approval guarantee has never been proven across a restart. Reconciling first costs one bounded pass and removes all three hazards.

**Scope (all read-only-safe; the Owner authorises the merges):**

1. **Decide the canonical line.** `main` (`149c80f`) plus the memory subsystem, or the integration branch (`ea7b46d`) plus `main`'s S0.3. Recommended: **make `main` the trunk and bring the memory subsystem and the 11 foundation documents onto it**, because `main` already carries the newer S0.2 evidence, the S0.3 prototype, and the two extra workflows.
2. **Resolve the two conflicting files by hand, not by taking either side wholesale:**
   - `docs/foundation/D2-10-SPIKE-REPORT.md` — keep `main`'s §10 (runs through `46346515367`, SQLite3MC 49/49) **and** append this branch's §1–§9, which are the same S0/S0.2 lineage; reconcile the two S0.2 result sets explicitly rather than silently overwriting.
   - `.github/workflows/d2-10-spike-windows.yml` — pick **one** canonical spike path (`spikes/d2-10-sqlcipher/` vs `prototypes/d2-10-sqlcite3mc/`) and **one** trigger branch (`arena/**` rather than a single hard-coded branch, so the workflow stops rotting when branches are renamed). Keep `d2-10-s0.3-windows.yml` and `d2-10-repro-windows.yml` from `main`.
3. **Land PR #3's close-to-tray fix** (`857b320`, `mergeable_state: clean`) and its owner-verified `AT-M1-APEX-01…05` results — on PR #3's head the APEX table has **zero** `PENDING OWNER APEX RUN` rows (APEX-01 `VERIFIED (owner run)`, APEX-02/03/05 `PASS`, APEX-04 `PASS WITH OWNER-ACCEPTED DEVIATION`, working set ≈ 280 MB against a 120 MB target) — so the merged tree stops claiming five pending rows. Merge **PR #3 before PR #1**, because PR #1 also touches `MainWindow.xaml.cs` and the APEX table.
4. **Retire the stale PR queue:** PR #1 (superseded by the merged M1 + M2 work) and PR #8 (draft whose content is already merged or superseded) should be closed with a pointer to their successors, not left to rot as `dirty`.
5. **Open `D2-11` in `docs/specifications/M2/M2-DECISION-REGISTER.md`** as a real register entry (memory and document at-rest encryption), carrying `OD-1`…`OD-8` from `D2-10-DATA-PROTECTION-PROPOSAL.md` — creating it is an Owner act, and today the register has **zero** `D2-11` occurrences while three documents reference it as pending.
6. **Correct the ten drifted documentation items** in §6.3, and add one line to `M2-ACCEPTANCE-CRITERIA.md` §4 recording that gates 6–8 are satisfied by run `47143810190` (223 passed, 0 failed, 5 assemblies) and that gate 9 (APEX) is satisfied only via PR #3 once merged.
7. **Harden the repository gate (W11/R12):** make the repository private per `D-M1-04`, and enable required status checks with at least one required review on `main`.

**Files that will need modification (exact):**

```
docs/foundation/D2-10-SPIKE-REPORT.md                              (manual conflict resolution)
.github/workflows/d2-10-spike-windows.yml                          (canonical path + arena/** trigger)
.github/workflows/d2-10-s0.3-windows.yml                           (restore from main)
.github/workflows/d2-10-repro-windows.yml                          (restore from main)
docs/foundation/S0.3-SQLITE3MC-INTEGRATION-REPORT.md               (restore from main)
docs/foundation/S0.3-AUDIT-AND-PLAN.md                             (restore from main)
src/Aeron.Desktop/MainWindow.xaml.cs                               (PR #3 close-to-tray fix)
tests/Aeron.Desktop.Tests/DesktopTests.cs                          (PR #3: 2 new tests incl. STA-thread WPF close event)
docs/milestones/M1-APEX-VERIFICATION.md                            (PR #3 owner APEX results for AT-M1-APEX-01…05)
docs/specifications/M2/M2-DECISION-REGISTER.md                     (create the D2-11 entry; close D2-01-T1/T2 refs)
docs/specifications/M2/M2-ACCEPTANCE-CRITERIA.md                    (gates 6-8 -> satisfied, cite run 47143810190)
docs/milestones/M2-BUILD-PROGRESS.md                                (142 -> 223; new CI run)
docs/foundation/AERON-FOUNDATION-ROADMAP.md                         (142 -> 223; M2 status wording)
docs/foundation/MIGRATION-MAP.md                                   ("AERON source changed: None" -> corrected)
docs/foundation/SECURITY-AND-LICENSING-REVIEW.md                   (I12 "3 static regexes" -> 8; V-01/V-02 status)
README.md                                                           (Current Milestone)
docs/milestones/M2-PREPARATION.md                                  (stale session-branch pointer and 48/48 test figure)
```

**Tests required to validate R0:**

| # | Test | Where | Gate |
|---|---|---|---|
| T1 | `dotnet build Aeron.sln -c Release --no-restore -warnaserror` | CI step 8 (Build solution, Release, warnings as errors) | 0 warnings, 0 errors |
| T2 | `dotnet test Aeron.sln -c Release --no-build` → exactly 5 TRX assemblies, 0 failures, `Aeron.Security.Tests` ≥ 60, total ≥ 110 | CI step 9 (Execute automated test suites) | 223/223 expected after PR #3's two new desktop facts → 225 |
| T3 | `ArchitectureTests.ModuleBoundaries_...` — still exactly 10 `.csproj`, TFMs `net10.0`/`net10.0-windows`, acyclic graph | `tests/Aeron.Architecture.Tests/ArchitectureTests.cs` | pass |
| T4 | `MemoryIsolationArchitectureTests` (2 facts) — memory isolation survives the merge | `tests/Aeron.Architecture.Tests/MemoryIsolationArchitectureTests.cs` | pass |
| T5 | PR #3's `MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive` (STA thread) and `ViewModel_RepeatedHideRestoreCyclesKeepProcessRunningAndNoDuplicateIcons` | `tests/Aeron.Desktop.Tests/DesktopTests.cs` | pass; X hides, does not exit |
| T6 | `scripts/verify-repo-hygiene.ps1` — 0 violations, all 16 required governance files present | CI step 5 | pass |
| T7 | `scripts/measure-apex-m1.ps1 -SelfTest` | CI step 6 (Verify APEX resource measurement helper counter logic) | pass |
| T8 | Spike workflow still runs on the canonical path and its trigger still fires | `.github/workflows/d2-10-spike-windows.yml` | job starts; result recorded |
| T9 | Owner APEX re-verification on the merged tree (AT-M1-APEX-01…05) | manual on the reference host | results recorded in `M1-APEX-VERIFICATION.md`, not `PENDING` |

**Definition of done for R0:** one canonical branch contains the memory subsystem **and** the S0.2/S0.3 evidence **and** the owner APEX results; `main` is protected and private; `D2-11` exists as a register entry; the ten documentation drifts are corrected; the CI gate is green at ≥ 225 tests with no PR in the queue that is `dirty` or stale.

**Explicitly deferred to R1 (not part of R0):** nugget secret exclusion, the sensitivity-vocabulary unification, the V-01/V-02 restart-consume proof, and any file-backed memory mode. R0 must not enable persistence.

---

## 12. Objective acceptance criteria

### 12.1 For this audit (met)

| # | Criterion | Status |
|---|---|---|
| A1 | Every branch and PR state recovered from authoritative GitHub API, not from local notes | MET |
| A2 | Every COMPLETE claim carries file paths, implementation detail, test names, commit refs and CI run IDs | MET |
| A3 | No subsystem marked COMPLETE on documentation alone | MET — §4 shows e.g. "Memory deletion" PARTIALLY COMPLETE despite a remediation document |
| A4 | No completion percentage invented | MET — §1 uses stage language only |
| A5 | Unavailable information reported honestly | MET — §2.6 lists all five limits |
| A6 | No secrets exposed | MET — no credential values appear; only pattern names and file paths |
| A7 | No file modified other than this document; no commit, branch, issue, PR, merge or configuration change | MET |
| A8 | All seven audit areas (A–G) assessed with the required status vocabulary | MET — §4 |
| A9 | Branch-name discrepancy from the brief recorded | MET — recorded in the preamble block above §1 |
| A10 | Roadmap is dependency-aware and maps to the stated priority order | MET — §10 |

### 12.2 For the recommended next task (R0) — the gate the Owner should apply

| # | Criterion | How it is checked |
|---|---|---|
| R0-1 | Exactly one branch is canonical for AERON development | `git ls-remote --heads` shows a single active line; the other is archived |
| R0-2 | The canonical branch contains **both** `src/Aeron.Infrastructure/Memory/**` and `docs/foundation/S0.3-*.md` | `git ls-tree` on the canonical head |
| R0-3 | `git diff main..HEAD` between the canonical branch and `main` shows **no** memory, spike or S0.3 file | `git diff --name-only` |
| R0-4 | `D2-10-SPIKE-REPORT.md` contains both the §1–§9 lineage and the newer §10 evidence, with no silent overwrite | file read |
| R0-5 | Exactly one canonical spike path and one trigger glob (`arena/**`) | `grep -n 'paths:\|branches:' .github/workflows/d2-10-spike-windows.yml` |
| R0-6 | PR #3's close-to-tray fix is in the canonical tree | `grep -n '!_viewModel.IsExplicitExitInProgress && _viewModel.CloseToTray' src/Aeron.Desktop/MainWindow.xaml.cs` returns a hit (it does not on the pre-merge tree) |
| R0-7 | X hides to tray and does **not** exit; explicit Exit performs full shutdown | PR #3's `MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive` + `ViewModel_RepeatedHideRestoreCycles...` pass |
| R0-8 | `M1-APEX-VERIFICATION.md` contains zero occurrences of `PENDING OWNER APEX RUN` | `grep -c` returns 0 |
| R0-9 | `M2-DECISION-REGISTER.md` contains a `D2-11` entry | `grep -c 'D2-11'` ≥ 1 |
| R0-10 | CI green on the canonical head: 5 assemblies, 0 failures, security ≥ 60, total ≥ 110 (expected 225) | run annotation `TotalPassed=… \| Failed=0` |
| R0-11 | Every test in §11's T1–T9 table passes on the canonical tree | CI |
| R0-12 | `README.md`, `AERON-FOUNDATION-ROADMAP.md`, `M2-BUILD-PROGRESS.md`, `M2-ACCEPTANCE-CRITERIA.md`, `MIGRATION-MAP.md`, `SECURITY-AND-LICENSING-REVIEW.md`, `M2-PREPARATION.md` no longer contain the claims listed in §6.3 | `grep` per file |
| R0-13 | Repository is private and `main` requires the CI check and at least one review | GitHub API: `private == true`; `protected == true` |
| R0-14 | PR #1 and PR #8 are closed with a pointer to their successors | PR list shows no stale `dirty` PR |
| R0-15 | No file-backed memory mode exists in the tree | `grep -n 'FileBacked' src/Aeron.Infrastructure/Memory/MemoryOptions.cs` → no match |
| R0-16 | `dotnet build` produces zero warnings with `-warnaserror` | CI step 8 |

### 12.3 For the next milestone after R0 (R1 — memory & data security), for planning only

| # | Criterion |
|---|---|
| R1-1 | No nugget read path returns a `secret`-sensitivity item; one sensitivity vocabulary governs the whole store; every nugget path has a test |
| R1-2 | A test proves an approval is **consumed exactly once across a process restart** (V-01/V-02) |
| R1-3 | `D2-06` (key custody and backup scope) and `D2-11` are resolved and recorded before any file-backed mode is added |
| R1-4 | A backup and a restore exist, are encrypted, and are proven by a test that restores into a fresh store and re-derives FTS5 content |
| R1-5 | The memory store passes a concurrency test (parallel readers/writers) with `integrity_check = ok` |
| R1-6 | `MemoryStorageMode.FileBacked` exists only when `D2-11` is RESOLVED, and an architecture test fails if it appears earlier |

### 12.4 Final report

**Repository health.** *Structurally sound, operationally unmanaged.* The code is clean, consistently styled, dependency-acyclic, architecture-tested (9 facts), and green on Windows CI at 223 tests with every declared gate exceeded and none weakened. But the repository is **public despite a private-repository policy**, `main` has **no branch protection**, and **none of the 11 pull requests has ever received a review** — zero reviews, zero inline comments, one issue comment in the project's entire history. The two active lines have **diverged by 33/34 commits** with two doubly-modified files, three pull requests are stale or `dirty`, and a draft PR (#8) points at the current branch's own head. Ten documentation items now state false facts about milestone status, test counts and design status.

**Current development stage.** *Season 2 Mission 01, at the recovery stage — one full milestone behind the Season 2 framing.* The M1 native Windows foundation and the M2 production security kernel are implemented and CI-verified but **not Owner-accepted** (10 register entries open; five APEX runtime rows unrecorded in the merged tree). A memory subsystem exists as a **correct, isolated, thoroughly tested prototype that is switched off in production**. Everything the Season 2 brief calls the Season 2 product — AI orchestration, multi-agent execution, permission-controlled tools, voice, device integration, the cinematic chat interface — **does not exist in any form**: there is no `HttpClient`, no socket, no provider code, no chat UI, and no voice code anywhere in `src/`.

**Critical blockers.**
1. `D2-10` UNRESOLVED and **`D2-11` never created** → memory at rest has no decision, so persistent memory cannot be enabled.
2. `D2-01-T1`/`D2-01-T2` and `D2-02`…`D2-09` UNRESOLVED → the Owner cannot authenticate, the vault cannot store, the audit chain cannot resist rollback, approvers and permissions cannot survive a restart, agents cannot be isolated, and emergency stop cannot kill processes.
3. Branch divergence (B1) → no single authoritative tree; `main`'s S0.3 prototype validates branch code that `main` does not contain.
4. PR #3 unmerged (B2) → the tray fix and all five owner APEX results are absent from the merged tree.
5. No branch protection, no reviews, public repository (W11/R12) → proprietary code is exposed and unreviewed changes can land.

**Most important outstanding work.** *Reconcile the repository and the decision register* — one canonical branch containing both the memory subsystem and the S0.2/S0.3 evidence; PR #3's fix and the owner APEX results landed; `D2-11` created; the ten documentation drifts corrected; the repository made private and `main` protected. Immediately after that: **close the three genuine engineering defects in the delivered code** — nugget secret exclusion and the split sensitivity vocabulary (W6/W7), the unproven durable single-use approval across restart (W8/V-01/V-02), and the total absence of backup/restore (W9).

**Recommended first implementation task.** **R0 — Reconcile the branch topology and rebase the decision register onto reality** (§11): canonicalise the tree, hand-resolve `D2-10-SPIKE-REPORT.md` and `d2-10-spike-windows.yml`, land PR #3 and the APEX evidence, open the `D2-11` entry, purge the stale PR queue, correct the ten documentation drifts, and make the repository private with protected `main`. It must **not** enable persistent memory.

**Exact files that will need modification** — 17 paths, enumerated in §11.

**Tests required to validate it** — T1–T9 in §11 (build with `-warnaserror`; 5 TRX assemblies, 0 failures, security ≥ 60, total ≥ 110, expected 225 after PR #3's two new desktop facts; the 10-`.csproj` and memory-isolation architecture assertions; PR #3's STA-thread WPF close-event and repeated hide/restore tests; the hygiene scan and APEX counter self-test; the spike workflow still firing on the canonical path; and an owner APEX re-verification recorded against the merged tree).

---

*AERON — Build for reliability. Engineer for intelligence. Protect the owner.*

*Audit performed read-only. The only file written is this document. No commit, branch, pull request, issue, merge, package installation or configuration change was made; OmniRoute was not touched; no secret was exposed.*
