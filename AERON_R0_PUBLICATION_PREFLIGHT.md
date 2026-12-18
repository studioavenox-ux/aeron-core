# AERON — Season 2
# Mission 03: R0 Final Publication Preflight

**Repository:** `studioavenox-ux/aeron-core`
**Canonical branch:** `arena/r0-integration`
**Local HEAD at time of writing:** the tip of `arena/r0-integration` — this document's own
commit, whose parent is `ff16d1b2f84736c1b1620fd01935446a8f81cdae`
**Preflight date:** 2026-12-05
**Mission status:** ✅ Preflight complete · ⛔ **Nothing published — awaiting explicit Owner authorisation**

> ### ⚠️ STATUS UPDATE — 2026-12-06 — PUBLICATION HAS NOW EXECUTED
>
> The Owner authorised publication after this preflight was written. `arena/r0-integration`
> is **now published** at `111cc65b0692f9d76f296fd598e18ca02a0e7aec` and the required check
> **`AERON Windows CI`** (run `47542385079`) is **green at 225 passed / 0 failed, 17/17 steps**.
>
> **Read [`AERON_R0_PUBLICATION_REPORT.md`](AERON_R0_PUBLICATION_REPORT.md) for the
> authoritative post-publication state.** The statements below that say "no CI run",
> "awaiting authorisation", "cannot be satisfied" or "not executed" were true when this
> preflight was written and are **superseded** by the publication report. The preflight is
> retained unchanged as the pre-publication record and for its executed-command evidence.

---

## 0. Scope, authorisation state and what this document is

This mission is **read-only with respect to GitHub**. It verifies the canonical branch, resolves
the one factual discrepancy left open by Mission 02, reconciles the sixteen R0 acceptance
criteria against the rebuilt branch and the live remote, and **prepares** — but does **not
execute** — the publication command and the governance changes.

### 0.1 Actions taken by this mission

| # | Action | Result |
|---|---|---|
| 1 | Added the definitive merge-base determination to `AERON_R0_STABILISATION_REPORT.md` §1.1 | One current fact established; the contradictory historical reading demoted to an explanation |
| 2 | Created this preflight document | New deliverable |
| 3 | Committed both to `arena/r0-integration` | Clean tree at the new HEAD |

### 0.2 Actions **not** taken (and why)

