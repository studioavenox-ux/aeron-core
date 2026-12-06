# AERON — Season 2
# Mission 02: R0 Repository Stabilisation — Report

> **Mission:** R0 — Repository Reconciliation and Governance Stabilisation
> **Authoritative input:** `AERON_SEASON_2_TECHNICAL_AUDIT.md` (Season 2 Mission 01)
> **Report date:** 2026-12-05
> **Canonical integration branch:** `arena/r0-integration` @ `ff16d1b` (local only — **not pushed**)
> **Revision note (2026-12-05, Mission 03):** the six commits created during Mission 02 were destroyed by an environment re-clone and the branch was rebuilt byte-exactly. The commit SHAs changed; the tree content did not. See §1.5.
> **Audited base:** `arena/68a93c3b-aeron-core` @ `ea7b46d` · `main` @ `149c80f`
> **Mutation policy:** local commits and local validation only. **No push, no PR create/close/merge, no GitHub setting change** was performed. Every item requiring owner authorisation is listed as such and left undone.

---

## 1. Branch reconciliation results

### 1.1 What the full history actually shows

The audit's §2.1 topology was derived from the GitHub API because the local clone was shallow. This mission first recovered the **complete** history (`git fetch --unshallow`, plus all 13 remote branches), which allowed real merges instead of tree approximations. It also corrected two details in the audit:

| Audit statement | Recovered fact | Correct? |
|---|---|---|
| Merge-base `main` ↔ development branch is `33bbd6a` | `git merge-base origin/main ea7b46d` = `33bbd6a96a074dadf0ee7f96a45412a83745c4eb` | ✅ correct |
| "33 ahead / 34 behind" | `git rev-list --left-right --count origin/main...ea7b46d` = **34 main-only / 33 dev-only** | ✅ correct (ordering was ambiguous) |
| `arena/9c2318d0` "carries an owner-verified APEX-01 result with no pull request" | `5ea7e41` is the **first commit of the PR #3 line** and is an ancestor of PR #3's head `857b320` | ✅ correct — and it means **no separate merge is needed** |
| PR #1 "redundant / dirty" | PR #1 head `ffcabbb` and PR #2 head `1a32b5b` have **byte-identical trees** | ✅ correct, now proven |

#### Definitive merge-base determination (Mission 03, 2026-12-05)

Two candidate SHAs appeared in the execution history: `c8c9dc1` and `33bbd6a`. The
question is settled by the following commands, run against the **full** history
(`git fetch --unshallow`, all 13 remote branches fetched):

```
$ git merge-base --all origin/main ea7b46d
33bbd6a96a074dadf0ee7f96a45412a83745c4eb

$ git merge-base --is-ancestor c8c9dc1 origin/main ; echo $?
1                      # non-zero: c8c9dc1 is NOT an ancestor of main

$ git merge-base --is-ancestor c8c9dc1 ea7b46d ; echo $?
0                      # zero: c8c9dc1 IS an ancestor of the development line

$ git branch -a --contains c8c9dc1
  arena/68a93c3b-aeron-core
  remotes/origin/arena/1a69006b-aeron-core
  remotes/origin/arena/64f6701f-aeron-core
```

Independently corroborated by the GitHub compare API:

```
$ gh api repos/studioavenox-ux/aeron-core/compare/main...ea7b46d \
    --jq '.merge_base_commit.sha, .ahead_by, .behind_by'
33bbd6a96a074dadf0ee7f96a45412a83745c4eb   33   34
```

**Conclusion: the merge base is `33bbd6a96a074dadf0ee7f96a45412a83745c4eb`** — the
merge of PR #7 (`Merge pull request #7 from studioavenox-ux/arena/878fc55f-aeron-core`,
2026-11-28). `c8c9dc1` is **not** a merge base and must never be recorded as one.

**Why `c8c9dc1` was mistaken for one.** `c8c9dc1` is the **first parent** of `ea7b46d`
(`git log -1 --format='%p' ea7b46d` → `c8c9dc1 956402f`), while the first parent of
`947df7a` on `main`'s line is `33bbd6a`. In `git log --graph` output the two lines are
drawn in adjacent columns, so `c8c9dc1` renders in a column that visually aligns with
`main`'s line and reads as if it were shared. It is not: `c8c9dc1` exists only on the
development line, and `main` never contained it.

For reference, the merge base of `main` and **PR #3's** head `857b320` is
`24d0804b445b429909dd16068da7e00cccc603a0` (the PR #2 merge) — a different question,
asked by the merge itself.

### 1.2 Recovered topology

```
6db76c1  Initial commit
├── 1a32b5b → 24d0804 (Merge PR #2) ──────────────┐  main line
│   └── 5ea7e41 → 3e6153a → 302cb6e → 21dd8ce → a646eee → 857b320   PR #3 line
└── 33bbd6a (Merge PR #7)  ← merge-base of main and the dev branch
    │
    ├── development line (ea7b46d):
    │     02a4f0d → f132f96 → 87a6e1b → dab7ca4 → 6fcca09 → 134324b
    │     → 91259e1 → 992b822 → 457bdf4 → … → c8c9dc1 → [956402f] → ea7b46d
    │
    └── main line:
          947df7a (Merge PR #9: 2e3a908 → 56c24e1 → e7832c2 → f5a9e55 → a3b77ba)
            → 2459109 (PR #10) → 149c80f  = main
```

`main` and the development branch shared only `33bbd6a`. Everything after that point was
independent work.

### 1.3 Strategy chosen and why

**Strategy: merge `main` into the development line, then merge PR #3 — on a new integration branch.**

Rejected alternatives:

| Alternative | Why rejected |
|---|---|
| Rebase the development branch onto `main` | Rewrites 33 commit SHAs, destroying the provenance of the S0.2/S0.3 evidence commits that CI run IDs reference, and forcing the SQLite3MC 49/49 result (`154510b`, `2459109`) to be replayed. Violates "avoid unnecessary history rewriting". |
| Merge the development branch into `main` | Explicitly forbidden by the mission ("Do not merge into main") and by the Owner's stated merge authority (Owner retains final merge authority per `docs/milestones/M2-PREPARATION.md` §0). |
| Cherry-pick the memory port onto `main` | Produces a tree that is neither branch's history; the port's 7-commit fix sequence (`1aba38e`→`3d9a399`→`956402f`) is recorded as a deliberate revert of an unsafe restore path and would be lost from the narrative. |
| Squash the integration branch | Destroys the per-commit evidence trail that the CI run IDs and the spike report cite. |

The chosen strategy produces **true merge commits**, keeps every original SHA intact, and
keeps `main` and the development line independently readable.

### 1.4 Branch-level outcome

| Property | Value |
|---|---|
| Canonical branch | `arena/r0-integration` @ `ff16d1b` (local) |
| Commits on canonical branch | 108 |
| Files in canonical tree | 233 |
| `origin/main` is an ancestor | ✅ **YES** |
| PR #3 head `857b320` is an ancestor | ✅ **YES** |
| Development branch `ea7b46d` is an ancestor | ✅ **YES** |
| `main` was modified | ❌ **No** — `main` still points at `149c80f`, unmodified |
| Force-push performed | ❌ **No** |
| Branch deleted | ❌ **No** |
| Commit rewritten | ❌ **No** — every pre-existing SHA is byte-identical |

---

## 2. Canonical branch identification

**`arena/r0-integration`** is the canonical branch for AERON development.

Rationale:

1. **It is a strict superset of every other branch's content.** Every file of every one of
   the 13 remote branches is present in its tree (§3.3).
2. **It contains both sides of the divergence**: the memory subsystem and the 11 foundation
   documents (development line) **and** the S0.2/S0.3 spike evidence (main line).
3. **It contains the owner-verified APEX evidence** via PR #3.
4. **`main` is an ancestor of it**, so the integration branch can be fast-forwarded into
   `main` later with a single merge — no history rewrite, no conflict replay.
5. It does **not** disturb `main`, which stays at `149c80f` for the Owner to merge at will.

Local branch set after this mission:

| Branch | Tip | Role |
|---|---|---|
| `arena/r0-integration` | `ff16d1b` | **Canonical.** All R0 work. |
| `arena/68a93c3b-aeron-core` | `ea7b46d` | Season 2 audit branch (Mission 01). Unchanged. |
| `main` | `149c80f` | Unchanged. `origin/main` is an ancestor of the canonical branch. |

---

## 3. Commit preservation evidence

### 3.1 Every branch is fully contained

`git rev-list --count <branch> --not <canonical>` counts commits on each branch that are
**not** reachable from the canonical branch. Zero means total containment.

| Source branch | Commits | Not in canonical | Contained? |
|---|---:|---:|---|
| `origin/main` | 64 | **0** | ✅ |
| `ea7b46d` (development) | 63 | **0** | ✅ |
| `origin/fix/m1-tray-lifecycle` (PR #3) | 9 | **0** | ✅ |
| `origin/arena/9c2318d0-aeron-core` (PR #3 first commit) | 4 | **0** | ✅ |
| `origin/arena/073280ba-aeron-core` (PR #9) | 35 | **0** | ✅ |
| `origin/arena/c1cac97e-aeron-core` (PR #10) | 63 | **0** | ✅ |
| `origin/arena/1a69006b-aeron-core` (PR #11) | 62 | **0** | ✅ |
| `origin/arena/8ed7a07b-aeron-core` (PR #1) | 8 | **7** | ⚠️ see §3.2 |
| `origin/arena/a05ebbcc-aeron-core` (PR #5) | 6 | **0** | ✅ |
| `origin/arena/878fc55f-aeron-core` (PR #7) | 29 | **0** | ✅ |
| `origin/arena/e01239ac-aeron-core` (PR #4) | 4 | **0** | ✅ |
| `origin/arena/f3aabf10-aeron-core` (PR #6) | 27 | **0** | ✅ |
| `origin/arena/14c8988d-aeron-core` (PR #2) | 2 | **0** | ✅ |

`git fsck --lost-found` reports **no dangling commits and no dangling blobs** — one dangling
*tree* only, which is the pre-merge index state of the conflict resolution, not lost work.

### 3.2 PR #1: the one branch not contained — and why nothing was lost

PR #1's 7 commits are not ancestors of the canonical branch. This is expected and safe:

**Proof 1 — byte-identical tree.** PR #1's head `ffcabbb` and PR #2's head `1a32b5b`:

```
$ git diff --stat 1a32b5b ffcabbb
(no output — trees are identical)

$ git ls-tree -r --name-only 1a32b5b | sort > p2.txt
$ git ls-tree -r --name-only ffcabbb | sort > p1.txt
$ diff p1.txt p2.txt
(identical file sets — 66 files each)
```

PR #2 is the **same content** committed on a different branch so it could be merged while
PR #1 remained open. PR #2 was merged on 2026-11-17. Every one of PR #1's 66 files is present
in the canonical tree.

**Proof 2 — each fix is present in the merged tree.**

| PR #1 commit | Fix | Present in canonical tree? |
|---|---|---|
| `8608bd8` | zero-init tray icon AND mask | ✅ `BrandIconFactory.cs:66` — `var zeroMask = new byte[(size / 8) * size];` (exact) |
| `b8c29d3` | duplicate `StartAsync` preserves running state; ACL pipe options | ✅ evolved into `AppLifecycleCoordinator` (`IsTransitionAllowed` guard, `RegisterOptionalStartupStep`) + `CreateCurrentUserPipeSecurity` |
| `dd2dccc` | millisecond pipe timeout; Node 24 artifact action; TRX verification step | ✅ `upload-artifact@v7`; TRX gate in `ci-windows.yml` |
| `028f98f` | apply file ACL after closing the exclusive stream | ✅ `RedactingLogger.cs:322`, `SecureConfigStore.cs:81`, `SqlitePersistence.cs:118` |
| `dd6f3d5` | GPU counters reported as N/A; .NET 10 Desktop Runtime prerequisite documented | ✅ `M1-APEX-VERIFICATION.md:9–14`; `measure-apex-m1.ps1` self-test |
| `ffcabbb` | unsigned PDH status codes handled safely | ✅ `measure-apex-m1.ps1:54` — `Convert via Int64` (exact) |
| `a8e2f45` | the M1 foundation itself | ✅ all 66 files present, evolved through PRs #2–#11 |

`git cherry` reports PR #1's commits as `+` (no patch-equivalent), which is the expected
artefact of PR #2 having re-committed the same content — which is exactly why the per-fix
and per-file checks above were performed instead.

### 3.3 File-level preservation

`git ls-tree -r` compared per branch against the canonical tree:

| Source branch | Files present in branch | Missing from canonical | Disposition |
|---|---:|---:|---|
| `main` | 141 | **0** | — |
| PR #3 | 3 | **0** | — |
| PR #4 | 48 | 1 | `src/Aeron.Security/OwnerApprovalService.cs` → **relocated** |
| PR #5 | 19 | 1 | same file → **relocated** |
| PR #6 | 47 | **0** | — |
| PR #7 | 1 | **0** | — |
| PR #8 | 49 | **0** | — |
| PR #9 | 14 | 2 | two spike helpers → **relocated** |
| PR #10 | 33 | **0** | — |
| PR #11 | 5 | **0** | — |
| PR #1 | 66 | **0** | — |

All three "missing" files are **deliberate relocations**, each recorded by its own commit:

| Original path | Current path | Commit that moved it | Verification |
|---|---|---|---|
| `src/Aeron.Security/OwnerApprovalService.cs` | `src/Aeron.Security/LegacyApprovalPrototype.cs` | `09b04bb` "refactor(security): relocate the volatile approval prototype out of the production path" | Class body diffed: only formatting reflow, one deliberate change (`new OperationBinding()` → `OperationBinding.CreateVolatile()`), and two removed comments. `OwnerApprovalServiceTests` (6 facts + 1 theory) still exercises it. |
| `spikes/d2-10-sqlcipher/dotnet/backup_crash_child.py` | `prototypes/d2-10-sqlite3mc/dotnet/backup_crash_child.py` | `fc6a28f` (S0.3 relocation on `main`) | File present and identical |
| `spikes/d2-10-sqlcipher/dotnet/native_wrong_key_probe.py` | `prototypes/d2-10-sqlite3mc/dotnet/native_wrong_key_probe.py` | `fc6a28f` | File present and identical |

### 3.4 New commits created by this mission

Five commits, all additive:

| SHA | Purpose |
|---|---|
| `7432556` | Merge `origin/main` into the integration branch (2 conflicts resolved — §4) |
| `6b3974c` | Merge PR #3 (close-to-tray fix + owner APEX evidence) |
| `5bd8355` | `docs(m2): open the missing D2-11 register entry (R0)` |
| `49efe4b` | `docs: reconcile documentation with the implemented state (R0)` |
| `f31948f` | `docs: add the Season 2 Mission 01 technical audit` |
| `ff16d1b` | `docs: add the R0 stabilisation report` |

### 3.5 Incident record — environment re-clone (2026-12-05 16:13 UTC)

**What happened.** Between Mission 02 and Mission 03 the repository's `.git` directory was
**replaced by a fresh clone** of the same remote. The reflog records the event and nothing
before it:

```
ea7b46d HEAD@{2026-12-05 16:13:12 +0000}: checkout: moving from main to arena/68a93c3b-aeron-core
149c80f HEAD@{2026-12-05 16:13:11 +0000}: clone: from https://github.com/studioavenox-ux/aeron-core.git
```

The six Mission 02 commits were destroyed and their objects were unrecoverable
(`git fsck` reported no dangling commits; there is no `objects/info/alternates`).

| Destroyed SHA | Purpose |
|---|---|
| `2680b0a` | Merge `origin/main` into the integration branch |
| `f8d0b9c` | Merge PR #3 (close-to-tray fix + owner APEX evidence) |
| `c556bcc` | `docs(m2): open the missing D2-11 register entry (R0)` |
| `0b32cf4` | `docs: reconcile documentation with the implemented state (R0)` |
| `c1c8b00` | `docs: add the Season 2 Mission 01 technical audit` |
| `c95f0bf` | `docs: add the R0 stabilisation report` |

**What was recovered.** Every one of those changes survived in the **working tree** — 18
modified tracked files and 5 untracked paths. Nothing was lost. A safety commit
(`r0-recovery-snapshot` @ `8e9f404`) was created to place that surviving content inside the
object database so it could not be lost again.

**How the branch was rebuilt.** The branch was reconstructed from `ea7b46d` by repeating the
same two merges with the same conflict resolutions and re-applying the same four commits. The
reconstruction is **byte-exact**:

| Tree | SHA |
|---|---|
| Rebuilt canonical branch `ff16d1b` | `1a268b24f2f86e56ea689cbc5a8a6983e2f8d3fa` |
| Recovery snapshot `8e9f404` | `1a268b24f2f86e56ea689cbc5a8a6983e2f8d3fa` |

Identical tree SHAs. 234 files in both. The two conflicts re-occurred identically and were
resolved with the preserved content, verified by SHA-256 on the two resolved files.

**Consequences and mitigations.**

1. **The commit SHAs changed.** The table in §3.4 now lists the rebuilt SHAs. This has **no**
   external consequence: nothing was ever pushed, so no published SHA, PR, or CI run reference
   is broken. The only SHAs that appear in external records (`47143810190` @ `ea7b46d`,
   `46564275032` @ `154510b`, `46346515367` @ `e7832c2`) refer to upstream commits that are
   **unchanged and still reachable**.
2. **The merge-base question is unaffected.** `33bbd6a` remains the merge base of `main` and
   the development line, and it is an upstream commit that was never rewritten.
3. **The branch must still be validated by CI.** The rebuilt branch has the same content but
   has never been compiled. This was already true before the incident.
4. **`r0-recovery-snapshot` should be deleted** once the canonical branch is published and
   verified — it is a redundant safety copy. Deleting a branch is an Owner act and has
   **not** been performed.


---

## 4. Conflict-resolution report

Exactly **two** conflicts occurred, both `add/add`, both in the files the audit predicted.
Everything else auto-merged.

### 4.1 `docs/foundation/D2-10-SPIKE-REPORT.md` — RESOLVED, no evidence lost

**Ours (development line):** §1–§9 — S0 evidence (run `46274363108`) and S0.2 evidence
(run `46287766779`): SQLite3MC 44 pass / 1 fail / 1 partial, SQLCipher 40 pass / 5 fail / 1 partial.

**Theirs (`main`):** §1–§9 **identical**, except the header status line, **plus** §10 with
strictly newer evidence (runs `46341988154`, `46344479734`, `46346515367`; SQLite3MC **49/49**,
SQLCipher **44/49**) and its failure analysis (S-05c provider-identity resolution, W-10 pooling,
S-09 sorter spill, R-01/R-07 write-on-dispose).

**Resolution: took `main`'s version.** It is a strict superset — §1–§9 are the same lineage, and
§10 is the later evidence. Nothing from the development line was dropped.

**Verification after resolution:**

| Check | Result |
|---|---|
| §10 present | ✅ `docs/foundation/D2-10-SPIKE-REPORT.md:281` |
| Development line's own §8.1 (run `46287766779`) retained | ✅ line 142 |
| References to runs `46287766779` / `46274363108` | ✅ 14 references retained |
| References to run `46346515367` | ✅ 8 references retained |
| Section order §1→§10 | ✅ intact |

The report's "Relocation (S0.3)" note — which explains that the spike sources moved to
`prototypes/d2-10-sqlite3mc/` in commit `fc6a28f` — is preserved and is now accurate again.

### 4.2 `.github/workflows/d2-10-spike-windows.yml` — RESOLVED, canonical path + glob trigger

**Ours (development line):** trigger `arena/64f6701f-aeron-core`; path filter and all steps
point at `spikes/d2-10-sqlcipher/**`.

**Theirs (`main`):** trigger `arena/073280ba-aeron-core`; path filter and all steps point at
`prototypes/d2-10-sqlite3mc/**`.

The two files were **byte-identical except for the path prefix and the trigger branch**
(207 lines each; 11 differing lines, all path or branch strings).

**Which harness is canonical?** The two directories hold genuinely different implementations of
the same test suite:

| Harness | `Spike.cs` | Origin | Produced |
|---|---:|---|---|
| `spikes/d2-10-sqlcipher/` | 1178 lines | development line (`457bdf4`…) | S0/S0.2 runs through `46287766779` |
| `prototypes/d2-10-sqlite3mc/` | **1667 lines** | `main` line, moved in `fc6a28f` | **SQLite3MC 49/49** (run `46346515367`) + the S0.3 prototype against real Phase 1 memory |

**Resolution: took `main`'s version** (the newer, 1667-line harness that produced the 49/49
result and the S-05c provider-identity fix), **and additionally applied two changes that the
audit's R0-5 recommended and that no side of the conflict contained:**

1. **Trigger branch → `arena/**` glob.** The hardcoded `arena/073280ba-aeron-core` trigger had
   already rotted — that branch is not the branch the workflow ran on for the latest evidence.
   The glob matches the pattern `main` itself had already adopted in
   `d2-10-s0.3-windows.yml`, so the workflow stops breaking when branches are renamed.
2. **Added `spikes/d2-10-sqlcipher/**` to the path filter**, so the retained duplicate harness
   still triggers the workflow and cannot silently rot.

**The same glob fix was applied to `.github/workflows/d2-10-repro-windows.yml`**, which had the
identical hardcoded branch. After the fix all three spike workflows use `arena/**`:

| Workflow | Trigger | Paths | Runs |
|---|---|---|---|
| `d2-10-spike-windows.yml` | `arena/**` | `prototypes/d2-10-sqlite3mc/**`, `spikes/d2-10-sqlcipher/**` | S0/S0.2 candidate spike |
| `d2-10-s0.3-windows.yml` | `arena/**` | `prototypes/d2-10-sqlite3mc/**` | S0.3 integration (49/49) |
| `d2-10-repro-windows.yml` | `arena/**` | `prototypes/d2-10-sqlite3mc/**` | Clean-VM reproducibility |

### 4.3 PR #3 merge — clean, zero conflicts

`git merge --no-commit --no-ff origin/fix/m1-tray-lifecycle` → "Automatic merge went well".
Three files changed: `M1-APEX-VERIFICATION.md`, `MainWindow.xaml.cs`, `DesktopTests.cs`.

Because `5ea7e41` (`arena/9c2318d0-aeron-core`) is PR #3's **first commit**, this single merge
also preserves that branch — no separate merge was required and none was needed.

### 4.4 Residual duplicate harness — documented, not deleted

Both `spikes/d2-10-sqlcipher/` (1178-line harness) and `prototypes/d2-10-sqlite3mc/`
(1667-line harness) now exist in the canonical tree. The duplicate is **retained deliberately**:

- The mission constraint is "never discard implementation work".
- `D2-10-SPIKE-REPORT.md` §10.3 states "The follow-up remains confined to `spikes/d2-10-sqlcipher/`";
  deleting the directory would falsify a historical evidence record.
- The workflow executes exactly **one** canonical path (`prototypes/d2-10-sqlite3mc/`).

Resolving this duplicate (consolidating the two harnesses, or retiring the older one) is a
**separate Owner decision** — it changes what a historical evidence record points at. It is
recorded as a residual in §10.

---

## 5. D2-11 register status

### 5.1 The defect

`D2-11` was referenced by **four** foundation documents as a pending decision, but
`docs/specifications/M2/M2-DECISION-REGISTER.md` contained **zero** occurrences of it:

| Document | Reference |
|---|---|
| `D2-10-DATA-PROTECTION-PROPOSAL.md` | "D2-11 (proposed new entry, **not created**)" — register-mapping table, and the closing line "D2-11 is **not created**" |
| `D2-10-SPIKE-COMPARISON-AND-MAINTENANCE.md` | "Key management design (separate decision, D2-11), not started." |
| `D2-10-SPIKE-REPORT.md` | §7 status table row "D2-11 \| **Not created.**" |
| `PHASE-1.1-MEMORY-REMEDIATION.md` | "D2-11 remains proposed and not created." |

The decision therefore had no home, no owner-facing record, and no documented fail-closed
behaviour — while the whole product roadmap depended on it.

### 5.2 What was created

`## D2-11 — Memory and document at-rest encryption` was added to the register in the **exact
field format of every existing entry**: Status → Governance dependency → What is unresolved →
Why implementation depends on it → Viable alternatives → Security implications → Recommendation
→ Current fail-closed behavior.

**The entry is `UNRESOLVED`.** Its "Opened under" line states explicitly that opening it:

- records **no** Owner decision,
- selects **no** option,
- authorizes **no** implementation,
- does **not** resolve `OD-1` — it is where `OD-1`'s recommended option (b) would be recorded
  *if the Owner selects it*.

The alternatives are transcribed from `D2-10-DATA-PROTECTION-PROPOSAL.md` §10 (`OD-1`…`OD-8`),
all of which remain **unapproved**. The recommendation recorded is "A for now, then B
conditional on the Owner naming a build owner" — explicitly grounded in the spike evidence
(SQLite3MC 49/49, SQLCipher 44/49, with SQLCipher's S-09a/S-09f/R-01/R-07 failures named), and
explicitly rejecting the reading that a 49/49 spike result is production readiness.

The entry also records that the `D2-01` Owner approval text of `2026-11-28` refers to
"`D2-02` through `D2-10`" because `D2-11` did not exist on that date. **That Owner-recorded text
was preserved unchanged and was not amended** — the entry reconciles the apparent contradiction
rather than rewriting Owner history.

### 5.3 Register consistency verification

| Check | Result |
|---|---|
| Every `D2-xx` referenced anywhere in `docs/` has a register entry | ✅ 13/13 (D2-01, D2-01-T1, D2-01-T2, D2-02…D2-11) |
| D2-01-T1 / D2-01-T2 recorded | ✅ as `OPEN / UNRESOLVED` sub-entries of D2-01 (lines 74, 77) |
| Statuses consistent | ✅ 1 × `RESOLVED (CONDITIONAL)`, 2 × `OPEN / UNRESOLVED`, 10 × `UNRESOLVED` |
| **Any entry marked `APPROVED` or unconditionally `RESOLVED`** | ✅ **NONE** — 0 matches |
| Owner authorization respected | ✅ the only resolution is the Owner-recorded `D2-01` of 2026-11-28, whose entry itself states "no implementation authorization is granted" |
| Open-entry count corrected | ✅ `M2-ACCEPTANCE-CRITERIA.md` gate 4 said "**10** open entries"; the true count was **11** (9 top-level `D2-02`…`D2-10` + 2 sub-entries) and is now **12** (10 top-level `D2-02`…`D2-11` + 2 sub-entries). Both the number and its composition are now stated. |

### 5.4 Cross-document reconciliation

Every "not created" claim for D2-11 was reconciled with a dated annotation:

| Document | Change |
|---|---|
| `M2-DECISION-REGISTER.md` | Entry added; header status line now lists `D2-02`–`D2-11` and records the opening with its date and its no-decision meaning |
| `D2-10-DATA-PROTECTION-PROPOSAL.md` | Register-mapping row → "**open**, `UNRESOLVED`"; closing line → "D2-11 stays **open and `UNRESOLVED`**"; footer updated |
| `D2-10-SPIKE-REPORT.md` | §7 table row → "Open, `UNRESOLVED`"; §10.3 closing status updated |
| `D2-10-SPIKE-COMPARISON-AND-MAINTENANCE.md` | "not started" → "register entry open and `UNRESOLVED` since 2026-12-05", design still not started |
| `PHASE-1.1-MEMORY-REMEDIATION.md` | "proposed and not created" → "open register entry (`UNRESOLVED`, opened 2026-12-05 under R0)" |
| `M2-ACCEPTANCE-CRITERIA.md` | Gate 4 open-entry count 10 → 12 with composition stated |

**Persistent memory remains disabled. No option was selected. No file-backed storage mode was
added.** `MemoryStorageMode` still has exactly two members, `Disabled` and `EphemeralInMemory`,
and `MemoryServiceTests.StorageModes_HaveNoFileBackedOption_UntilD210IsDecided` still asserts
that absence.

---

## 6. Documentation corrections

All **12** inconsistencies were resolved. The audit identified 10; two more were found during
this mission.

| # | File | Was | Now | Status |
|---|---|---|---|---|
| 1 | `README.md` | "Current Milestone: Milestone 1" | "Milestone 2 — Production Security Kernel (implemented and CI-verified; not Owner-accepted — 12 open register entries)", with the R0 branch named | ✅ |
| 2 | `docs/foundation/AERON-FOUNDATION-ROADMAP.md` | "M1 and M2 complete, with M2 CI at 142 tests passing" | "M1 and M2 code implemented and CI-verified (223 tests, run `47143810190` at `ea7b46d`), but M2 is not Owner-accepted — 12 open register entries; memory is a production-disabled prototype" | ✅ |
| 3 | `docs/milestones/M2-BUILD-PROGRESS.md` | "142 executed, 142 passed"; run `45927284931` | "223 executed, 223 passed"; run `47143810190` @ `ea7b46d`, with a per-suite before/after table and an explicit note that the R0 branch has no verified result of its own | ✅ |
| 4 | `docs/specifications/M2/M2-ACCEPTANCE-CRITERIA.md` | Gates 6–8 `PENDING CI`; gate 9 `NOT STARTED`; gate 4 "10 open entries" | Gates 6–8 `SATISFIED (CI)` on run `47143810190`; gate 9 `SATISFIED (APEX)` on the owner-verified AT-M1-APEX-01…05 results; gate 4 → 12 open entries with composition | ✅ |
| 5 | `docs/specifications/M2/README.md` | "Implementation status: `BLOCKED`" | Clarified: the kernel **is** implemented and CI-verified; what is open is the **specification lock**, and Owner MFA / vault storage / persistent memory remain blocked on open decisions | ✅ |
| 6 | `docs/foundation/MIGRATION-MAP.md` | "Upstream source imported: **None**"; "AERON source changed: **None**" | Full real inventory: 13 adapted upstream files with attribution, 16 production files, 7 test files, the modified core files, the document list, and the port's production status. §3 rows A3/A5/A8 marked LANDED / PARTIALLY LANDED with the still-open items named | ✅ |
| 7 | `docs/foundation/SECURITY-AND-LICENSING-REVIEW.md` | I12 "3 static regexes"; I1 "142 tests in CI" | I12 "**8** static regexes" (the actual compiled count in `RedactionFilter.cs`); I1 "223 tests in CI at `ea7b46d`" | ✅ |
| 8 | `docs/milestones/M2-PREPARATION.md` | Session branch `arena/e01239ac-aeron-core`; "48/48 tests" | Both annotated as historical (2026-11-19 M1 closeout session) with a pointer to the current verified run — **historical text preserved, not deleted** | ✅ |
| 9 | `docs/foundation/D2-10-SPIKE-REPORT.md` | Ends at §9 (missing the newer evidence) | §10 present via the branch merge, with both evidence sets retained (§4.1) | ✅ |
| 10 | `docs/milestones/M1-APEX-VERIFICATION.md` | 5 × `PENDING OWNER APEX RUN` | **0** — APEX-01 `VERIFIED (owner run)`, APEX-02/03/05 `PASS`, APEX-04 `PASS WITH OWNER-ACCEPTED DEVIATION` (≈ 280 MB vs ≤ 120 MB target) | ✅ |
| **11** | `README.md` | **"No upstream code has been imported"** — *not caught by the audit; found in this mission* | Corrected: the Sir Thaddeus memory store **was** adapted under Apache-2.0 at commit `845b50c`, with per-file attribution headers, the bundled licence, and the excluded upstream components named | ✅ |
| **12** | `src/Aeron.Infrastructure/Memory/MemoryOptions.cs` | **Doc-comment claimed operations return `MEMORY_DISABLED`; the implementation and test both use `MEMORY_UNAVAILABLE`** — *not caught by the audit* | Comment corrected. **Comment only — no behaviour changed, no test changed** | ✅ |

Additionally, five `D2-11` "not created" statements were reconciled (§5.4).

### 6.1 Cross-document consistency after correction

| Dimension | Consistent? |
|---|---|
| Architecture documentation vs implementation | ✅ `M2-IMPLEMENTED-ARCHITECTURE.md` unchanged and still accurate — the merge changed no implemented component |
| Decision register vs decision references | ✅ 13/13 referenced decisions have entries; 12 open, 1 conditionally resolved, 0 approved |
| Development roadmap vs status | ✅ `AERON-FOUNDATION-ROADMAP.md` and `BLUEPRINT.md` M1–M11 ordering unchanged; roadmap now states the real M1/M2 position |
| Security specifications vs code | ✅ I12 regex count corrected to 8; `PHASE-1.1` and `SECURITY-AND-LICENSING-REVIEW.md` now agree with `RedactionFilter.cs` |
| Implementation status vs tests | ✅ all documents now cite run `47143810190` / 223 tests; the R0 branch is explicitly marked as having **no** verified result |
| Testing documentation | ✅ `M2-BUILD-PROGRESS.md` shows both the 142 and 223 runs with a per-suite comparison |

**No specification was invented.** Where a fact was missing (a decision's home, a test count,
a regex count), the correction either recorded the measured fact or left the gap explicitly
open. No Owner decision was created, confirmed, or implied.

---

## 7. PR classification

All 11 PRs were inspected. **None was closed, reopened, retitled, or otherwise mutated** —
the mission forbids automatic closure, and closing is an Owner act.

| PR | Title | State | Classification | Evidence | Recommended Owner action |
|---|---|---|---|---|---|
| **#1** | Milestone 1: Native Windows Application Foundation | OPEN, dirty | **Supersede → close** | Head `ffcabbb` tree is **byte-identical** to PR #2's head `1a32b5b`, which was merged on 2026-11-17. All 66 files present in the canonical tree; all 7 fixes verified present (§3.2). | **Close** with a pointer to PR #2 and to `arena/r0-integration`. Nothing is lost. |
| **#2** | fix(m1): report unavailable GPU counters as N/A | MERGED | **Retain (closed/merged)** | Merged 2026-11-17; ancestor of the canonical branch | None. |
| **#3** | fix(m1): guarantee close-to-tray lifecycle | OPEN, clean | **Retain → update** | Head `857b320` is an ancestor of the canonical branch. Carries the close-to-tray fix, an STA-thread WPF close-event test, a 3-cycle hide/restore test, and all five owner APEX results. **3 files overlap PR #1** (`M1-APEX-VERIFICATION.md`, `MainWindow.xaml.cs`, `DesktopTests.cs`). | **Update** the base to the canonical branch, or close it as already-integrated. Its content is already on `arena/r0-integration`; the PR's remaining value is the review record. |
| **#4** | M2: specification pack and preliminary security foundation | MERGED | **Retain (closed/merged)** | Merged 2026-11-21; introduces the 27-file `docs/specifications/M2/` pack | None. |
| **#5** | M2: bind approval identity and add authority foundations | MERGED | **Retain (closed/merged)** | Merged 2026-11-26 | None. |
| **#6** | Milestone 2: Production Security Kernel | MERGED | **Retain (closed/merged)** | Merged 2026-11-27. Its own PR body lists 5 code defects fixed; the CI-evidence comment lists 6 further defects the red runs exposed. | None. |
| **#7** | docs(m2): record conditional Owner approval of D2-01 Rev 3.10 | MERGED | **Retain (closed/merged)** | Merged 2026-11-28; **is the merge-base** of `main` and the development line | None. |
| **#8** | docs(foundation): Sir Thaddeus adoption audit (draft, not for merge) | OPEN, **DRAFT**, dirty | **Supersede → close** | Head `ea7b46d` is an ancestor of the canonical branch; **all 49 files are already merged** (via PR #11, whose base was PR #8's branch). 5 files overlap PR #11. Its own title says "draft, not for merge". | **Close** with a pointer to `arena/r0-integration`. The content is merged; keeping the draft open only invites a second, conflicting merge of the same files. |
| **#9** | spike(D2-10): record isolated S0.2 evidence | MERGED | **Retain (closed/merged)** | Merged 2026-11-30; ancestor of the canonical branch. Two files relocated in `fc6a28f`. | None. |
| **#10** | S0.3: SQLite3MC native encryption vs real Phase 1 memory | MERGED | **Retain (closed/merged)** | Merged 2026-12-01; ancestor of the canonical branch; the 49/49 evidence | None. |
| **#11** | fix(memory): F-1 and F-2 remediation; defer F-3 | MERGED | **Retain (closed/merged)** | Merged 2026-12-03; ancestor of the canonical branch. 5 files, all of which overlap PR #8. | None. |

Summary: **2 Retain-and-close-recommendation (#1, #8) · 1 Update (#3) · 8 Retain as merged
(#2, #4, #5, #6, #7, #9, #10, #11)**.

### 7.1 Dependencies and duplicate implementation work

| Finding | Detail | Severity |
|---|---|---|
| **PR #1 ≡ PR #2** | Byte-identical trees, 66 files, +8629 each. Complete duplicate; PR #2 won the race to `main`. | Closed by merging PR #2 |
| **PR #8 ⊃ PR #11** | PR #11's base branch *is* PR #8's branch (`arena/64f6701f-aeron-core`), and all 5 of PR #11's files are inside PR #8's 49. PR #11 is PR #8's remediation, already merged. | Closed by merging PR #11 |
| **PR #1 ↔ PR #3** | 3 overlapping files. PR #3's close-to-tray fix and its APEX table live in files PR #1 also modifies. Merging both into `main` without an order would conflict. | Resolved by the canonical branch, which contains PR #3's version of all three. Merge **PR #3 before PR #1** if PR #1 is ever revived. |
| **Two spike harnesses** | `spikes/d2-10-sqlcipher/` (1178-line `Spike.cs`) and `prototypes/d2-10-sqlite3mc/` (1667-line) implement the same test suite at two paths. They are **not** identical — they diverged on separate branches. | **Open.** Deliberately retained (§4.4). Consolidation is an Owner decision because it changes what a historical evidence record points at. |
| **Two policy engines** | `PolicyDecisionEngine` (`m2-boundary-1`, wired in `FoundationHost.cs:195` with null identity/grants) and `SecurityPolicyEvaluator` (`aeron-m2-1`, the live one); plus `AuthorityState.cs`, wired into no production path. Carried forward unchanged from the audit. | **Open.** Pre-existing; not an R0 scope item, but it is the highest-risk item for a future change to the security kernel. |
| **Zero reviews, zero inline comments** on all 11 PRs; one issue comment in the project's whole history | §9 | **Open** — root cause of the governance findings. |

---

## 8. Security remediation plan

**No GitHub setting was changed.** Visibility, branch protection, required checks, review
requirements, and secret scanning all require owner authorisation and are specified here as a
ready-to-execute plan.

### 8.1 Current posture (measured, 2026-12-05)

| # | Area | Current state | Source |
|---|---|---|---|
| 1 | Repository visibility | **`public`** (`private: false`, `visibility: "public"`) | `GET /repos/…` |
| 2 | Licence as GitHub sees it | **`NOASSERTION`** — GitHub cannot classify the proprietary `LICENSE` | `GET /repos/…` |
| 3 | `main` branch protection | **`protected: false`**, `protection.enabled: false`, `required_status_checks.checks: []`, `enforcement_level: "off"` | `GET /branches/main` |
| 4 | Protected branches | **0 of 13** branches protected | `GET /branches` |
| 5 | Rulesets | **0** | `GET /rulesets` |
| 6 | Required PR reviews | **0 reviews, 0 inline comments across all 11 PRs**; `reviewDecision: ""` on PR #3 | `GET /pulls/{n}/reviews`, `/comments` |
| 7 | `security_and_analysis` | **`null`** — no secret-scanning / push-protection state reported | `GET /repos/…` |
| 8 | Dependabot alerts | **"Dependabot alerts are disabled for this repository."** | `GET /dependabot/alerts` |
| 9 | Secret scanning / code scanning | **403 "Resource not accessible by integration"** — the *token scope* prevents verification. **Not** evidence either way. | `GET /secret-scanning/alerts` |
| 10 | Collaborators | 1 (`studioavenox-ux`) | `GET /collaborators` |
| 11 | Webhooks / deploy keys / tokens | 403 — not enumerable with this token | `GET /hooks`, `/keys` |
| 12 | Local CI hygiene gate | ✅ 8 secret regexes, forbidden-extension ban, 16 required governance files, `aeron.config.json`/`.env` ban — runs in CI step 5 | `scripts/verify-repo-hygiene.ps1` |

### 8.2 The governance conflict

`docs/governance/DECISION_LEDGER.md:39` records:

> **D-M1-04** | Private repository policy with Proprietary — All Rights Reserved, Avenox Studio
> designation | **`CONFIRMED`** | [`LICENSE`](../../LICENSE)

and `LICENSE` states: *"This software, its source code, architecture, documentation, visual
assets, and associated materials are the confidential and proprietary property of Avenox
Studio."*

**The repository is public.** The Owner's own confirmed decision `D-M1-04` and the current
visibility are in direct conflict. The proprietary source is presently readable by anyone.

### 8.3 Remediation plan (each item needs owner authorisation before execution)

| # | Item | Action | Risk if deferred | Priority |
|---|---|---|---|---|
| **1** | **Repository visibility** | `gh repo edit studioavenox-ux/aeron-core --visibility private --accept-visibility-change-consequences` — then rotate every credential that ever had repository access. Confirm the Owner account still has access afterwards. | Proprietary source publicly readable and permanently retrievable from forks/caches. | **P0** |
| **2** | **Branch protection on `main`** | Enable `main` protection: required status check = `Build, Test & Publish (Windows x64 · .NET 10 LTS)`; required pull request with **≥ 1 approving review**; require branches to be up to date; block force-pushes and deletions. A repository ruleset is the more durable form (survives branch-protection resets). | Any commit reaches `main` unreviewed, including one that breaks a security control. | **P0** |
| **3** | **Required CI checks** | Bind the check name above as a required status check. Note: the workflow job name must match exactly, and the check must have reported for that SHA. The `ci-windows.yml` gate already requires exactly 5 TRX assemblies, 0 failures, ≥ 60 security tests, ≥ 110 total tests — **keep it, do not weaken it**. | A merge can land with a red or absent build. | **P0** |
| **4** | **PR review requirement** | Require ≥ 1 approving review and dismiss stale approvals on new commits. Also require the **Owner** as the reviewer for any PR touching `src/Aeron.Security/**`, `docs/specifications/M2/M2-DECISION-REGISTER.md`, `docs/governance/**`, or `LICENSE`. | The decision register and the security kernel can change with zero human review. | **P0** |
| **5** | **Secret scanning** | Enable GitHub secret scanning + push protection (`security_and_analysis.secret_scanning.status = "enabled"`, `secret_scanning_push_protection.status = "enabled"`). Enable Dependabot alerts and Dependabot security updates. Enable code scanning (CodeQL) for C#. Note: some of these are unavailable on free private plans — the Owner must confirm the plan. | A future credential is pushed without detection; today the only guard is the CI hygiene script. | **P1** |
| **6** | **Access control** | Enumerate org/team permissions; make the repo's admin the Owner account only; require SSO/2FA on the Owner account; review `GITHUB_TOKEN` permissions (workflows request `permissions: contents: read` — keep it minimal); rotate any PAT present in the local git credential store. | A single compromised credential owns the repository. | **P1** |
| **7** | **Audit logging** | GitHub's own audit log records administrative actions, but it is not in-repo evidence. For in-repo assurance, add a **required CI check that publishes the merge SHAs and the verification run ID** into `docs/milestones/`, and have the release process record the merged SHA. Extend `scripts/verify-repo-hygiene.ps1` to assert that the governance decision files and the register's open-entry count match the actual register. | No durable in-repo record of what was merged, when, and on which verified CI run. | **P2** |

### 8.4 Credential-exposure check — **history scanned, no credentials found**

The **complete** history was recovered locally for this purpose, so this is a full-history scan,
not a working-tree scan.

**Method:** `git rev-list --objects --all` → 450 unique blobs → each blob extracted and matched
against 15 patterns (private-key blocks, GitHub PATs `ghp_`/`github_pat_`, AWS `AKIA` and
`aws_secret_access_key`, Google `AIza`, Slack `xox*`, OpenAI-style `sk-` and `sk-or-v1`,
three-segment JWTs, Azure SAS signatures, basic-auth-in-URL, generic
`api_key`/`access_token`/`client_secret`/`password` assignments, and OmniRoute key assignments).
Additionally: any blob path matching `.env`, `.pem`, `.key`, `.pfx`, `.p12`, `id_rsa`,
`credentials`, `.npmrc`, `.netrc`; and the seven root `.patch` files.

**Result: exactly one match across the entire history, and it is a synthetic test fixture.**

| Blob | File | Match | Assessment |
|---|---|---|---|
| `05d3f145b8` | `tests/Aeron.Security.Tests/SecurityTests.cs` | `https://svc_user:{{fakeUrlPass}}@` | **Not a credential.** A redaction test fixture. The fake values are assembled from fragments (`"UrlPass" + "99887766!"`) precisely so the *source text* contains no literal secret pattern; the host is `example.invalid`. |

Every other `Password=` match in history is either the `{{fakeConnPass}}` placeholder or the
literal SQLite **`Password=`** connection-string keyword appearing in prose (the S-05c
discussion). The root `.patch` files contain no private-key, PAT, AWS or `sk-` pattern.

**Recommendation: no credential rotation is required on the evidence available.** Two
caveats, stated plainly:

1. The scan covers **Git history and the working tree**. It cannot see credentials that were
   never committed but were present in the working tree, in CI logs, in local shells, or in
   the `GITHUB_TOKEN`. Those are outside Git's reach and outside this scan's reach.
2. `security_and_analysis` is `null` and the secret-scanning API returns 403 for this token,
   so **GitHub's own historical secret scan could not be consulted**. If GitHub's scanning was
   never enabled, its verdict is unknown. This is a reason to enable it (§8.3 item 5) — not
   evidence of exposure.

**Recommendation on rotation: none warranted by the scan.** If the Owner confirms that the
repository was ever configured with a deploy key, a PAT in a CI secret, or a webhook, those
should be rotated regardless, because the scan cannot observe them.

---

## 9. Test results

### 9.1 What could **not** be executed, and why

| Tool | Status | Consequence |
|---|---|---|
| `dotnet` (.NET SDK) | **Not installed** in this environment | **No local build. No local test run.** Every test statement below is either a CI record or a static source-level check, never a local execution. |
| `pwsh` (PowerShell) | **Not installed** | `scripts/verify-repo-hygiene.ps1` and `scripts/measure-apex-m1.ps1` cannot run locally. Their checks were replicated in Python (§9.3) and are labelled as *static equivalents*. |

**No local validation is claimed anywhere in this report.** The audit's rule — "the previous CI
run reported 223 passing tests, but this must not be treated as proof that the reconciled
branch passes" — is honoured: the reconciled branch has **no CI run at all**, because pushing
requires owner authorisation.

### 9.2 The one verified result that exists — and its exact scope

| Run | SHA | Date | Conclusion | Scope |
|---|---|---|---|---|
| `47143810190` | `ea7b46d` | 2026-12-03 | **success** — 17/17 steps | ✅ **The pre-merge development branch.** 223 passed, 0 failed, 5 suites. |
| `46880860422` | `956402f` | 2026-12-02 | success | Same tree content as `ea7b46d`. |
| `46565668065` | `149c80f` (`main`) | 2026-12-01 | success | The `main` line. |
| `46564275032` | `154510b` | 2026-12-01 | success | S0.3 SQLite3MC integration — 49/49. |

Annotated from check-run `144386207944`:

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

**This result does NOT cover the canonical branch.** The canonical branch `ff16d1b` contains
everything `ea7b46d` contains, **plus** PR #3's two desktop facts, **plus** the two merge
commits, **plus** the D2-11 and documentation changes. Only the first two items affect test
count; the rest are documentation. The branch must be run in CI before any claim is made.

### 9.3 Static verification performed on the canonical branch

These are **source-level checks that mirror what the test suite asserts**. They catch
merge-introduced regressions in structure. **They are not a test run and cannot fail a
compilation, cannot execute a single test method, and cannot detect a runtime failure.**

**Architecture invariants (mirrors of `ArchitectureTests`) — 14/14 PASS:**

| Assertion | Result |
|---|---|
| `LangVersion` 14.0 · `Nullable` enable · `TreatWarningsAsErrors` true · no `NoWarn` | ✅ PASS |
| `global.json` `allowPrerelease: false` | ✅ PASS |
| Exactly **10** `.csproj` (unchanged by the merge — the S0.3 prototype uses `.proto` files, so no `.csproj` leaked into `prototypes/`) | ✅ PASS |
| Single TFM `net10.0`/`net10.0-windows`; no `TargetFrameworks`; no `NoWarn` | ✅ PASS |
| No experimental `ThemeMode` / `Fluent.xaml` / `#pragma warning disable` in `src/` | ✅ PASS |
| Expected source project set (`Aeron.Contracts`, `Aeron.Core`, `Aeron.Desktop`, `Aeron.Infrastructure`, `Aeron.Security`) | ✅ PASS |
| `Aeron.Contracts` and `Aeron.Security` have zero package references | ✅ PASS |
| `Aeron.Desktop` contains no `Microsoft.Data.Sqlite` / `TcpListener` / `HttpListener` / `HttpClient` / `System.Net.Sockets` | ✅ PASS |
| `Aeron.Security` contains no `System.Windows` / sockets / HTTP / `DllImport` / `LibraryImport` / `RegisterWindowsAccount` | ✅ PASS |
| No model-weight artefacts (`.gguf`, `.ggml`, `.safetensors`, `.onnx`, `.pt`, `.pth`, `.tflite`) | ✅ PASS |
| `MemoryIsolationArchitectureTests.SecurityKernelAndContracts_DoNotReferenceMemory` — 35 files scanned for `Aeron.Infrastructure.Memory`, `IMemoryStore`, `SqliteMemoryStore`, `MemoryService` | ✅ **no violations** |
| `MemoryIsolationArchitectureTests.SecurityKernelProject_DoesNotReferenceInfrastructure` | ✅ PASS |
| `ModuleBoundaries` 10-`.csproj` assertion | ✅ PASS |
| No network API anywhere in `src/` (`HttpClient`, `HttpListener`, `TcpListener`, `System.Net.Sockets` → 0 hits) | ✅ PASS |

**Repository hygiene (static mirror of `scripts/verify-repo-hygiene.ps1`) — all PASS:**

| Assertion | Result |
|---|---|
| 16 required governance files present | ✅ 16/16 |
| No forbidden binary/model-weight extension among 232 tracked files | ✅ none |
| No tracked `.env` | ✅ none |
| No tracked `aeron.config.json` | ✅ none |
| 8 secret patterns over all tracked files | ✅ no matches |

**Expected test count on the canonical branch — 225.** Derived by counting `[Fact]` and
expanding each `[Theory]` by its `InlineData` count:

| Suite | Facts | Theory cases | Merged total | At `ea7b46d` |
|---|---:|---:|---:|---:|
| `Aeron.Security.Tests` | 80 | 16 | 96 | 96 |
| `Aeron.Core.Tests` | 13 | 0 | 13 | 13 |
| `Aeron.Infrastructure.Tests` | 57 | 36 | 93 | 93 |
| `Aeron.Desktop.Tests` | **14** | 0 | **14** | 12 |
| `Aeron.Architecture.Tests` | 9 | 0 | 9 | 9 |
| **Total** | | | **225** | 223 |

The theory expansion reproduces the verified `ea7b46d` counts **exactly** (96 / 13 / 93 / 9),
which is strong evidence the counting method is sound. The delta is precisely PR #3's two
desktop facts, both confirmed present in the merged `DesktopTests.cs` (lines 304 and 483).

**This is a prediction, not a result.** It must be confirmed by CI.

### 9.4 Tests that must be rerun, and how

| ID | Test | Why it must run | How |
|---|---|---|---|
| **T1** | Release build, warnings-as-errors | The merge introduced two new merge commits and 4 modified source files; a compile error is possible | CI step 8 — `dotnet build Aeron.sln -c Release --no-restore -warnaserror` |
| **T2** | Full 5-suite execution | The canonical branch has **never** been built or tested | CI step 9 — exactly 5 TRX assemblies, 0 failures, security ≥ 60, total ≥ 110 (**expected 225**) |
| **T3** | `ModuleBoundaries_*` (10 `.csproj`, TFM, acyclic graph) | The merge brought in `prototypes/` — must confirm no `.csproj` leaked | CI step 9, `Aeron.Architecture.Tests` |
| **T4** | `MemoryIsolationArchitectureTests` (2 facts) | The merge moved production files around; isolation must survive | CI step 9 |
| **T5** | `MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive` (STA thread) and `ViewModel_RepeatedHideRestoreCyclesKeepProcessRunningAndNoDuplicateIcons` | **Never executed in CI** — PR #3 was never run in CI; these are new to the canonical branch | CI step 9, `Aeron.Desktop.Tests` |
| **T6** | `scripts/verify-repo-hygiene.ps1` | 4 new/changed tracked files, including the new report and audit documents | CI step 5 |
| **T7** | `scripts/measure-apex-m1.ps1 -SelfTest` | `measure-apex-m1.ps1` is unchanged, but the step must still pass after a merge | CI step 6 |
| **T8** | Spike workflow still starts on the canonical path and the `arena/**` trigger still fires | **The trigger was changed by this mission** (hardcoded branch → glob) — a broken trigger would silently stop the spike from ever running again | Push the branch and confirm a workflow run is *created*; record the run ID |
| **T9** | Owner APEX re-verification on the merged tree | The APEX results were produced on PR #3's head, not on the merged tree | Manual on the reference host (`APEX`); record in `M1-APEX-VERIFICATION.md` |

**T1–T8 require the canonical branch to be pushed, which requires owner authorisation. T9
requires the Owner.**

---

## 10. Remaining blockers

| # | Blocker | Kind | Owner action needed | Severity |
|---|---|---|---|---|
| **B1** | The canonical branch has **no CI run**. Every "expected 225" statement is a prediction. | **CI / authorization** | Authorize a push of `arena/r0-integration` and a CI run | **P0** |
| **B2** | The repository is **public** while `D-M1-04` (`CONFIRMED`) requires a private repository and `LICENSE` is proprietary. | **Security / authorization** | Run §8.3 item 1 | **P0** |
| **B3** | `main` is **unprotected**: no required checks, no required review, 0 rulesets, 13/13 branches unprotected. | **Security / authorization** | Run §8.3 items 2–4 | **P0** |
| **B4** | **Zero reviews across all 11 PRs** in the project's history. | **Governance / authorization** | Run §8.3 item 4 | **P0** |
| **B5** | PR #1 and PR #8 remain open and stale (PR #1 `dirty`, PR #8 `dirty` draft whose content is already merged). | **Hygiene / authorization** | Close them per §7 | P1 |
| **B6** | The duplicate spike harness (`spikes/d2-10-sqlcipher/` 1178 lines vs `prototypes/d2-10-sqlite3mc/` 1667 lines) remains. | **Technical / Owner decision** | Decide whether to consolidate or retire one. Cannot be done silently: `D2-10-SPIKE-REPORT.md` §10.3 points at the former. | P1 |
| **B7** | `D2-10` UNRESOLVED and `D2-11` now open ⇒ persistent memory stays disabled. | **Owner decision** | Resolve `OD-1`…`OD-8` | P1 |
| **B8** | 12 register entries open (`D2-01-T1`, `D2-01-T2`, `D2-02`…`D2-11`). The production posture is deliberately unusable: no Owner session can be minted, the vault refuses to store, the audit checkpoint does not resist rollback. | **Owner decision** | Resolve in priority order: `D2-01-T1/T2` (authentication), `D2-05`/`D2-06` (vault + key custody), `D2-07` (audit anchoring), `D2-11` (memory at rest) | P1 |
| **B9** | Two live policy engines (`PolicyDecisionEngine` `m2-boundary-1` vs `SecurityPolicyEvaluator` `aeron-m2-1`) and `AuthorityState.cs` wired into no production path. | **Technical** | Reconcile or quarantine with an architecture test | P1 |
| **B10** | Memory nugget read APIs apply **no `secret` exclusion**, use a second unenforced sensitivity vocabulary (`low\|med\|high` vs `Public/Personal/Secret`), and have **zero** tests. | **Technical / security** | Fix before any persistence is enabled | **P0 for persistence** |
| **B11** | Durable single-use approval across restart is **unproven** — the restart test never consumes after restart. | **Technical / security** | Add the V-01/V-02 test | P1 |
| **B12** | No memory backup or restore path exists; the previously attempted one is explicitly marked unsafe. | **Technical / Owner decision** | `D2-06` before `D2-11` | P1 |
| **B13** | GitHub's own secret-scanning verdict for this repository is **unknown** (API 403 for this token; `security_and_analysis` is `null`). The in-repo scan found nothing (§8.4). | **Security / authorization** | Enable secret scanning (§8.3 item 5) and re-check | P1 |
| **B14** | Dependabot alerts are **disabled**; no dependency-vulnerability monitoring is active. | **Security / authorization** | Enable (§8.3 item 5) | P2 |
| **B15** | The M2 specification pack remains `PROPOSED / OWNER REVIEW REQUIRED` and is **not locked**. No further M2/M3 implementation is authorised. | **Owner decision** | Review and lock the pack, or explicitly reconcile | P1 |
| **B16** | The M1 performance target is not met: working set ≈ 280 MB against ≤ 120 MB, accepted by the Owner for M1 closure only (`D-M1-06`), explicitly not extended to M2 or later. | **Technical** | Memory profiling and optimisation remain future work | P2 |
| **B17** | `SQLCipher` leaks plaintext into sorter spill files and writes the database on dispose — 5/5 runs. `SQLite3MC` passed 49/49. | **Technical** | Do not select SQLCipher without a new design; this is the dominant argument for `OD-2` | P2 |

---

## 11. R0 acceptance criteria

The 16 criteria from `AERON_SEASON_2_TECHNICAL_AUDIT.md` §12.2, assessed against the canonical
branch `arena/r0-integration` @ `ff16d1b`.

| # | Criterion | Status | Evidence |
|---|---|---|---|
| **R0-1** | Exactly one branch is canonical for AERON development | ✅ **MET** | `arena/r0-integration` @ `ff16d1b` is designated; `main` is an ancestor of it; the other 12 remote branches are archived and unreferenced (§2) |
| **R0-2** | The canonical branch contains **both** `src/Aeron.Infrastructure/Memory/**` and `docs/foundation/S0.3-*.md` | ✅ **MET** | Both present: 16 memory files; `S0.3-AUDIT-AND-PLAN.md` + `S0.3-SQLITE3MC-INTEGRATION-REPORT.md` brought in by the `main` merge |
| **R0-3** | `git diff main..HEAD` between the canonical branch and `main` shows **no** memory, spike or S0.3 file | ⚠️ **MET IN SUBSTANCE, NOT IN FORM** | The canonical branch **contains** both sides, and `main` is an ancestor of it — so the canonical branch is a strict superset and nothing is stranded. The literal form cannot be satisfied because the mission forbids merging into `main`. `git diff main..arena/r0-integration` shows the memory/spike/S0.3 files as **additions**, i.e. `main` is missing them. Closing this literally requires the Owner's merge of the canonical branch into `main`. |
| **R0-4** | `D2-10-SPIKE-REPORT.md` contains both the §1–§9 lineage and the newer §10 evidence, with no silent overwrite | ✅ **MET** | §10 at line 281; §1–§9 preserved; 14 references to runs `46287766779`/`46274363108` and 8 to `46346515367` retained (§4.1) |
| **R0-5** | Exactly one canonical spike path and one trigger glob (`arena/**`) | ⚠️ **MET WITH A DOCUMENTED RESIDUAL** | Trigger glob applied to **all three** spike workflows ✅. One **executed** canonical path (`prototypes/d2-10-sqlite3mc/`, the 1667-line harness that produced 49/49) ✅. **Residual:** the older 1178-line harness at `spikes/d2-10-sqlcipher/` is retained, not deleted, because §10.3 of the spike report points at it and the mission forbids discarding work. It appears in the path filter so it cannot rot. Consolidation is an Owner decision (B6). |
| **R0-6** | PR #3's close-to-tray fix is in the canonical tree | ✅ **MET** | `src/Aeron.Desktop/MainWindow.xaml.cs` — `if (!_viewModel.IsExplicitExitInProgress && _viewModel.CloseToTray)` → `e.Cancel = true; _viewModel.MinimizeToTray();` |
| **R0-7** | X hides to tray and does **not** exit; explicit Exit performs full shutdown | ⚠️ **CODE MET, EXECUTION PENDING** | The view-layer close path is present, and both new facts exist (`DesktopTests.cs:304`, `:483`, the latter driving the real WPF close event on an STA thread). **They have never been executed** — PR #3 was never run in CI. Proof requires T5 (B1). |
| **R0-8** | `M1-APEX-VERIFICATION.md` contains zero occurrences of `PENDING OWNER APEX RUN` | ✅ **MET** | `grep -c` → **0**. APEX-01 `VERIFIED (owner run)`, APEX-02/03/05 `PASS`, APEX-04 `PASS WITH OWNER-ACCEPTED DEVIATION` (≈ 280 MB vs ≤ 120 MB, matching `D-M1-06`) |
| **R0-9** | `M2-DECISION-REGISTER.md` contains a `D2-11` entry | ✅ **MET** | `## D2-11 — Memory and document at-rest encryption` at line 337, status `UNRESOLVED` (§5) |
| **R0-10** | CI green on the canonical head: 5 assemblies, 0 failures, security ≥ 60, total ≥ 110 (expected 225) | ❌ **NOT MET — BLOCKED ON B1** | The canonical branch has **no CI run**. The merge introduced 4 modified source files and 2 merge commits that have never been compiled. **Expected 225 is a prediction from source counting, not a result.** Requires an authorised push. |
| **R0-11** | Every test in T1–T9 passes on the canonical tree | ❌ **NOT MET — BLOCKED ON B1 / OWNER** | T1–T8 need a CI run on the canonical branch; T9 needs the Owner on `APEX`. 14/14 architecture invariants and all hygiene checks pass **statically** (§9.3), which is not the same thing. |
| **R0-12** | The 7 named files no longer contain the claims listed in §6.3 | ✅ **MET** | All 7 re-checked on the canonical tree: **CLEAN** (§6). Two additional false claims were also fixed (§6, items 11–12). |
| **R0-13** | Repository is private and `main` requires the CI check and at least one review | ❌ **NOT MET — NOT PERFORMED (REQUIRES AUTHORISATION)** | Still `visibility: public`, `protected: false`, 0 rulesets, 0 reviews. A ready-to-execute plan is in §8.3. The mission forbids changing visibility or GitHub settings without owner authorisation, so this is deliberately left undone. |
| **R0-14** | PR #1 and PR #8 are closed with a pointer to their successors | ❌ **NOT MET — NOT PERFORMED (REQUIRES AUTHORISATION)** | Both are **classified** with evidence and a recommended action (§7) but **not closed** — the mission forbids automatic closure. PR #1 is provably a byte-identical duplicate of the merged PR #2; PR #8's 49 files are already merged via PR #11. |
| **R0-15** | No file-backed memory mode exists in the tree | ✅ **MET** | `MemoryStorageMode` has exactly `Disabled` and `EphemeralInMemory`; `MemoryServiceTests.StorageModes_HaveNoFileBackedOption_UntilD210IsDecided` still present and unchanged; `MemoryOptions.cs:34` default unchanged. `grep -n 'FileBacked' MemoryOptions.cs` → no match. |
| **R0-16** | `dotnet build` produces zero warnings with `-warnaserror` | ❌ **NOT MET — NO SDK AVAILABLE** | `dotnet` is not installed in this environment. The **configuration** is verified statically (`TreatWarningsAsErrors=true`, `NoWarn` empty, no `#pragma warning disable` in `src/`, single TFM), but the build itself has not run. Proof requires T1 (B1). |

### 11.1 Score

| Outcome | Count | Criteria |
|---|---:|---|
| ✅ **MET** | **8** | R0-1, R0-2, R0-4, R0-6, R0-8, R0-9, R0-12, R0-15 |
| ⚠️ **MET in substance / with a documented residual** | **2** | R0-3, R0-5 |
| ⚠️ **Code complete, execution pending** | **1** | R0-7 |
| ❌ **NOT MET — blocked on owner authorisation** | **3** | R0-13, R0-14 (and R0-11's T9) |
| ❌ **NOT MET — blocked on an authorised CI run** | **2** | R0-10, R0-11, R0-16 *(R0-16 also needs the SDK)* |

**R0 is not complete.** 8 of 16 criteria are demonstrably met; 3 are met in substance; **5 cannot
be met without an authorised push, a CI run, and Owner actions** (repository visibility, branch
protection, PR closure, and the APEX re-verification).

**Every remaining criterion is blocked by a constraint, not by unfinished work.** The repository
and decision-register work that can be done without owner authorisation has been done.

---

## 12. Recommended next mission

### 12.1 Immediate next actions, in order

| # | Action | Requires | Unblocks |
|---|---|---|---|
| 1 | **Authorise a push of `arena/r0-integration`** and let CI run T1–T8 | Owner | R0-10, R0-11, R0-16, and the final proof of R0-7 |
| 2 | **Make the repository private** (§8.3 item 1) | Owner | B2, and the `D-M1-04` conflict |
| 3 | **Protect `main`** with the required CI check and ≥ 1 review (§8.3 items 2–4) | Owner | B3, B4 |
| 4 | **Enable secret scanning, push protection, and Dependabot** (§8.3 item 5) | Owner | B13, B14 |
| 5 | **Close PR #1 and PR #8**; update PR #3's base (§7) | Owner | B5 |
| 6 | **Owner APEX re-verification** on the merged tree (T9) | Owner | final R0-7 proof |

### 12.2 Recommended Mission 03 — *Memory and Data Security (R1)*

Once CI is green on the canonical branch, the next mission should be **R1**, because three
genuine defects in delivered code become exploitable the moment memory persistence is
enabled, and they must be closed **before** `D2-11` is acted on — not after.

**Scope (in dependency order):**

1. **Close the nugget secret-exposure defect (B10).** Apply `secret` exclusion to all five
   nugget read paths (`GetGreetingNuggetsAsync`, `SearchNuggetsAsync`, `ListNuggetsAsync`,
   `FindNuggetByIdAsync`, `ListPinnedNuggetsAsync`); unify the nugget `low|med|high`
   vocabulary with the `Sensitivity` enum; add nugget tests — there are currently **zero**.
2. **Prove durable single-use across restart (B11).** Add the V-01/V-02 test: an approval
   consumed **exactly once** across a process restart.
3. **Design memory backup and restore (B12)** — encrypted, and proven by a test that restores
   into a fresh store and re-derives the FTS5 index.
4. **Only then** bring `D2-10`/`D2-11` to the Owner with a concrete design, and only with
   `D2-06` (key custody and backup scope) already resolved.

**Explicitly still out of scope, per the mission constraints:** AI provider integration,
voice development, and persistent memory activation. `MemoryStorageMode` gains no
file-backed member in R1.

### 12.3 Why not start AI orchestration or voice now

Both are architecturally blocked by decisions, not by engineering capacity:

- **AI orchestration** needs `OD-3` (the OmniRoute `CLIENT_API` endpoint and the ₹0 model
  allowlist) and `D2-10`/`D2-11` (the gateway writes to memory; building it first would
  produce plaintext long-term memory by accident). `ArchitectureTests` actively forbids
  adding a gateway project before its milestone.
- **Voice** needs `OD-11` (an approved ₹0 remote STT/TTS provider). The upstream local-model
  path (Whisper.cpp, Piper, Kokoro) is excluded by C-04 and C-06, so **no** voice code can be
  written until a remote provider is approved.

Building either now would produce code that cannot be justified against an approved
constraint, and would be the second half of a foundation whose first half is not yet verified
in CI.

---

*AERON — Reliability before intelligence. Security before autonomy.*

*R0 executed read-only with respect to all external systems: no push, no PR mutation, no GitHub
setting change, no repository visibility change, no branch deletion, no force-push, no merge
into `main`. Local commits were made on a separate integration branch `arena/r0-integration`.
No local build or test was executed — no .NET SDK is available — and no test result is claimed
from this environment. Persistent memory remains disabled; no secret-data protection was
weakened; OmniRoute was not touched.*