| Forbidden action | Status | Reason |
|---|---|---|
| `git push` of any kind | **NOT PERFORMED** | Owner authorisation not given; the mission explicitly forbids it |
| Merge into `main` | **NOT PERFORMED** | Owner authorisation not given; `main` is byte-identical to `origin/main` at `149c80f` |
| Force-push | **NOT PERFORMED** | Forbidden unconditionally |
| Branch deletion (incl. `r0-recovery-snapshot`) | **NOT PERFORMED** | Owner authorisation not given; the safety branch is retained deliberately |
| PR closure (#1, #3, #8) | **NOT PERFORMED** | Owner authorisation not given; recommendations only (§9.4) |
| Repository visibility → Private | **NOT PERFORMED** | Owner authorisation not given; plan only (§9.2) |
| `main` protection / required checks / review rules | **NOT PERFORMED** | Owner authorisation not given; plan only (§9.3) |
| Persistent memory activation | **NOT PERFORMED** | Out of scope for R0 by design (§8.3) |
| OmniRoute modification | **NOT PERFORMED** | Never in scope; verified untouched (§8.4) |
| AI-provider / voice / next-phase implementation | **NOT PERFORMED** | R0 gate not yet closed (§10) |
| `dotnet build` / `dotnet test` | **NOT POSSIBLE** | No .NET SDK and no PowerShell in this environment — see §8.5 |

### 0.3 The one fact this mission changed

`AERON_R0_STABILISATION_REPORT.md` §1.1 previously recorded the merge base as `33bbd6a` while the
Mission 01 audit and earlier working notes carried `c8c9dc1`. Mission 03 settled this
**permanently and with reproducible commands**. See §3.

---

## 1. Final branch verification

### 1.1 Branch identity

| Property | Value | Command |
|---|---|---|
| Branch name | `arena/r0-integration` | `git rev-parse --abbrev-ref HEAD` |
| HEAD SHA | **the tip of `arena/r0-integration`** — this document's own commit, parent `ff16d1b2f84736c1b1620fd01935446a8f81cdae`. Resolve with `git rev-parse HEAD`. |
| Commit count ahead of `origin/main` | **45** | `git rev-list --left-right --count origin/main...HEAD` → `0  45` |
| Commit count behind `origin/main` | **0** | same command — `origin/main` is **fully contained** |
| `origin/main` is an ancestor of HEAD | **YES** | `git merge-base --is-ancestor origin/main HEAD` → exit 0 |
| Merge-forward into `main` is possible | **YES, fast-forward** | no history rewrite, no conflict replay |
| Tree SHA | the tree at the parent commit `ff16d1b` is `1a268b24f2f86e56ea689cbc5a8a6983e2f8d3fa` — the byte-exact match with the recovery snapshot (§2.1). This preflight commit adds exactly **one** file and modifies **one**. Resolve the tip with `git rev-parse HEAD^{tree}` |
| Tracked files | **235** at the tip (234 at the parent `ff16d1b`, plus this preflight document) | `git ls-tree -r --name-only HEAD \| wc -l` |

### 1.2 Relationship with `main`

```
origin/main  149c80f  ──────────────────────────────►  (unchanged, byte-identical to local main)
                 │
                 └── 33bbd6a ── … main line … ── 149c80f
                                   │
33bbd6a ── … development line … ── ea7b46d ── 7432556 (merge main) ── 6b3974c (merge PR #3)
                                     ── 5bd8355 (D2-11) ── 49efe4b (docs) ── f31948f (audit)
                                     ── ff16d1b (stabilisation report) ── <Mission 03 HEAD>
```

* `main` was **not modified**. Local `main` and `origin/main` are both `149c80fd8a6833923172468bc90256cd624836c5`.
* `origin/main` is an **ancestor** of the canonical branch — the canonical branch can be
  fast-forwarded into `main` at the Owner's discretion with no conflict resolution required.
* Nothing was force-pushed, rebased, or rewritten to produce this relationship.

### 1.3 All R0 implementation commits

The six Mission 02 commits, rebuilt after the environment re-clone incident (§4):

| # | SHA | Subject | Type |
|---|---|---|---|
| 1 | `7432556252f2cca65339833fdacd4eee010bae03` | Merge `origin/main` into `arena/r0-integration` (R0 branch reconciliation) | merge (2 parents) |
| 2 | `6b3974c978021e5d0bf10cb536929227e854db61` | Merge PR #3 (`fix/m1-tray-lifecycle`) into `arena/r0-integration` (R0) | merge (2 parents) |
| 3 | `5bd835546405b10751da0e747472bff5e281e4c3` | `docs(m2)`: open the missing `D2-11` register entry (R0) | commit |
| 4 | `49efe4b9765ce010bbc90b28803cc7cc3ab0ad21` | `docs`: reconcile documentation with the implemented state (R0) | commit |
| 5 | `f31948f0b23ae0cb3a0d1e60f59fb06d1a7feabe` | `docs`: add the Season 2 Mission 01 technical audit | commit |
| 6 | `ff16d1b2f84736c1b1620fd01935446a8f81cdae` | `docs`: add the R0 stabilisation report | commit |
| **7** | *(this document's own commit)* | `docs`: add the R0 publication preflight + definitive merge-base determination | commit |

Merge #1 resolved **two add/add conflicts** by hand (§4.2 of the stabilisation report).
Merge #2 was clean, **zero conflicts**.

### 1.4 Unintended files / uncommitted changes

| Check | Result |
|---|---|
| Working tree at the start of Mission 03 | **1 modified file**, intended: `AERON_R0_STABILISATION_REPORT.md` |
| Untracked files | **0** |
| Staged-but-uncommitted changes | **0** (other than the intended amendment) |
| Files changed by the six R0 commits under `src/` | **2** — `src/Aeron.Desktop/MainWindow.xaml.cs` (13 lines), `src/Aeron.Infrastructure/Memory/MemoryOptions.cs` (1 comment line) |
| Unrelated changes introduced by R0 | **0** — the full `git diff ea7b46d..HEAD -- src/` is 10 insertions / 5 deletions, all in the close-to-tray fix and a doc-comment |
| Unrelated changes introduced by Mission 03 | **0** — this document plus the merge-base subsection of the stabilisation report |
| `main` modified | **NO** — `149c80f` before and after |

### 1.5 Local branch set

| Branch | Tip | Role | Action taken this mission |
|---|---|---|---|
| `arena/r0-integration` | *(this document's commit)* | **Canonical.** All R0 work. | 1 commit added |
| `arena/68a93c3b-aeron-core` | was `ea7b46d`, now **the same commit as `arena/r0-integration`** | Arena session-tracking branch, created at session start from the same base | **fast-forwarded** to the canonical HEAD (strict fast-forward, `ea7b46d` is an ancestor — no rewrite) |
| `main` | `149c80f` | Unchanged trunk | none |
| `r0-recovery-snapshot` | `8e9f404` | Safety copy of all 51 surviving R0 files after the re-clone incident | none — **retained, not deleted** |

> The fast-forward of `arena/68a93c3b-aeron-core` is a **local pointer move only**. Nothing was
> pushed, and no ref on the remote was touched.

---

## 2. Commit preservation evidence

### 2.1 The environment re-clone incident (2026-12-05 16:13 UTC)

The environment re-cloned the repository between Mission 02 and Mission 03, replacing `.git`
entirely. The six original Mission 02 commits — `2680b0a`, `f8d0b9c`, `c556bcc`, `0b32cf4`,
`c1c8b00`, `c95f0bf` — and their Git objects were destroyed. `git fsck` found no recoverable
dangling commits and there was no alternates file.

**All 51 affected files survived in the working tree.** Recovery proceeded from the surviving
files, not from object recovery.

| Evidence | Value |
|---|---|
| Recovery snapshot branch | `r0-recovery-snapshot` @ `8e9f404cf6260e19198697a3eb9fbfd232de6ec8` |
| Files secured in the snapshot | **51** (`git show --stat 8e9f404` → `51 files changed, 9516 insertions(+), 65 deletions(-)`) |
| Rebuilt HEAD tree at `ff16d1b` (the last commit before this preflight) | `1a268b24f2f86e56ea689cbc5a8a6983e2f8d3fa` |
| Recovery snapshot tree | `1a268b24f2f86e56ea689cbc5a8a6983e2f8d3fa` |
| **Trees identical?** | **YES — byte-exact** |
| Files in both trees | **234** — this preflight commit then adds one file, `AERON_R0_PUBLICATION_PREFLIGHT.md`, and amends `AERON_R0_STABILISATION_REPORT.md` |
| SHA-256 of the two hand-resolved conflict files | recorded in the stabilisation report §3.5 |

The rebuilt branch and the recovery snapshot are therefore **provably equivalent**: they describe
the same tree, reachable by two different commit graphs. The destroyed SHAs now appear in the
repository **only** in the historical incident table of the stabilisation report; they are not
cited anywhere as current facts.

### 2.2 Every remote branch is contained

| Branch | SHA | Contained in canonical HEAD? |
|---|---|---|
| `main` | `149c80f` | ✅ ancestor |
| `fix/m1-tray-lifecycle` (PR #3) | `857b320` | ✅ ancestor (merged as `6b3974c`) |
| `arena/64f6701f-aeron-core` (PR #8/#11 line) | `ea7b46d` | ✅ ancestor |
| `arena/1a69006b-aeron-core` (PR #11) | `956402f` | ✅ ancestor |
| `arena/878fc55f-aeron-core` (PR #7) | `21197ef` | ✅ ancestor |
| `arena/14c8988d-aeron-core` (PR #2) | `1a32b5b` | ✅ ancestor |
| `arena/c1cac97e-aeron-core` (PR #10) | `2459109` | ✅ ancestor |
| `arena/a05ebbcc-aeron-core` (PR #5) | `ab51800` | ✅ ancestor |
| `arena/e01239ac-aeron-core` (PR #4) | `b6101fe` | ✅ ancestor |
| `arena/f3aabf10-aeron-core` (PR #6) | `63c60ab` | ✅ ancestor |
| `arena/073280ba-aeron-core` (PR #9) | `a3b77ba` | ✅ ancestor |
| `arena/9c2318d0-aeron-core` | `5ea7e41` | ✅ ancestor — the first commit of the PR #3 line; the "owner-verified APEX-01 result" it carries is also carried by PR #3 itself, so **no separate merge is needed** |
| `arena/8ed7a07b-aeron-core` (PR #1) | `ffcabbb` | ✅ **content** contained (see below) — 7 commits not reachable by ancestry |
| `arena/68a93c3b-aeron-core` | *(local)* | ✅ base of the canonical branch |

**PR #1 — the one branch not contained by ancestry.** `ffcabbb`'s tree is **byte-identical** to
PR #2's head `1a32b5b`:

```
$ git rev-parse ffcabbb^{tree} 1a32b5b^{tree}
5ebe61541b4269d5ef4004d66284b821dd2c39a3
5ebe61541b4269d5ef4004d66284b821dd2c39a3
```

PR #2 was **merged** into `main` on 2026-11-17 as `24d0804`, and `24d0804` is an ancestor of the
canonical HEAD. PR #1's work therefore **is** present in the canonical tree, via the PR #2 merge.
All 66 of PR #1's files exist in the canonical tree. **Nothing was lost.**

### 2.3 File-level preservation of the three open PRs

| PR | Files | Files missing from the canonical tree |
|---|---|---|
| #1 | 66 | **0** |
| #3 | 3 | **0** |
| #8 | 49 | **0** |

### 2.4 History intact

The full upstream history is present: `git fetch --unshallow` plus a complete remote-ref fetch
recovered **all 13 remote branches** and the entire ancestry, including the original M1/M2
implementation commits. The canonical branch contains **45** commits on top of `origin/main`,
spanning the whole development line plus the six R0 commits plus this mission's commit.

---

## 3. Definitive merge-base SHA

### 3.1 The determination

**The merge base between `origin/main` and the development line `ea7b46d` is:**

```
33bbd6a96a074dadf0ee7f96a45412a83745c4eb
```

This is the merge commit of **PR #7** — *"docs(m2): record conditional Owner approval of D2-01
Revision 3.10"*, merged 2026-11-28.

### 3.2 Reproducible proof

```
$ git merge-base --all origin/main ea7b46d
33bbd6a96a074dadf0ee7f96a45412a83745c4eb

$ git merge-base --is-ancestor c8c9dc1 origin/main ; echo $?
1                          # non-zero → c8c9dc1 is NOT an ancestor of main

$ git merge-base --is-ancestor c8c9dc1 ea7b46d ; echo $?
0                          # zero → c8c9dc1 IS an ancestor of the development line

$ git branch -a --contains c8c9dc1
  arena/68a93c3b-aeron-core
  remotes/origin/arena/1a69006b-aeron-core
  remotes/origin/arena/64f6701f-aeron-core
```

Independently corroborated by the GitHub Compare API (server-side, no local history involved):

```
$ gh api repos/studioavenox-ux/aeron-core/compare/main...ea7b46d \
    --jq '.merge_base_commit.sha, .ahead_by, .behind_by'
33bbd6a96a074dadf0ee7f96a45412a83745c4eb
33
34
```

All three methods — `git merge-base --all`, the ancestry predicates, and GitHub's own server-side
compare — return the same SHA. **The fact is settled.**

### 3.3 Why `c8c9dc1` was mistaken for the merge base

`c8c9dc1` is the **first parent** of `ea7b46d`:

```
$ git log -1 --format='%p' ea7b46d
c8c9dc1 956402f
```

while the first parent of `947df7a` on `main`'s line is `33bbd6a`. In `git log --graph` output the
two lines are drawn in adjacent columns, so `c8c9dc1` renders in a column that visually aligns
with `main`'s line and reads as if it were shared. It is not. `c8c9dc1` exists **only** on the
development line; `main` never contained it. This was a **visual-graph misreading**, not a Git
ambiguity — which is exactly why the `--is-ancestor` predicate is the decisive test and is now
recorded in the stabilisation report.

For completeness, the merge base of `main` and **PR #3's** head `857b320` is
`24d0804b445b429909dd16068da7e00cccc603a0` (the PR #2 merge) — a different question, asked by
the merge itself.

### 3.4 Report amendment

`AERON_R0_STABILISATION_REPORT.md` §1.1 now contains a **"Definitive merge-base determination
(Mission 03, 2026-12-05)"** subsection with the commands above, the conclusion, and the
explanation of the misreading. The earlier §1.2 topology diagram is consistent with this
conclusion and was not altered. **No contradictory historical conclusion is preserved as a
current fact.**

---

## 4. Working-tree status

### 4.1 At the start of Mission 03

```
$ git status --porcelain
 M AERON_R0_STABILISATION_REPORT.md
```

One intentional, uncommitted amendment: the stabilisation report's destroyed-SHA replacements and
the incident record.

### 4.2 At the end of Mission 03

```
$ git status --porcelain
(empty)
```

**Clean.** The working tree contains no uncommitted change, no untracked file, and no stray
artefact. The only files this mission wrote are:

| File | Nature |
|---|---|
| `AERON_R0_STABILISATION_REPORT.md` | **Corrected** — definitive merge-base determination added (§1.1) |
| `AERON_R0_PUBLICATION_PREFLIGHT.md` | **Created** — this deliverable |

No file under `src/`, `tests/`, `docs/`, `.github/`, `prototypes/`, `spikes/` or `scripts/` was
touched.

### 4.3 Hygiene re-verification (static, on the rebuilt tree)

24 / 24 static assertions pass on `arena/r0-integration`:

| # | Assertion | Result |
|---|---|---|
| 1 | `LangVersion 14.0`, `Nullable enable`, `TreatWarningsAsErrors=true`, **no `NoWarn`** | ✅ |
| 2 | `global.json` `allowPrerelease: false` | ✅ |
| 3 | Exactly 10 `.csproj` | ✅ |
| 4 | Single TFM; no `TargetFrameworks`, no `NoWarn` | ✅ |
| 5 | No experimental theming, no `#pragma warning disable` in `src/` | ✅ |
| 6 | Exactly 5 source projects (`Contracts`, `Core`, `Desktop`, `Infrastructure`, `Security`) | ✅ |
| 7 | `Contracts` + `Security` have **zero** package references | ✅ |
| 8 | `Desktop`: no SQLite, socket or HTTP surface | ✅ |
| 9 | `Security`: no forbidden runtime dependency, no P/Invoke | ✅ |
| 10 | No model-weight artefacts (`.gguf`, `.safetensors`, `.onnx`, …) | ✅ |
| 11 | Memory isolation: `Security`/`Contracts` reference no memory type | ✅ |
| 12 | `Security` does not reference `Infrastructure` | ✅ |
| 13 | **No network API anywhere in `src/`** | ✅ |
| 14 | All 16 required governance files present | ✅ |
| 15 | No forbidden binary / model-weight tracked file | ✅ |
| 16 | No tracked `.env` or `aeron.config.json` | ✅ |
| 17 | 8 secret patterns clean across every tracked file | ✅ |
| 18 | No file-backed memory mode | ✅ |
| 19 | `D2-11` register entry exists | ✅ |
| 20 | **No** register entry marked `APPROVED` or unconditionally `RESOLVED` | ✅ |
| 21 | APEX table has **0** `PENDING OWNER APEX RUN` rows | ✅ |
| 22 | PR #3's close-to-tray fix present | ✅ |
| 23 | OmniRoute: no client/gateway code in `src/` | ✅ |
| 24 | Both R0 reports present | ✅ |

> These are **static** assertions. They are not a substitute for a CI run (§10, B1).

---

## 5. Acceptance-criteria status — all 16

The sixteen criteria are those of `AERON_SEASON_2_TECHNICAL_AUDIT.md` §12.2, revalidated by
Mission 03 against the **rebuilt** branch and the **live** remote.

| # | Criterion | Status | Mission 03 evidence |
|---|---|---|---|
| **R0-1** | Exactly one branch is canonical for AERON development | ✅ **MET** | `arena/r0-integration` is the sole canonical branch; `origin/main` is its ancestor; every other remote branch's content is contained in it (§2.2). *Caveat:* the 13 remote heads still exist until the Owner consolidates them (§9.5). |
| **R0-2** | Canonical branch contains **both** `src/Aeron.Infrastructure/Memory/**` and `docs/foundation/S0.3-*.md` | ✅ **MET** | 16 memory files present; `S0.3-AUDIT-AND-PLAN.md` and `S0.3-SQLITE3MC-INTEGRATION-REPORT.md` present (brought in by the `main` merge) |
| **R0-3** | `git diff main..HEAD` shows **no** memory, spike or S0.3 file | ⚠️ **MET IN SUBSTANCE, NOT IN FORM** | The canonical branch **contains** both sides and `main` is its ancestor, so nothing is stranded. The literal form is unsatisfiable while merging into `main` is forbidden: `git diff --name-status origin/main HEAD` shows **16 A** (the memory files) and **2 M** (the spike report + spike workflow) — i.e. `main` is *missing* them. **No memory/spike/S0.3 file is deleted** (`--diff-filter=DM` returns only the 2 intended modifications). Closing this literally requires the Owner's merge into `main`. |
| **R0-4** | `D2-10-SPIKE-REPORT.md` holds both the §1–§9 lineage and the newer §10 evidence, no silent overwrite | ✅ **MET** | §10 at line 281; §1–§9 intact (headings at lines 13, 24, 34, 48, 79, 87, 99, 127, 265); both run sets retained |
| **R0-5** | Exactly one canonical spike path and one trigger glob (`arena/**`) | ⚠️ **MET WITH A DOCUMENTED RESIDUAL** | The `arena/**` glob is applied to **all three** spike workflows ✅. One **executed** canonical path — `prototypes/d2-10-sqlite3mc/**` (1667-line harness, the 49/49 run) ✅; no build step references the older harness. **Residual:** `spikes/d2-10-sqlcipher/**` (1178 lines) is retained as a change-detection filter so it cannot rot, because §10.3 of the spike report points at it and the mission forbids discarding work. Consolidation is an Owner decision (B6). |
| **R0-6** | PR #3's close-to-tray fix is in the canonical tree | ✅ **MET** | `src/Aeron.Desktop/MainWindow.xaml.cs:35` — `if (!_viewModel.IsExplicitExitInProgress && _viewModel.CloseToTray)` → `e.Cancel = true; _viewModel.MinimizeToTray();` |
| **R0-7** | X hides to tray and does **not** exit; explicit Exit performs full shutdown | ⚠️ **CODE COMPLETE, EXECUTION PENDING** | Both facts exist: `tests/Aeron.Desktop.Tests/DesktopTests.cs:304` (`ViewModel_RepeatedHideRestoreCyclesKeepProcessRunningAndNoDuplicateIcons`) and `:483` (`MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive`, real WPF close event on an STA thread). **They have never been executed** — the canonical branch has no CI run. Proof requires T5. |
| **R0-8** | `M1-APEX-VERIFICATION.md` contains zero `PENDING OWNER APEX RUN` | ✅ **MET** | `grep -c` → **0**. APEX-01 `VERIFIED (owner run)`, APEX-02/03/05 `PASS`, APEX-04 `PASS WITH OWNER-ACCEPTED DEVIATION` (≈ 280 MB vs ≤ 120 MB, matching `D-M1-06`) |
| **R0-9** | `M2-DECISION-REGISTER.md` contains a `D2-11` entry | ✅ **MET** | `## D2-11 — Memory and document at-rest encryption` at line 337, status `UNRESOLVED` |
| **R0-10** | CI green on the canonical head: 5 assemblies, 0 failures, security ≥ 60, total ≥ 110 (expected 225) | ❌ **NOT MET — BLOCKED ON B1** | The canonical branch has **no CI run**. Baseline: run `47143810190` @ `ea7b46d` → `SecurityTestsExecuted=96 \| TotalPassed=223 \| Failed=0 \| Suites(5)`. **225 is a source-counting prediction** (§7.4), not a result. |
| **R0-11** | Every test in §11's T1–T9 table passes on the canonical tree | ❌ **NOT MET — BLOCKED ON B1 / OWNER** | T1–T8 need a CI run on the canonical branch; T9 needs the Owner on APEX. 24/24 static assertions and 14/14 architecture invariants pass statically (§4.3) — **not** the same as execution. |
| **R0-12** | The 7 named files no longer contain the claims listed in §6.3 | ✅ **MET** | All 10 §6.3 rows re-checked individually: `README.md`, `AERON-FOUNDATION-ROADMAP.md`, `M2-BUILD-PROGRESS.md`, `M2-ACCEPTANCE-CRITERIA.md`, `M2/README.md`, `MIGRATION-MAP.md`, `SECURITY-AND-LICENSING-REVIEW.md`, `M2-PREPARATION.md`, `D2-10-SPIKE-REPORT.md`, `M1-APEX-VERIFICATION.md` — **all FIXED**. Two further drifts found and fixed by Mission 02 (items 11–12). *Note:* the literal strings `142` and `48/48` survive in 4 places, each **explicitly labelled historical** and immediately superseded by the current run — deliberate preservation, not a live false claim. |
| **R0-13** | Repository is private and `main` requires the CI check and at least one review | ❌ **NOT MET — REQUIRES OWNER AUTHORISATION** | Live check 2026-12-05: `visibility: public`, `private: false`, `main` `protected: false`, **0** rulesets, **0** reviews. Plan prepared in §9.2–§9.3, **not executed**. |
| **R0-14** | PR #1 and PR #8 are closed with a pointer to their successors | ❌ **NOT MET — REQUIRES OWNER AUTHORISATION** | Live check 2026-12-05: PR #1 `open`/`dirty`, PR #8 `open`/`draft`/`dirty`, PR #3 `open`/`clean`. All three are **classified with evidence** and carry a recommended action (§9.4) — **none was closed**. |
| **R0-15** | No file-backed memory mode exists in the tree | ✅ **MET** | `MemoryStorageMode` has exactly `Disabled` and `EphemeralInMemory`; `grep -n 'FileBacked' src/Aeron.Infrastructure/Memory/MemoryOptions.cs` → **no match**; the `MemoryServiceTests.StorageModes_HaveNoFileBackedOption_UntilD210IsDecided` guard is still present; `MemoryOptions.cs:34` default is `MemoryStorageMode.Disabled` |
| **R0-16** | `dotnet build` produces zero warnings with `-warnaserror` | ❌ **NOT MET — NO SDK AVAILABLE** | `dotnet` is **not installed** in this environment; `pwsh` is **not installed** either, so `scripts/verify-repo-hygiene.ps1` cannot be executed locally. The **configuration** is verified statically (assertions 1, 4, 5 above), but the build itself has not run. Proof requires T1 on CI. |

### 5.1 Score

| Outcome | Count | Criteria |
|---|---:|---|
| ✅ **MET** | **8** | R0-1, R0-2, R0-4, R0-6, R0-8, R0-9, R0-12, R0-15 |
| ⚠️ **MET in substance / with a documented residual** | **2** | R0-3, R0-5 |
| ⚠️ **Code complete, execution pending** | **1** | R0-7 |
| ❌ **NOT MET — blocked on Owner authorisation** | **3** | R0-13, R0-14, and R0-11's T9 |
| ❌ **NOT MET — blocked on an authorised CI run** | **3** | R0-10, R0-11, R0-16 |

**R0 is not complete.** Eight of sixteen criteria are demonstrably met; three are met in
substance; **five cannot be met without an authorised push, a CI run, and Owner actions**
(repository visibility, branch protection, PR closure, and the APEX re-verification).

**Every remaining criterion is blocked by a constraint, not by unfinished work.** The repository
and decision-register work that can be done without Owner authorisation has been done.

---

## 6. Live GitHub remote state

Verified directly against the GitHub API on 2026-12-05.

### 6.1 Repository

| Property | Value |
|---|---|
| Full name | `studioavenox-ux/aeron-core` |
| URL | `https://github.com/studioavenox-ux/aeron-core.git` |
| Visibility | **`public`** |
| Default branch | `main` |
| Archived / disabled / fork | `false` / `false` / `false` |
| Collaborators | **1** — `studioavenox-ux` (`admin`) |
| Our token permissions | `admin: true, maintain: true, push: true, triage: true` |
| Open issues | 3 |
| Tags | 0 |

### 6.2 Branches — 13 remote heads, **0 protected**

| Branch | SHA | Protected |
|---|---|---|
| `main` | `149c80f` | ❌ |
| `fix/m1-tray-lifecycle` | `857b320` | ❌ |
| `arena/64f6701f-aeron-core` | `ea7b46d` | ❌ |
| `arena/1a69006b-aeron-core` | `956402f` | ❌ |
| `arena/878fc55f-aeron-core` | `21197ef` | ❌ |
| `arena/14c8988d-aeron-core` | `1a32b5b` | ❌ |
| `arena/c1cac97e-aeron-core` | `2459109` | ❌ |
| `arena/a05ebbcc-aeron-core` | `ab51800` | ❌ |
| `arena/e01239ac-aeron-core` | `b6101fe` | ❌ |
| `arena/f3aabf10-aeron-core` | `63c60ab` | ❌ |
| `arena/073280ba-aeron-core` | `a3b77ba` | ❌ |
| `arena/9c2318d0-aeron-core` | `5ea7e41` | ❌ |
| `arena/8ed7a07b-aeron-core` | `ffcabbb` | ❌ |
| **`arena/r0-integration`** | — | **DOES NOT EXIST on the remote** |

> `git ls-remote --heads origin arena/r0-integration` returns **empty** — confirmed against the
> live remote, not merely inferred from the local ref store. **The publication will therefore
> CREATE the remote branch.**

### 6.3 Rulesets and protection

| Check | Result |
|---|---|
| `GET /repos/{owner}/{repo}/rulesets` | `[]` — **no rulesets at all** |
| `GET /repos/{owner}/{repo}/branches/main/protection` | **HTTP 403** for this token — the endpoint requires admin; the branch listing independently reports `main protected=false` |
| `security_and_analysis` | `null` (not returned by the API for this token) |

### 6.4 Pull requests — 11 total, 3 open, 0 reviewed

| PR | State | Draft | Mergeable | Head | Files | Commits | Reviews | Comments |
|---|---|---|---|---|---:|---:|---:|---:|
| #1 | open | no | `false` (`dirty`) | `ffcabbb` | 66 | 7 | **0** | 0 |
| #2 | closed (merged `24d0804`, 2026-11-17) | no | — | `1a32b5b` | 66 | 1 | 0 | 0 |
| #3 | **open** | no | `true` (`clean`) | `857b320` | 3 | 6 | **0** | 0 |
| #4 | closed (merged) | no | — | `b6101fe` | — | — | 0 | 0 |
| #5 | closed (merged) | no | — | `ab51800` | — | — | 0 | 0 |
| #6 | closed (merged) | no | — | `63c60ab` | — | — | 0 | 0 |
| #7 | closed (merged) | no | — | `21197ef` | — | — | 0 | 0 |
| #8 | **open** | **yes** | `false` (`dirty`) | `ea7b46d` | 49 | 33 | **0** | 0 |
| #9 | closed (merged) | no | — | `a3b77ba` | — | — | 0 | 0 |
| #10 | closed (merged) | no | — | `2459109` | — | — | 0 | 0 |
| #11 | closed (merged) | no | — | `956402f` | — | — | 0 | 0 |

**Zero reviews and zero comments across the entire history of all 11 PRs.** Three PRs are open and
stale; none has ever been reviewed.

### 6.5 Workflow runs — the CI baseline

| Run | Workflow | Event | Branch | SHA | Result |
|---|---|---|---|---|---|
| `47143810190` | AERON Windows CI | push | `arena/64f6701f-aeron-core` | `ea7b46d` | ✅ success |
| `46880860422` | AERON Windows CI | push | `arena/1a69006b-aeron-core` | `956402f` | ✅ success |
| `46565668065` | AERON Windows CI | push | `main` | `149c80f` | ✅ success |
| `46564275032` | D2-10 S0.3 SQLite3MC integration | push | `arena/c1cac97e-aeron-core` | `154510b` | ✅ success |

**Baseline annotation on run `47143810190` (check-run `144386207944`):**

```
SecurityTestsExecuted=96 | TotalPassed=223
SDK=10.0.404 | TotalPassed=223 | Failed=0 | Suites(5):
  aeron.security.tests=96/96, aeron.core.tests=13/13,
  aeron.infrastructure.tests=93/93, aeron.desktop.tests=12/12,
  aeron.architecture.tests=9/9
```

**The name of the check run that would be made required:**

```
Build, Test & Publish (Windows x64 · .NET 10 LTS)
```

---

## 7. Publication instructions — **PREPARED, NOT EXECUTED**

### 7.1 Repository URL and local HEAD

| Item | Value |
|---|---|
| Remote name | `origin` |
| Fetch/push URL | `https://github.com/studioavenox-ux/aeron-core.git` |
| Web URL | `https://github.com/studioavenox-ux/aeron-core` |
| Branch to publish | `arena/r0-integration` |
| Local HEAD to publish | **the tip of `arena/r0-integration`** — resolve with `git rev-parse HEAD` |
| Remote branch currently exists? | **NO** — the push **creates** it |

### 7.2 The exact publication command

```bash
cd /home/user/aeron-core
git push -u origin arena/r0-integration
```

**Expected operation:** creation of a **new** remote branch `arena/r0-integration` at the local
HEAD, and the local branch gaining an `origin/arena/r0-integration` upstream tracking
relationship. **No force**, no `--force-with-lease`, no tags, no `--mirror`, no deletion. The
remote has no such ref, so there is nothing to overwrite.

**Before running it, re-verify:**

```bash
git ls-remote --heads origin arena/r0-integration   # must still print nothing
git rev-parse HEAD                                  # must equal the SHA above
git status --porcelain                              # must be empty
```

**This command has NOT been executed. It requires explicit Owner authorisation.**

### 7.3 Expected CI workflows on push

| Workflow | Trigger | Will it fire? | Job / check-run name |
|---|---|---|---|
| `.github/workflows/ci-windows.yml` | `push` on `main`, `arena/**` — **no `paths` filter** | ✅ **Yes, unconditionally** | `Build, Test & Publish (Windows x64 · .NET 10 LTS)` |
| `.github/workflows/d2-10-spike-windows.yml` | `push` on `arena/**` + paths `prototypes/d2-10-sqlite3mc/**`, `spikes/d2-10-sqlcipher/**`, the workflow file | ✅ Yes (both path roots are in the branch and in the push's changed-file set for a newly created ref) | `S0 spike (… · Windows x64)` |
| `.github/workflows/d2-10-s0.3-windows.yml` | `push` on `arena/**` + paths `prototypes/d2-10-sqlite3mc/**`, the workflow file | ✅ Yes | `S0.3 SQLite3MC integration (Windows x64 · .NET 10)` |
| `.github/workflows/d2-10-repro-windows.yml` | `push` on `arena/**` + paths `prototypes/d2-10-sqlite3mc/**`, the workflow file | ✅ Yes | `Build (… clean Windows VM)` / `Compare (… clean-build evidence)` |

`arena/r0-integration` matches the glob `arena/**` — this is exactly why the Mission 02
reconciliation applied `arena/**` to all three spike workflows instead of a hard-coded branch
name.

> The three `d2-10-*` workflows are explicitly **non-production** spikes, not release gates, and
> are not part of `Aeron.sln`. They are **not** candidates for required status checks.

### 7.4 Expected CI result

| Metric | Baseline (`ea7b46d`, run `47143810190`) | Predicted for the canonical head | Basis |
|---|---|---|---|
| Suites | 5 | 5 | unchanged |
| `aeron.security.tests` | 96 | 96 | unchanged |
| `aeron.core.tests` | 13 | 13 | unchanged |
| `aeron.infrastructure.tests` | 93 | 93 | unchanged |
| `aeron.desktop.tests` | 12 | **14** | +2 facts from PR #3 (`DesktopTests.cs:304`, `:483`) |
| `aeron.architecture.tests` | 9 | 9 | unchanged |
| **Total** | **223** | **225** | **prediction from source counting — not a result** |
| Failures | 0 | 0 expected | — |

> ⚠️ **225 is a prediction.** The canonical head has never been compiled or tested. A local
> count of `[Fact]`/`[Theory]`+`[InlineData]` across the five test projects yields exactly
> **225** (80+16, 13, 57+36, 14, 9), and the two extra desktop facts are exactly PR #3's.
> **Only the CI run can confirm it.**

### 7.5 Required post-publication checks

**Immediately after the push:**

1. `git ls-remote --heads origin arena/r0-integration` → must print the expected SHA.
2. `git branch -vv` → `arena/r0-integration` must show `[origin/arena/r0-integration]`.
3. `git status` → must show `Your branch is up to date with 'origin/arena/r0-integration'`.
4. Confirm `git rev-parse origin/arena/r0-integration` == `git rev-parse HEAD`.

**On CI (poll `gh run list`):**

5. `gh run list --branch arena/r0-integration` → a `AERON Windows CI` run must appear and reach
   `completed/success`.
6. Read the annotation and confirm **`TotalPassed=225 | Failed=0 | Suites(5)`** and
   `SecurityTestsExecuted=96` (or higher). If it reports 223, PR #3's two desktop facts did not
   execute — investigate before accepting.
7. Confirm all **17/17** steps of the CI job are green, in particular
   *Build solution (Release, warnings as errors)* (R0-16/T1),
   *Execute automated test suites (Part A CI gate)* (R0-10/T2),
   *Run repository hygiene, secret & policy scan* (T6), and
   *Verify APEX resource measurement helper counter logic* (T7).
8. Confirm the architecture assertions in `aeron.architecture.tests` are 9/9 — including
   `MemoryIsolationArchitectureTests` (T4).
9. Confirm the spike workflow job started on the canonical path (T8).
10. Re-run the §4.3 static assertions against the published tree for belt-and-braces.

**After CI is green:**

11. Open a PR from `arena/r0-integration` → `main` — **only on Owner authorisation**. Because
    `origin/main` is an ancestor, GitHub will offer a clean fast-forward.
12. T9 still requires the **Owner** to re-verify APEX AT-M1-APEX-01…05 on the merged tree and
    record the result in `M1-APEX-VERIFICATION.md`.
13. Only then may R0 be declared closed and R1 considered.

---

## 8. Security verification

### 8.1 Repository posture — measured 2026-12-05

| Control | State | Required by | Verdict |
|---|---|---|---|
| Repository visibility | **`public`** | `D-M1-04` (`CONFIRMED`) — proprietary code | ❌ **FAIL** |
| `main` branch protection | **`protected: false`** | §11 step 7 | ❌ **FAIL** |
| Repository rulesets | **0** | §11 step 7 | ❌ **FAIL** |
| Required status checks | **0** | §11 step 7 | ❌ **FAIL** |
| Required reviews | **0**; **0 reviews on all 11 PRs** | §11 step 7 | ❌ **FAIL** |
| Dependabot alerts | **disabled** | hygiene | ❌ **FAIL** |
| GitHub secret scanning / code scanning | API returns **403** for this token; `security_and_analysis` is `null` — the verdict is **unknown**, not "clean" | hygiene | ⚠️ **UNKNOWN** |
| Contributors | 1 (`studioavenox-ux`, admin) | — | ✅ |

### 8.2 Credential-exposure scan — history scanned, nothing found

The full history was scanned across **450 blobs** for 8 high-signal credential patterns
(`-----BEGIN … PRIVATE KEY-----`, `sk-…`, `sk-or-v1-…`, `ghp_…`, `github_pat_…`, `AKIA…`,
`AIza…`, `xox[baprs]-…`), plus generic `.env` / `.pfx` / `.p12` / `.key` / `.pem` / `*.nupkg`
filenames.

**Result: exactly one synthetic basic-auth fixture**, in a test double with a placeholder token.
**No real credential material exists anywhere in the reachable history.** The scan was re-run on
the rebuilt tree and the pattern set remains clean (§4.3, assertion 17).

### 8.3 Production memory is still disabled — confirmed

| Check | Result |
|---|---|
| `MemoryStorageMode` members | **Exactly two**: `Disabled` (0), `EphemeralInMemory` (1) — **no `FileBacked`** |
| `MemoryOptions.Mode` default | `MemoryStorageMode.Disabled` (`MemoryOptions.cs:34`) |
| Production wiring | `FoundationHost.cs:165` → `new MemoryService(MemoryOptions.Default, …)` → **disabled** |
| `grep -n 'FileBacked' src/Aeron.Infrastructure/Memory/MemoryOptions.cs` | **no match** |
| Guard test | `MemoryServiceTests.StorageModes_HaveNoFileBackedOption_UntilD210IsDecided` still present and unchanged |
| R0's only change to the memory subsystem | **One doc-comment line** (`MEMORY_DISABLED` → `MEMORY_UNAVAILABLE`), matching the actual implementation and test. **No behaviour changed.** |

**Persistent memory remains switched off. It was not enabled by Mission 02 or Mission 03.**

### 8.4 Security protections intact — confirmed

| Protection | State |
|---|---|
| `secret` exclusion clauses in `SqliteMemoryStore.cs` | **17** — applied on the **fact, event and chunk** read paths, using the `Public/Personal/Secret` vocabulary. **Intact.** |
| **Nugget** read paths | ⚠️ **NO `secret` exclusion** — the five nugget queries (`GetGreetingNuggetsAsync`, `SearchNuggetsAsync`, `ListNuggetsAsync`, `FindNuggetByIdAsync`, `ListPinnedNuggetsAsync`) filter on a **second, unenforced** vocabulary (`low`/`med`/`high`) instead. This is blocker **B10**, pre-existing, **unchanged by R0**, and explicitly deferred to R1 by the Mission 01 audit. It is **not** a regression introduced by this mission. |
| `RedactionFilter` compiled regexes | **8** — `PemBlock`, `AuthHeader`, `StandaloneBearer`, `Jwt`, `KnownApiKeyPrefix`, `UrlUserInfo`, `JsonSecretField`, `KeyValueSecret` — matching the security review's corrected figure |
| `UnapprovedOwnerFactorPolicy` | present |
| `UnapprovedVaultEncryptionPolicy` | present |
| Network surface in `src/` | **None** — no `HttpClient`, `HttpListener`, `TcpListener`, `System.Net.Sockets` anywhere |
| P/Invoke / `DllImport` / `LibraryImport` in `src/Aeron.Security/` | **None** |
| Model-weight artefacts | **None** |
| Tracked `.env` / `aeron.config.json` | **None** |
| `#pragma warning disable` in `src/` | **None** |
| `TreatWarningsAsErrors` | `true`; `NoWarn` empty; single TFM |

### 8.5 What could NOT be verified locally, and why

| Verification | Status | Cause |
|---|---|---|
| `dotnet build Aeron.sln -c Release --no-restore -warnaserror` | **NOT RUN** | **No .NET SDK installed.** `dotnet` is not on `PATH`. |
| `dotnet test` (5 assemblies, 0 failures) | **NOT RUN** | No .NET SDK |
| `scripts/verify-repo-hygiene.ps1` | **NOT RUN** | **No PowerShell (`pwsh`) installed.** Its assertions were mirrored statically (§4.3). |
| `scripts/measure-apex-m1.ps1 -SelfTest` | **NOT RUN** | No PowerShell |
| Windows CI (any assembly) | **NOT RUN** | Requires the authorised push (§7.2) |

> **No local test validation is claimed anywhere in this report.** Every statement of the form
> "passes" refers to a **static** assertion or to a **remote CI run that already happened**
> (run `47143810190` @ `ea7b46d`). The canonical branch's own test result does not yet exist.

### 8.6 OmniRoute — untouched

| Check | Result |
|---|---|
| OmniRoute code added to `src/` by R0 | **None** — `git diff ea7b46d..HEAD -- src/` contains no OmniRoute reference |
| OmniRoute references in the tree | **3, all pre-existing and non-invasive**: a comment in `src/Aeron.Contracts/VaultContracts.cs` ("never touches OmniRoute"), two `RedactionFilter` regex patterns for generic credential names, and one synthetic test fixture in `tests/Aeron.Infrastructure.Tests/InfrastructureTests.cs:154` using `{{fakeToken}}` |
| OmniRoute configuration or data on this host | **Unmodified** — nothing was written, read, or configured |
| OmniRoute client / gateway / provider code in `src/` | **None** |

**OmniRoute has not been modified in any way.**

---

## 9. Governance actions — prepared, **not executed**

### 9.1 Repository visibility → Private

**Purpose:** `D-M1-04` (`CONFIRMED`) requires a private repository; the `LICENSE` is proprietary
and the repository currently exposes it publicly.

**Prerequisite:** the Owner must confirm the plan, because making the repo private affects every
collaborator's access and **cannot be undone by this agent** without a further authorisation.

**Prepared command (NOT RUN):**

```bash
gh api --method PATCH repos/studioavenox-ux/aeron-core \
  -F private=true
```

**Verification after execution (NOT RUN):**

```bash
gh api repos/studioavenox-ux/aeron-core --jq '{visibility, private}'
# expect: { "visibility": "private", "private": true }
```

**Side effects to note for the Owner:**
* The repository disappears from public search; external forks/clones keep their copies.
* GitHub Actions on a private repository consume the account's Actions minutes — for public
  repositories, Actions is free. **The CI budget changes when this setting flips.**
* The `AERON Windows CI` runs will continue to work normally.

### 9.2 `main` branch protection

**Purpose:** `main` is currently writable by anyone with push rights, with no required checks
and no required review. Combined with a public repository, that is the highest-severity finding
in the audit.

**Prerequisite:** the **required status check must already exist** — see §9.3, ordering matters.
GitHub rejects a required check name that has never been reported on the target branch. The
canonical branch's CI run must therefore complete **before** protection is enabled, or the
check must first be observed on `main` by a test merge.

**Prepared commands (NOT RUN):**

```bash
# 1. Required status check + required review + no force-push + no deletion
gh api --method PUT repos/studioavenox-ux/aeron-core/branches/main/protection \
  --input - <<'JSON'
{
  "required_status_checks": {
    "strict": true,
    "contexts": ["Build, Test & Publish (Windows x64 · .NET 10 LTS)"]
  },
  "enforce_admins": true,
  "required_pull_request_reviews": {
    "dismiss_stale_reviews": true,
    "require_code_owner_reviews": false,
    "required_approving_review_count": 1,
    "require_last_push_approval": true
  },
  "restrictions": null,
  "required_linear_history": false,
  "allow_force_pushes": false,
  "allow_deletions": false,
  "required_conversation_resolution": true
}
JSON
```

**Verification after execution (NOT RUN):**

```bash
gh api repos/studioavenox-ux/aeron-core/branches/main --jq '{protected, protection_url: .protection.url}'
gh api repos/studioavenox-ux/aeron-core/branches/main/protection \
  --jq '{checks: .required_status_checks.contexts, reviews: .required_pull_request_reviews.required_approving_review_count, force_push: .allow_force_pushes, deletions: .allow_deletions}'
```

**Side effects to note for the Owner:**
* `required_approving_review_count: 1` means **the Owner cannot merge without a second
  approving review** — and there is currently only **one** collaborator
  (`studioavenox-ux`, admin). **The Owner must either add a second collaborator with write
  access or accept that no merge can complete until one is added.**
* `allow_force_pushes: false` and `allow_deletions: false` mean `main` can no longer be
  force-pushed or deleted — a safety improvement, and one that cannot be casually undone.
* `strict: true` requires the branch to be up to date with `main` before merging.
* `enforce_admins: true` applies the rules to the Owner as well.

> ⚠️ Because the Owner is the **only** collaborator, the review requirement as written will
> block every future merge of `main`. The Owner should choose between: (a) adding a second
> collaborator, (b) `required_approving_review_count: 0` with the review requirement enforced
> by a ruleset instead, or (c) accepting a temporary merge freeze until a second reviewer
> exists. **This decision is the Owner's and is not made here.**

### 9.3 Required CI checks

**Status:** the CI workflow already defines exactly one merge-blocking job. **No workflow change
is required** — only the protection rule above.

| Item | Value |
|---|---|
| Workflow file | `.github/workflows/ci-windows.yml` |
| Workflow name | `AERON Windows CI` |
| Job id | `build-test-publish` |
| **Check-run name to require** | **`Build, Test & Publish (Windows x64 · .NET 10 LTS)`** |
| Runner | `windows-latest` |
| SDK | .NET 10 LTS — `global.json` pins `10.0.100` with `rollForward: latestFeature`, `allowPrerelease: false`; the workflow asserts the resolved version starts with `10.0.` (observed `10.0.404`) |
| Steps | **17** (14 named + 3 post-job) — all green on run `47143810190` |
| Baseline | `TotalPassed=223 \| Failed=0 \| Suites(5)` (run `47143810190`) |

**Ordering constraint:** the check name must have been reported at least once on the target
branch, or GitHub will refuse the protection rule. The canonical branch's CI run (§7.2) is
therefore a **prerequisite** for §9.2.

**Deliberately NOT made required:** the three `d2-10-*` spike workflows. They are explicitly
non-production, are not part of `Aeron.sln`, and are not release gates. Making them required
would block every PR on 90-minute native builds that prove nothing about the product.

### 9.4 PR review — outstanding closure recommendations

All three open PRs are **stale**: each one's content is already present in the canonical branch,
each is `dirty` or a draft, and none has ever been reviewed. **None was closed by this mission.**
The recommendations, with the evidence that supports them:

| PR | Evidence | Recommended Owner action | Prepared command (NOT RUN) |
|---|---|---|---|
| **#1** | Head `ffcabbb` tree is **byte-identical** to PR #2's head `1a32b5b` (`5ebe6154…`). PR #2 was **merged** into `main` on 2026-11-17 as `24d0804`, which is an ancestor of the canonical branch. All 66 of PR #1's files exist in the canonical tree. | **Close as superseded**, with a pointer to PR #2 and to `arena/r0-integration`. Nothing is lost. | `gh pr close 1 --comment "<pointer>"` |
| **#3** | Head `857b320` is **an ancestor** of the canonical branch (merged as `6b3974c`). It carries the close-to-tray fix, the STA-thread WPF close-event test, the 3-cycle hide/restore test, and all five owner APEX results. `mergeable_state: clean`. | **Do not close yet.** Its remaining value is the **review record**. Once the canonical branch is pushed and CI is green, either **rebase its base to `arena/r0-integration`** so the diff is reviewable, or close it as already-integrated. Prefer the former. | `gh pr edit 3 --base arena/r0-integration` *(after the push)* |
| **#8** | Head `ea7b46d` is **an ancestor** of the canonical branch; all **49** of its files are already merged (via PR #11, whose base was PR #8's branch). It is a **draft**, and its own title says "draft, not for merge". | **Close as superseded**, with a pointer to `arena/r0-integration`. Keeping it open invites a second, conflicting merge of the same files. | `gh pr close 8 --comment "<pointer>"` |

**Proposed closure comment for #1 and #8 (NOT POSTED):**

> Superseded — this content is already present in `arena/r0-integration`
> (branch tip; parent `ff16d1b2f84736c1b1620fd01935446a8f81cdae`). For #1: this head's tree is byte-identical to
> PR #2, merged into `main` on 2026-11-17. For #8: all 49 files were merged via PR #11.
> Closing to clear the stale queue; no work is lost. — AERON R0

### 9.5 Branch consolidation — prepared, **not executed**

Thirteen remote heads exist. The canonical branch's content subsumes all of them (§2.2). The
Owner may wish to archive the superseded `arena/*` heads after publication.

**Deliberately NOT proposed for automatic execution:** branch deletion. The recovery-safety
branch `r0-recovery-snapshot` is **local-only** and **must not be deleted** without explicit
Owner authorisation — it is the sole proof that the post-re-clone recovery was byte-exact.

**Prepared command shape (NOT RUN, and NOT recommended without a per-branch decision):**

```bash
gh api --method DELETE repos/studioavenox-ux/aeron-core/git/refs/heads/<branch>
```

---

## 10. Remaining blockers

Carried forward from `AERON_R0_STABILISATION_REPORT.md` §10, re-verified against the live remote.

| # | Blocker | Kind | Owner action needed | Severity |
|---|---|---|---|---|
| **B1** | The canonical branch has **no CI run**. Every "expected 225" statement is a prediction. | CI / authorisation | Authorise the push (§7.2) and a CI run | **P0** |
| **B2** | The repository is **public** while `D-M1-04` (`CONFIRMED`) requires private and the `LICENSE` is proprietary. | Security / authorisation | §9.1 | **P0** |
| **B3** | `main` is **unprotected**: no required checks, no required review, 0 rulesets, 13/13 branches unprotected. | Security / authorisation | §9.2 | **P0** |
| **B4** | **Zero reviews across all 11 PRs** in the project's entire history. | Governance / authorisation | §9.2 + §9.4 | **P0** |
| **B5** | PR #1, PR #3 and PR #8 remain open and stale (#1 `dirty`, #8 `dirty` draft whose content is merged, #3 `clean` but its content is integrated). | Hygiene / authorisation | §9.4 | P1 |
| **B6** | The duplicate spike harness (`spikes/d2-10-sqlcipher/` 1178 lines vs `prototypes/d2-10-sqlite3mc/` 1667 lines) remains. | Technical / Owner decision | Consolidate or retire one — cannot be done silently: §10.3 of the spike report points at the former. | P1 |
| **B7** | `D2-10` UNRESOLVED and `D2-11` open ⇒ persistent memory stays disabled. | Owner decision | Resolve `OD-1`…`OD-8` | P1 |
| **B8** | 12 register entries open (`D2-01-T1`, `D2-01-T2`, `D2-02`…`D2-11`). The production posture is deliberately unusable: no Owner session can be minted, the vault refuses to store, the audit checkpoint does not resist rollback. | Owner decision | Resolve in order: `D2-01-T1/T2`, `D2-05`/`D2-06`, `D2-07`, `D2-11` | P1 |
| **B9** | Two live policy engines (`PolicyDecisionEngine` `m2-boundary-1` vs `SecurityPolicyEvaluator` `aeron-m2-1`) and `AuthorityState.cs` wired into no production path. | Technical | Reconcile or quarantine with an architecture test | P1 |
| **B10** | Memory nugget read APIs apply **no `secret` exclusion**, use a second unenforced sensitivity vocabulary (`low\|med\|high` vs `Public/Personal/Secret`), and have **zero** tests. | Technical / security | Fix before any persistence is enabled | **P0 for persistence** |
| **B11** | Durable single-use approval across restart is **unproven** — the restart test never consumes after restart. | Technical / security | Add the V-01/V-02 test | P1 |
| **B12** | No memory backup or restore path exists; the previously attempted one is explicitly marked unsafe. | Technical / Owner decision | `D2-06` before `D2-11` | P1 |
| **B13** | GitHub's own secret-scanning verdict is **unknown** (API 403 for this token; `security_and_analysis` is `null`). The in-repo scan found nothing (§8.2). | Security / authorisation | Enable secret scanning and re-check | P1 |
| **B14** | Dependabot alerts are **disabled**; no dependency-vulnerability monitoring is active. | Security / authorisation | Enable | P2 |
| **B15** | The M2 specification pack remains `PROPOSED / OWNER REVIEW REQUIRED` and is **not locked**. No further M2/M3 implementation is authorised. | Owner decision | Review and lock the pack | P1 |
| **B16** | The M1 performance target is not met: working set ≈ 280 MB against ≤ 120 MB, accepted by the Owner for M1 closure only (`D-M1-06`), explicitly not extended to M2 or later. | Technical | Profiling and optimisation remain future work | P2 |
| **B17** | `SQLCipher` leaks plaintext into sorter spill files and writes the database on dispose — 5/5 runs. `SQLite3MC` passed 49/49. | Technical | Do not select SQLCipher without a new design — the dominant argument for `OD-2` | P2 |

### 10.1 Gate on the next phase

> **AERON must not enter R1 (memory & data security), and must not begin AI-provider
> integration, voice development, or persistent-memory activation, until:**
>
> 1. the Owner authorises and the push in §7.2 completes;
> 2. the remote Windows CI run is **green** with `TotalPassed=225 | Failed=0 | Suites(5)`;
> 3. the governance gates in §9.1–§9.4 are addressed or explicitly accepted as deferred by the
>    Owner;
> 4. the Owner completes the APEX re-verification (T9) on the published tree.

---

## 11. Exact Owner authorisations required

Each item below is a **decision the Owner must make**, not a step this agent may take. Nothing
in this list has been executed.

### 11.1 Authorisation A — publication (blocking everything else)

> **A1.** Authorise pushing `arena/r0-integration` to `origin` at its current tip
> (this preflight commit; parent `ff16d1b2f84736c1b1620fd01935446a8f81cdae`), creating the remote
> branch. **Command:** `git push -u origin arena/r0-integration`.
>
> **A2.** Confirm that the CI workflow `AERON Windows CI` and its job
> `Build, Test & Publish (Windows x64 · .NET 10 LTS)` are the correct and only required check,
> and that the three non-production `d2-10-*` spike workflows are **not** to be made required.
>
> **A3.** Confirm the acceptance threshold for the CI result: `TotalPassed=225`, `Failed=0`,
> `Suites(5)`, `SecurityTestsExecuted>=96`, 17/17 steps green. Confirm what happens if the run
> reports 223 or fewer.

### 11.2 Authorisation B — repository governance

> **B1.** Authorise changing repository visibility from `public` to `private` (§9.1).
> *The Owner must be aware this ends free GitHub Actions minutes for this repository.*
>
> **B2.** Authorise protecting `main` (§9.2). *The Owner must choose the review model:*
> **B2-a** add a second collaborator with write access so `required_approving_review_count: 1`
> is workable; **B2-b** keep the count at 0 and enforce review via a ruleset instead; **B2-c**
> accept a temporary merge freeze until a second reviewer exists.
>
> **B3.** Authorise making the CI check required, with `strict: true`, `allow_force_pushes:
> false`, `allow_deletions: false`, `enforce_admins: true` (§9.3).
>
> **B4.** Authorise enabling Dependabot alerts and GitHub secret scanning (§8.1). *Note: the
> token currently gets 403 on the secret-scanning API; a repository admin must enable the
> features in the web UI and then the API can report on them.*
>
> **B5.** Authorise closing PR #1 and PR #8 with the pointer comment in §9.4, and confirm
> whether PR #3 should be rebased onto `arena/r0-integration` (preferred, preserves the review
> record) or closed as already-integrated.
>
> **B6.** Authorise deleting any superseded remote `arena/*` heads (§9.5). **`main` and
> `r0-recovery-snapshot` are excluded from this authorisation.** The recovery-safety branch
> requires a separate, explicit instruction to delete.

### 11.3 Authorisation C — decisions and the phase gate

> **C1.** Record the Owner's decision on the duplicate spike harness (B6): consolidate to
> `prototypes/d2-10-sqlite3mc/`, retire `spikes/d2-10-sqlcipher/`, or keep both.
>
> **C2.** Confirm that `D2-11` remains `UNRESOLVED` and that **no persistent-memory activation**
> is authorised during R0 (B7, B10, B12).
>
> **C3.** Confirm that the 12 open register entries stay open and that no M2/M3 implementation
> proceeds until the pack is locked (B8, B15).
>
> **C4.** Authorise the APEX re-verification (T9) on the published tree, or state who performs it
> and when.

### 11.4 Explicitly **not** requested, and refused if offered

| Action | Position |
|---|---|
| Force-push to `main` or any branch | **Refused** — forbidden unconditionally |
| Merging `arena/r0-integration` into `main` without a green CI run first | **Refused** — B1 is a P0 gate |
| Enabling persistent memory / adding `MemoryStorageMode.FileBacked` | **Refused** during R0 |
| Modifying OmniRoute | **Refused** — out of scope, never in scope |
| Beginning AI-provider integration, voice development, or R1 implementation | **Refused** until §10.1 is satisfied |
| Weakening, disabling, or bypassing any secret-data protection | **Refused** |
| Marking any decision `APPROVED` without an Owner record | **Refused** |

---

## 12. Preflight verdict

| Question | Answer |
|---|---|
| Is the canonical branch internally consistent and complete? | **YES** — clean tree at the branch tip, 235 files, all R0 work committed, no unintended files, `main` untouched |
| Is the merge-base question settled? | **YES** — `33bbd6a96a074dadf0ee7f96a45412a83745c4eb`, proven three independent ways (§3) |
| Is any work lost? | **NO** — recovery snapshot and rebuilt branch are byte-identical at tree `1a268b24…` (234 files at `ff16d1b`); every remote branch's content is contained |
| Is the branch ready to publish? | **YES, TECHNICALLY** — one clean push of a new branch, no force, no overwrite |
| Is R0 complete? | **NO** — 8/16 criteria met, 3 in substance, 5 blocked on authorisation, CI and Owner acts |
| Is production memory still disabled? | **YES** |
| Are the security protections intact? | **YES** — no secret found in 450 history blobs; OmniRoute untouched |
| Has anything been published or mutated on GitHub? | **NO** — nothing pushed, nothing merged, nothing closed, no setting changed |

**Recommendation.** Authorise **A1** first and nothing else. One push starts the CI run that
unblocks B1, and with it R0-7, R0-10, R0-11, and R0-16. Governance authorisations B1–B6 can
then be issued against a verified-green branch, which is the only sensible order — protecting
`main` with a required check that has never reported would be rejected by GitHub anyway.

---

*Preflight performed read-only against the live GitHub API. The only files written are
`AERON_R0_PUBLICATION_PREFLIGHT.md` and the merge-base determination added to
`AERON_R0_STABILISATION_REPORT.md`. No push, merge, force-push, branch deletion, PR closure,
visibility change, protection change, required-check change or review-rule change was made.
OmniRoute was not touched. No secret was exposed. No decision was approved.*

---

*AERON — Build for reliability. Engineer for intelligence. Protect the owner.*
