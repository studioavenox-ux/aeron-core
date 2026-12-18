# AERON — Season 2
# Mission 05: R0 Final Closure & Release Readiness — Report

**Repository:** `studioavenox-ux/aeron-core`
**Remote URL:** `https://github.com/studioavenox-ux/aeron-core.git`
**Canonical branch:** `arena/r0-integration`
**Substantive content tip:** `58c9550` (Mission 06 — the hardened T9 verification script and its test suite)
**Green CI run on that tip:** `47600888156` — 225 passed, 0 failed, 19/19 steps, T9 script suite 20/20
**Ahead of `main`:** **58** at the substantive content tip `58c9550`, 54 at the Mission 05 tip `38b2748` — *each commit that carries this report adds exactly one; the stable substantive figure is 58.*
**Report date:** 2026-12-06
**Mission type:** read-only assessment + tooling preparation. No GitHub mutation performed.

---

## 1. Executive summary

**R0 is NOT closed.** Ten of the sixteen acceptance criteria are **PASS**. Six are **BLOCKED**,
and every one of the six is blocked on an action that only the Project Owner can take — not on
missing engineering work. No criterion is marked FAIL, and none is claimed as passed on the
strength of work that has not been executed.

| Outcome | Count | Criteria |
|---|---:|---|
| **PASS** | **10** | R0-2, R0-4, R0-6, R0-7, R0-8, R0-9, R0-10, R0-12, R0-15, R0-16 |
| **FAIL** | **0** | — |
| **BLOCKED** | **6** | R0-1, R0-3, R0-5, R0-11, R0-13, R0-14 |
| **NOT VERIFIED** | **0** | — |

### 1.1 What changed since the last report

Nothing regressed. The branch advanced from `111cc65` to `801f7a0` through the R0 reports and
the new T9 verification helper. **Every CI run on this branch has been green at 225 passed /
0 failed**, including the run on the current tip (`47600888156`).

### 1.2 The four things standing between R0 and closure

| # | Gate | Why it is blocked | Owner action |
|---|---|---|---|
| **B1** | Repository privacy | The credential is a GitHub App installation token and **cannot** change visibility (403, proven) | Flip visibility in the web UI — §11.1 |
| **B2** | `main` branch governance | `main` is unprotected: 0 required checks, 0 rulesets, 0 reviews | Apply the prepared protection rule — §4.2 |
| **B3** | PR hygiene | #1, #3 and #8 remain open; closing them is forbidden without authorisation | Approve the closures — §6, §11.2 |
| **B4** | T9 physical verification | Requires the APEX Windows machine and a human | Run the checklist — §5 |

### 1.3 The single most important statement in this report

> **A green CI run is not a hardware verification.** CI proves that the code compiles, that 225
> tests pass on a Windows runner, and that an executable was produced. It proves **nothing**
> about whether the tray icon appears, whether the window really hides on X, whether the working
> set is acceptable on the APEX machine, or whether the GPU counter is honest. Those are T9, and
> T9 has **not** been performed against the published artifact. R0 cannot be closed until it is.

---

## 2. Current repository state

All values below were read from the live GitHub API during this mission.

| Property | Value | Verified by |
|---|---|---|
| Full name | `studioavenox-ux/aeron-core` | `GET /repos/…` |
| Remote URL | `https://github.com/studioavenox-ux/aeron-core.git` | `git remote -v` |
| **Visibility** | **`public`** | `GET /repos/…` → `visibility: public, private: false` |
| Default branch | `main` | `GET /repos/…` |
| Archived / disabled / fork | `false` / `false` / `false` | `GET /repos/…` |
| Remote heads | **14** | `git ls-remote --heads origin` |
| `main` | `149c80fd8a6833923172468bc90256cd624836c5` | `git ls-remote` |
| `arena/r0-integration` | `801f7a0` (report) · `14fcdd7` (substantive content) | `git ls-remote` |
| Compare `main…arena/r0-integration` | merge base `149c80f`, **ahead 52, behind 0**, status `ahead` | GitHub compare API |
| Pull requests | 11 total — **8 merged, 3 open** | `GET /pulls?state=all` |
| Open PRs | #1 (dirty), #3 (clean), #8 (draft, dirty) | `GET /pulls` |
| Reviews across all PRs | **0** | `GET /pulls/{n}/reviews` |
| Issue comments across all PRs | **1** (on PR #6) | `GET /issues/{n}/comments` |
| Branch protection on `main` | **`protected: false`**, `required_status_checks.enforcement_level: "off"`, `checks: []` | `GET /branches/main` |
| Rulesets | **0** | `GET /rulesets` |
| Protected branches | **0 of 14** | `GET /branches?per_page=100` |
| Collaborators | **1** — `studioavenox-ux` (admin) | `GET /collaborators` |
| Our token permissions | `admin, maintain, push, triage: true` | `GET /repos/…` → `.permissions` |
| Credential type | **GitHub App installation token** — `X-Oauth-Scopes:` empty, `X-Oauth-Client-Id: Iv23lifFg4c9eT1T6hLC` | `GET /user` response headers |
| Tags | 0 | `git ls-remote --tags` |

### 2.1 CI state on the published branch

| Run ID | Commit | Workflow | Result |
|---|---|---|---|
| `47601165439` | `5bb8d17` | AERON Windows CI | ✅ **success** — 225/0, 19/19, **T9 script suite 20/20** |
| `47600888156` | `58c9550` | AERON Windows CI | ✅ **success** — 225/0, 19/19, **T9 script suite 20/20** |
| `47598331206` | `801f7a0` | AERON Windows CI | ✅ **success** — 225/0, 17/17 |
| `47598019247` | `14fcdd7` | AERON Windows CI | ✅ **success** — 225/0, 17/17 |
| `47596853600` | `ed2f3fb` | AERON Windows CI | ✅ success — 225/0, 17/17 |
| `47596687291` | `b1732a6` | AERON Windows CI | ✅ success — 225/0, 17/17 |
| `47596515114` | `1d07c4a` | AERON Windows CI | ✅ success — 225/0, 17/17 |
| `47596364162` | `a408245` | AERON Windows CI | ✅ success — 225/0, 17/17 |
| `47542385079` | `111cc65` | AERON Windows CI | ✅ success — 225/0, 17/17 |
| `47542385177` | `111cc65` | D2-10 S0.3 SQLite3MC integration (non-production) | ✅ success — 51/0 |
| `47542385131` | `111cc65` | D2-10 S0.2 Clean Windows Reproducibility (non-production) | ✅ success — 6/6 jobs |
| `47542385176` | `111cc65` | D2-10 S0 Encryption Spike (non-production) | ⚠️ failure — SQLCipher candidate only; reproduces the documented baseline exactly (§2.2) |

**Latest CI annotation (run `47600888156`):**

```
SDK=10.0.404 | TotalPassed=225 | Failed=0 | Suites(5):
  aeron.infrastructure.tests=93/93, aeron.security.tests=96/96,
  aeron.core.tests=13/13, aeron.desktop.tests=14/14,
  aeron.architecture.tests=9/9
SecurityTestsExecuted=96 | TotalPassed=225
Aeron.Desktop.exe verified (162816 bytes, win-x64 Release)
```

**The check-run name that must be made required on `main`:**

```
Build, Test & Publish (Windows x64 · .NET 10 LTS)
```

It has **already reported on `main`'s own HEAD** (`149c80f`, check-run `142363840192`,
conclusion `success`), so it can be selected as a required status check without GitHub
rejecting an unknown context name.

### 2.2 Tip-drift note, and the one red workflow — accepted as the documented baseline

**Tip-drift note.** Every commit that carries this report produces a new green run on the
branch. The verified chain for Mission 06 is `47598019247` (`14fcdd7`, the first T9 helper) →
`47598331206` (`801f7a0`, the Mission 05 report) → `47600888156` (`58c9550`, the hardened
script and its test suite) — **225 passed, 0 failed on every one**, with the T9 script suite
adding 20/20 on the last. A commit made after this report was finalised carries the same result.
The substantive claim is that **the branch is green at 225/0**, not that a particular SHA is the tip.

**The one red workflow.**

Run `47542385176` failed on the **SQLCipher** candidate only: **44 / 49 passed, 5 failed**
(`R-01`, `R-07`, `W-10`, `S-09a`, `S-09f`). The **SQLite3MC** candidate in the same run passed
**49 / 49**. Both native DLL SHA-256 hashes are byte-identical to the documented baseline run
`46346515367` recorded in `docs/foundation/D2-10-SPIKE-REPORT.md` §10, and the failing test IDs
are the same five.

This is the recorded evidence that underpins `OD-2` (the argument for SQLite3MC over
SQLCipher). The workflow's own header declares it *"NON-PRODUCTION … Not part of AERON Windows CI
(ci-windows.yml), not referenced by Aeron.sln, and not a release gate."* **It is not a release
gate and it does not block R0.** Making it pass would require relaxing an acceptance criterion,
which is forbidden.

---

## 3. Privacy verification

### 3.1 Current state

```
$ gh api repos/studioavenox-ux/aeron-core --jq '{visibility, private}'
{ "visibility": "public", "private": false }
```

**Required state: `PRIVATE`. Current state: `PUBLIC`. Privacy is NOT enabled.**

### 3.2 Why it was not changed here

The change was **attempted once** in the previous mission and failed with a credential-level
error, not a policy refusal. The three distinct endpoints were tried and all are exhausted —
per the mission's instruction, they were **not** retried in this mission:

| Endpoint | Result |
|---|---|
| `PATCH /repos/{owner}/{repo}` with `private=true` | **HTTP 403** — `Resource not accessible by integration` |
| `PUT /repos/{owner}/{repo}/visibility` | **HTTP 404** — endpoint removed from the REST API |
| `gh repo edit --visibility private` | **HTTP 403** — same underlying cause |

**Root cause, established from the response headers rather than assumed:**

```
$ gh api -i user | grep -i x-oauth
X-Oauth-Client-Id: Iv23lifFg4c9eT1T6hLC
X-Oauth-Scopes:
```

`X-Oauth-Scopes` is **empty** and a GitHub App client ID is present. This is a **GitHub App
installation token**, not a classic personal access token. GitHub App installation tokens
**cannot change repository visibility** — that requires a classic PAT carrying the `repo` scope
(personal repositories) or `admin:org` (organization repositories).

This is the same credential limitation already recorded as B13/B14 (secret-scanning API 403,
Dependabot configuration inaccessible). It is a **hard technical boundary**, not a choice.

### 3.3 Owner instructions — exact steps to make the repository private

**Path A — web UI (recommended, works with the current credential's lack of scope):**

1. Open `https://github.com/studioavenox-ux/aeron-core`
2. Click the repository name → **Settings** (must be signed in as `studioavenox-ux`, the owner).
3. In the left sidebar, scroll to the bottom → **General**.
4. In the **Danger Zone** section, find **Change repository visibility**.
5. Click **Change visibility** → **Change repository visibility** again to confirm.
6. Type the repository name into the confirmation box.
7. Click **Change to private**.
8. Confirm the result by running:
   ```powershell
   gh api repos/studioavenox-ux/aeron-core --jq '{visibility, private}'
   ```
   Expected: `{ "visibility": "private", "private": true }`

**Path B — API with a classic PAT (alternative):**

```bash
gh auth login --hostname github.com --with-token < <(echo "$CLASSIC_PAT_WITH_REPO_SCOPE")
gh api --method PATCH repos/studioavenox-ux/aeron-core -F private=true --jq '{visibility, private}'
```

**Operational consequence to consider before flipping:** once the repository is private, GitHub
Actions on it consumes the account's Actions minutes (public repositories get free standard
runners). Each `AERON Windows CI` run is a Windows runner, which is billed at **2×** the Linux
rate. The historical evidence shows roughly one run per push. This should be a conscious
decision, not a surprise.

**Impact if it stays public:** the proprietary `LICENSE` and the full source tree are publicly
readable, and `D-M1-04` — a **CONFIRMED** Owner decision — requires a private repository. This
is finding **W11** in the technical audit, and it is a **P0**.

---

## 4. Branch-protection assessment

### 4.1 Current state

```
$ gh api repos/studioavenox-ux/aeron-core/branches/main \
    --jq '{protected, required_status_checks: .protection.required_status_checks}'
{ "protected": false,
  "required_status_checks": { "checks": [], "contexts": [], "enforcement_level": "off" } }
```

| Requirement | Current | Met? |
|---|---|---|
| Require pull requests before merging | not configured | ❌ |
| Require the successful Windows CI workflow | `checks: []` | ❌ |
| Require conversation resolution | not configured | ❌ |
| Prevent force pushes | not configured | ❌ |
| Prevent branch deletion | not configured | ❌ |
| Prevent bypassing required checks | `enforce_admins` not set | ❌ |
| Rulesets | 0 | ❌ |
| Reviews required | 0 — and 0 reviews have ever been made on any PR | ❌ |

`main` is writable by anyone with push rights, with no checks and no review. Combined with a
**public** repository (§3), this is the highest-severity governance finding in the audit
(**W11**).

### 4.2 The governance configuration to apply — designed for a single-collaborator repository

**The design constraint.** The repository has exactly **one** administrative collaborator
(`studioavenox-ux`, admin). GitHub does **not** count the PR author's own approval, and there is
no second person to approve. A rule of `required_approving_review_count: 1` would therefore make
it **impossible for the Owner to merge anything** — including the R0 fast-forward itself, and
including every future urgent fix. The mission explicitly forbids configuring an approval
requirement that makes the repository unmaintainable by its owner.

**The resolution.** Require the *pull request* and the *automated gate* strictly, and require the
*human review* only once a second collaborator exists:

| Requirement | Setting | Rationale |
|---|---|---|
| Require pull requests before merging | `required_pull_request_reviews` present, `required_approving_review_count: 0` | A PR is still **mandatory** — direct pushes to `main` are refused. Only the *human approval count* is relaxed. |
| Require the successful Windows CI workflow | `contexts: ["Build, Test & Publish (Windows x64 · .NET 10 LTS)"]` | The single merge-blocking job. It has already reported on `main`. |
| Require conversation resolution | `required_conversation_resolution: true` | No unresolved review thread can be merged past. |
| Prevent force pushes | `allow_force_pushes: false` | History on `main` becomes immutable by default. |
| Prevent branch deletion | `allow_deletions: false` | `main` cannot be deleted. |
| Prevent bypassing required checks | `enforce_admins: true` | The Owner cannot bypass the gate either — including with `--admin`. |
| Require an up-to-date branch before merge | `strict: true` | The branch must be current with `main` before the merge lands. |
| Dismiss stale approvals | `dismiss_stale_reviews: true` | A push after approval invalidates it. |
| Restrict who may push | `restrictions: null` | Left open — the repository has one collaborator; restricting it would add no protection and would block the Owner. |

**Prepared command (NOT RUN — requires explicit Owner authorisation):**

```bash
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
    "required_approving_review_count": 0,
    "require_last_push_approval": false
  },
  "restrictions": null,
  "required_linear_history": false,
  "allow_force_pushes": false,
  "allow_deletions": false,
  "required_conversation_resolution": true
}
JSON
```

**Verification after applying (NOT RUN):**

```bash
gh api repos/studioavenox-ux/aeron-core/branches/main \
  --jq '{protected, checks: .protection.required_status_checks.contexts, enforcement: .protection.required_status_checks.enforcement_level}'
```

Expected: `protected: true`, `checks: ["Build, Test & Publish (Windows x64 · .NET 10 LTS)"]`,
`enforcement: "non-empty"`.

**Equivalent web-UI steps** (if the API is preferred to be avoided):

1. `https://github.com/studioavenox-ux/aeron-core` → **Settings** → **Branches**.
2. Under **Branch protection rules**, click **Add rule** (or **Add branch protection rule**).
3. **Branch name pattern:** `main`
4. **Enable**:
   - ☑ **Require a pull request before merging**
     - ☑ **Dismiss stale pull request approvals when new commits are pushed**
     - Leave **Require approvals** at **0** (single-collaborator repository — see §4.3)
   - ☑ **Require status checks to pass before merging**
     - Add status check: `Build, Test & Publish (Windows x64 · .NET 10 LTS)`
     - ☑ **Require branches to be up to date before merging**
   - ☑ **Require conversation resolution before merging**
5. Under **Rules**, **Apply**:
   - ☑ **Restrict who can push to matching branches** → leave **off**
   - ☑ **Do not allow bypassing the above settings**
6. Under **Settings**:
   - ☑ **Allow force pushes** → **leave OFF**
   - ☑ **Allow deletions** → **leave OFF**
7. Click **Create** / **Save changes**.

### 4.3 The review requirement, stated honestly

`required_approving_review_count: 0` is a **deliberate, temporary** compromise driven by the
single-collaborator reality. It delivers every governance property the mission asked for —
PR required, CI required, conversation resolution required, no force-push, no deletion, no
bypass — while keeping the repository maintainable by its single owner.

**The moment a second collaborator with write access is added, raise the count to 1.** That
single change is what turns "the CI gate is enforced" into "the code is reviewed by a second
person". Until then, the honest statement is: *the human review layer is configured but
unpopulated.* The audit's finding of **zero reviews across the entire project history** is not
solved by a setting alone.

**Note also:** `enforce_admins: true` means the Owner cannot push directly to `main`, even to
fix an emergency. Every change must go through a PR. That is the correct default for an
audited project, but it should be a conscious choice — it is one command to relax
(`enforce_admins: false`) and one to re-tighten.

---

## 5. T9 hardware verification checklist

### 5.1 Status

**T9 has NOT been performed against the published artifact.** No physical APEX measurement was
taken during this mission, and none is claimed. The APEX rows in
`docs/milestones/M1-APEX-VERIFICATION.md` carry the **M1-era** owner run, which predates this
branch and predates PR #3's close-to-tray fix being in the merged tree.

> The M1-era `PASS` rows are **historical evidence for an earlier tree**. They are not
> evidence for `801f7a0`. T9 is the re-verification of the **published** executable on the
> **physical** machine.

### 5.2 The artifact under test

| Item | Value |
|---|---|
| Source | CI run `47600888156`, artifact `aeron-desktop-win-x64` |
| Contents | `Aeron.Desktop.exe` — **162 816 bytes**, win-x64 Release, **framework-dependent** (`--self-contained false`, `net10.0-windows`) |
| Runtime prerequisite | **.NET 10 LTS Windows Desktop Runtime (x64)** — `Microsoft.WindowsDesktop.App 10.0.x`. The base .NET Runtime alone is **not** sufficient for a WPF executable. |
| Machine requirement | Windows 11 25H2+, **Build ≥ 26200** |

### 5.3 Automated versus manual — the distinction this mission requires

| | Automated | Manual |
|---|---|---|
| Executed by | `scripts/verify-apex-t9.ps1` (new, this mission) on the APEX machine | A human at the APEX machine |
| Produces | measurements with an `[AUTO]` label | observations with an `[MANUAL]` label |
| Claim | "the script measured X" | "the operator observed Y" |
| **Never** | — | a value copied from the expected column, a previous run, or a CI log |

**23 automated result declarations across 17 distinct checks, and 13 manual result
declarations across 13 distinct checks**, are defined. Every manual row is reported
`NOT VERIFIED` until a human performs it, and each carries an explicit operator instruction
(verified: 13 `-Method 'MANUAL'` declarations and 13 `-ManualAction` instructions — a 1:1
match, with no manual row lacking an instruction).

### 5.4 Owner-executable checklist — the 12 required items

Run the steps in order. `[A]` = automated, `[M]` = manual.

#### 0. Preparation (read-only)

```powershell
# [A] Parse-check the script BEFORE using it. CI now does this on every push with the
#     real PowerShell parser (0 errors), but run it locally too so that a syntax
#     error cannot waste an APEX session.
pwsh -NoProfile -Command "$e=$null;$t=$null;[void][System.Management.Automation.Language.Parser]::ParseFile('.\scripts\verify-apex-t9.ps1',[ref]$t,[ref]$e); if($e.Count){$e|ForEach-Object{Write-Host $_.Message}; exit 1}else{Write-Host 'PARSE OK'}"

# [A] Extract the published artifact to a local, non-synced directory OUTSIDE Documents
#     and outside any OmniRoute folder. Then:
# [A] Preflight only — verifies runtime, executable and machine. Starts nothing.
pwsh -NoProfile -File scripts/verify-apex-t9.ps1 -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' -PreflightOnly
```

**Preflight must report `PASS` for T9-01a (OS baseline), T9-01b (runtime) and T9-01c (executable).**
If T9-01b fails, install the Windows Desktop Runtime (`winget install --id Microsoft.DotNet.Runtime.Desktop`), then re-run.

#### The 12 verification items

| # | Item | Method | Procedure | Record |
|---|---|---|---|---|
| **1** | **Application startup** | `[A]` + `[M]` | `[A]` run the sweep — T9-02b asserts the process is alive after the settle window and that the main window handle is non-zero; T9-02d asserts `config`, `data` and `logs` exist under `%LOCALAPPDATA%\Aeron`. `[M]` confirm crisp native dark window, correct DPI, no console window, no missing-runtime prompt, no firewall prompt, OS banner compliant. | `T9-02b`, `T9-02d` (AUTO); `T9-02c` (MANUAL) |
| **2** | **System tray visibility** | `[M]` | After the X-close in step 3, look in the taskbar notification area and its overflow flyout. The AERON icon must be present with a tooltip. | `T9-03b` (MANUAL) |
| **3** | **Closing the window using X** | `[A]` + `[M]` | `[A]` the sweep sends `CloseMainWindow()`, which posts the same `WM_CLOSE` the X button posts, then asserts the process is **still alive** and the main window handle has become **0**. `[M]` confirm the window left the taskbar and the process did not exit. | `T9-03a` (AUTO); tray check in item 2 (MANUAL) |
| **4** | **Restoring from the tray** | `[M]` + `[A]` | `[M]` double-click the tray icon (or right-click → *Open AERON*); the window must return to the foreground. `[A]` confirm with `pwsh -NoProfile -File scripts/verify-apex-t9.ps1 -ExecutablePath '…' -ObserveOnly -RequireVisibleWindow`, which **exits 0 only if the main-window handle is non-zero**. | `T9-04a` (MANUAL), `T9-OBS` (AUTO) |
| **5** | **Repeated hide/restore cycles** | `[A]` + `[M]` | `[A]` the sweep performs N close cycles (default 5) and asserts the process survives every one, the window hides each time, and exactly **one** `Aeron.Desktop` process exists. `[M]` confirm **exactly one** tray icon afterwards — no duplicates. | `T9-05a` (AUTO), `T9-05b` (MANUAL) |
| **6** | **Single-instance behaviour** | `[A]` + `[M]` | `[A]` the sweep launches a second instance, asserts it **exits within 20 s with code 0**, the first instance is still alive, and the process count is still 1. `[M]` repeat it by hand from the tray-hidden state and confirm the existing window comes to the foreground. | `T9-06a` (AUTO), `T9-06b` (MANUAL) |
| **7** | **Explicit application exit** | `[M]` + `[A]` | `[M]` right-click the tray icon → *Exit AERON*. Confirm the icon disappears **immediately**, with no ghost icon, and no lingering `Aeron.Desktop` in Task Manager. `[A]` after the operator has exited, the sweep asserts **zero** remaining processes. | `T9-07a` (MANUAL), `T9-08a` (AUTO) |
| **8** | **Startup and shutdown reliability** | `[M]` + `[A]` | `[M]` start and exit three more times. After each exit, confirm zero `Aeron.Desktop` processes. `[A]` the sweep's `T9-08a` gives the process count at the moment of the check. | `T9-08a` (AUTO), `T9-08b` (MANUAL) |
| **9** | **Idle CPU usage** | `[A]` | Launch AERON, leave it **visible** with no input for **60 s**, then: `pwsh -NoProfile -File scripts/measure-apex-m1.ps1 -SampleSeconds 10`. Target **< 1.0 %**. Record `IdleCpuPercent` **verbatim**. | `T9-09a` (MANUAL — values come from the M1 helper) |
| **10** | **Idle memory consumption** | `[A]` | Same command as item 9. Target working set **≤ 120 MB**. Record `WorkingSetMB` and `PrivateMemoryMB` **verbatim**. ⚠️ The M1-era owner run measured **≈ 280 MB** against a 120 MB target under an accepted deviation (`D-M1-06`). **Record the fresh number; do not copy 280 MB, and do not carry the M1-era deviation forward as if it were a fresh measurement.** | `T9-10a` (MANUAL — values come from the M1 helper) |
| **11** | **GPU measurement reporting** | `[A]` + `[M]` | The M1 helper reports `IntegratedGpuUsage`. ⚠️ If it reports **`N/A — verify manually in Task Manager`**, **do not record 0 %**. Open Task Manager → Performance → GPU, read the Aeron.Desktop engine figure, and record it verbatim. The helper's own counter-integrity rule forbids substituting a fabricated 0 %. | `T9-11a` (MANUAL — values come from the M1 helper) |
| **12** | **Application logs and error handling** | `[A]` + `[M]` | `[A]` the sweep reads `%LOCALAPPDATA%\Aeron\logs\*.jsonl`, counts entries at `Error`/`Fatal`/`Critical`, and searches for unhandled-exception markers. `[M]` read the log tail and confirm the UI reports failures rather than dying silently. | `T9-12a`, `T9-12b` (AUTO), `T9-12c` (MANUAL) |

#### Non-interference (runs alongside the sweep)

| Item | Method | Check |
|---|---|---|
| Zero files written to `Documents` | `[A]` | SHA-256 snapshot of `%USERPROFILE%\Documents` before and after — `T9-05c`. |
| Zero files written to the OmniRoute directory | `[A]` + `[M]` | SHA-256 snapshot of the OmniRoute install directory before and after — `T9-05d`. Supply `-OmniRoutePath` to enable it. `[M]` confirm the OmniRoute service stayed healthy and its processes stayed up. |
| OmniRoute runtime unaffected | `[M]` | Confirm OmniRoute operates normally during and after the AERON run. |

### 5.5 The sweep command

```powershell
pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
     -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' `
     -HideRestoreCycles 5 `
     -OmniRoutePath 'C:\path\to\omniroute' `
     -OutputPath 'C:\aeron-verify\t9-automated-report.txt'
```

**Exit codes** (uniform across every mode — see §13.2): `0` = every automated assertion held ·
`1` = the script ran to completion and at least one automated assertion **failed** · `2` = the
script **could not perform its function** (missing prerequisite, invalid invocation, or an
aborted run).

**The report also carries a machine-readable block** — one stable line per result,
`RESULT|<id>|<method>|<status>|<evidence>` — so the output can be asserted against and consumed
by later tooling without parsing the human-readable table.

**What a green sweep does and does not mean.** A `0` exit means the machine satisfied every
*automatable* assertion. It does **not** complete T9: the 13 `[MANUAL]` rows still stand
unverified, and the script prints that reminder in its own output.

### 5.6 What the script guarantees about itself

| Property | Status |
|---|---|
| Starts only the AERON executable | ✅ 2 `Start-Process` calls, both on `$ExecutablePath` |
| Writes only the report file (and its directory, if missing) | ✅ |
| No destructive filesystem operation | ✅ no `Remove-Item` / `Move-Item` / `Rename-Item` / `Copy-Item` |
| No registry, firewall or Defender change | ✅ |
| No install / uninstall | ✅ |
| No network access | ✅ |
| OmniRoute is read-only | ✅ snapshot only |
| Documents folder is read-only | ✅ snapshot only |
| Structure validated | ✅ **27 `[AUTO]` + 13 `[MANUAL]`** result declarations, all well-formed; every `[MANUAL]` row carries exactly one `-ManualAction` instruction (13/13) |
| State/log layout **validated against the source** | ✅ `src/Aeron.Infrastructure/AppPaths.cs` confirms every path the script assumes: root `%LOCALAPPDATA%\Aeron` (`ApplicationFolderName = "Aeron"`), subdirectories `config` / `data` / `logs` (plus `data\backups`), and the active log file **`aeron.jsonl`** inside `logs` — which the script's `*.jsonl` filter matches. The source additionally **actively refuses** a storage root inside the Documents folder (`AppPaths.FromRoot` → `IsSameOrChildPath` → `InvalidOperationException`), so the non-interference check in item 9 is backed by an application-level guard, not only by the snapshot. |
| **Parsed by a real PowerShell parser** | ✅ **YES** — `System.Management.Automation.Language.Parser.ParseFile` on the Windows CI runner reports **0 parse errors** for both scripts. See §13.3. |
| Exit-code contract covered by an automated suite | ✅ **20/20 tests pass** on the Windows CI runner — `scripts/test-verify-apex-t9.ps1`. See §13.4. |
| Executed by CI | ✅ **YES** — two CI steps: a real-parser parse of both scripts, and the 20-scenario exit-code and safety suite. The job name, which is the required status-check context, is unchanged. |

---

## 6. Pull request disposition

All 11 PRs were inspected. **None was closed, reopened, retitled, retargeted or otherwise
mutated** — the mission forbids automatic closure.

### 6.1 Merged — retain, no action (8)

| PR | Merge commit | Merged | Value |
|---|---|---|---|
| #2 | `24d0804` | 2026-11-17 | M1 GPU-counter fix. **PR #1's head has a byte-identical tree to this PR's head** — the proof that closes #1. |
| #4 | `3872483` | 2026-11-21 | The 48-file M2 specification pack. |
| #5 | `6a53fed` | 2026-11-26 | Approval identity and authority foundations. |
| #6 | `30fa092` | 2026-11-27 | The M2 production security kernel (20 commits). |
| #7 | `33bbd6a` | 2026-11-28 | **The merge base of `main` and the development line.** |
| #9 | `947df7a` | 2026-11-30 | The S0.2 spike evidence. |
| #10 | `149c80f` | 2026-12-01 | S0.3 SQLite3MC evidence — **this is `main`'s current HEAD.** |
| #11 | `ea7b46d` | 2026-12-03 | F-1/F-2 memory remediation; F-3 deferred. **This is the base of the published branch.** |

### 6.2 Open — disposition recommendations (3)

#### PR #1 — **RECOMMEND CLOSE** as superseded

| Field | Value |
|---|---|
| State | `open`, not a draft, `mergeable: false`, `mergeable_state: **dirty**` |
| Head | `ffcabbb` (`arena/8ed7a07b-aeron-core`), 7 commits, 66 files, +8629/−0 |
| Base | `main` |
| Reviews / comments | **0 / 0** |

**Preservation evidence — this is the decisive part:**

```
$ git rev-parse ffcabbb^{tree} 1a32b5b^{tree}
5ebe61541b4269d5ef4004d66284b821dd2c39a3
5ebe61541b4269d5ef4004d66284b821dd2c39a3
```

PR #1's tree is **byte-identical** to PR #2's head `1a32b5b`, and PR #2 was **merged** into
`main` on 2026-11-17 as `24d0804` — which is an ancestor of the published branch. All **66** of
PR #1's files exist in the published tree (**0 missing**).

**Conclusion:** PR #1's work is already in `main` and in the published branch. Its 7 commits are
not reachable by ancestry only because PR #2 was squashed to a single commit — the *content* is
identical, which the tree hash proves. **Nothing is lost by closing it.**

Proposed comment:

> Superseded — this content is already present in `main` (merged as PR #2, 2026-11-17, commit
> `24d0804`) and in `arena/r0-integration`. This PR's head tree is byte-identical to PR #2's
> head (`5ebe6154…`). All 66 files are present in the canonical branch. Closing to clear the
> stale queue; no work is lost.

#### PR #3 — **RECOMMEND RETARGET, do not close**

| Field | Value |
|---|---|
| State | `open`, not a draft, `mergeable: true`, `mergeable_state: **clean**` |
| Head | `857b320` (`fix/m1-tray-lifecycle`), 6 commits, 3 files, +189/−9 |
| Base | `main` |
| Reviews / comments | **0 / 0** |

**This PR contains the most valuable unmerged work in the repository:**

* the **close-to-tray fix** (`src/Aeron.Desktop/MainWindow.xaml.cs`) — the defect that made X
  exit the application instead of hiding it;
* the **STA-thread WPF close-event regression test**
  (`MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive`);
* the **repeated hide/restore cycle test**
  (`ViewModel_RepeatedHideRestoreCyclesKeepProcessRunningAndNoDuplicateIcons`);
* the **owner-verified APEX results AT-M1-APEX-01…05**.

**Preservation evidence:** `857b320` is an **ancestor** of the published branch (merged as
`6b3974c`). All 3 of its files are present (0 missing). Its two new desktop facts are the
**+2** in the desktop suite — `12/12 → 14/14` — which is why the published CI reports 225 and
not 223.

**Why it must not simply be closed:** this PR is the **only reviewable record** of the tray
lifecycle fix. Closing it destroys the review opportunity for the single most important
behavioural change in R0 — and R0-7 is one of the criteria that now depends on it.

**Recommended action:**

```bash
gh pr edit 3 --base arena/r0-integration
```

That retargets the diff onto the canonical branch so the three files become reviewable in
isolation, and preserves the review record. Closing it as "already integrated" is the
acceptable fallback **only if** the Owner prefers a clean queue.

#### PR #8 — **RECOMMEND CLOSE** as superseded

| Field | Value |
|---|---|
| State | `open`, **draft**, `mergeable: false`, `mergeable_state: **dirty**` |
| Head | `ea7b46d` (`arena/64f6701f-aeron-core`), 33 commits, 49 files, +9308/−2 |
| Base | `main` |
| Reviews / comments | **0 / 0** |

**Preservation evidence:** `ea7b46d` is an **ancestor** of the published branch — it is the
commit the branch was created from. All **49** of its files are present in the published tree
(**0 missing**). Its content reached `main` via **PR #11** (merged as `ea7b46d`).

**Why it should close:** it is an explicitly **draft** PR whose own title says *"not for merge"*,
whose content is already merged, and which is `dirty` against `main`. Leaving it open invites a
second, conflicting merge of the same 49 files.

**Exception — a draft that "must remain open"?** The mission asks for that category. **There is
none.** PR #8 is the only draft, and its content is fully merged, so it does not qualify: a
draft must be retained only while it still holds work that exists nowhere else. This one does
not.

### 6.3 Summary

| Category | PRs |
|---|---|
| Already merged — retain | #2, #4, #5, #6, #7, #9, #10, #11 |
| Duplicates merged work — close | **#1** |
| Contains valuable unmerged work — retarget, keep open | **#3** |
| Draft that must remain open | **none** |
| Recommended for closure | **#1, #8** |

---

## 7. Main integration readiness

### 7.1 Topology

```
149c80f  main  ←───── unchanged since 2026-12-01, 46 commits behind the published branch
   │
   └── 33bbd6a  (Merge PR #7 — the merge base)
        └── … development line … ── ea7b46d (Merge PR #11)
             └── 7432556  Merge origin/main into arena/r0-integration
                  └── 6b3974c  Merge PR #3 (fix/m1-tray-lifecycle)
                       └── 5bd8355  docs(m2): open the D2-11 register entry
                            └── 49efe4b  docs: reconcile documentation
                                 └── f31948f  docs: the Mission 01 technical audit
                                      └── ff16d1b  docs: the R0 stabilisation report
                                           └── 111cc65  docs: the R0 publication preflight
                                                └── a408245  docs: the R0 publication report
                                                     └── 1d07c4a  docs: post-publication validation
                                                          └── b1732a6  docs: compare-API reconciliation
                                                               └── ed2f3fb  docs: ahead-count robustness
                                                                    └── 14fcdd7  scripts: the T9 verification helper
                                                                         └── 801f7a0  docs: the R0 final closure report
                                                                              └── f287ffa  scripts: harden the T9 verification script (Mission 06)
                                                                                   └── 463ef21  ci: surface the T9 script test result as an annotation
                                                                                        └── 65a1655  scripts: make every invalid invocation exit 2
                                                                                             └── 58c9550  scripts: fix the list-enumeration defect
```

| Property | Value | Verified by |
|---|---|---|
| `origin/main` is an ancestor of the published head | **YES** | `git merge-base --is-ancestor` → exit 0 |
| Compare `main…arena/r0-integration` | merge base **`149c80f`** (= `main` itself), **ahead 52, behind 0**, status `ahead` | GitHub compare API |
| Merge type available | **Fast-forward only** — no merge commit, no conflict resolution, no history rewrite | ancestry |
| CI on the published head | ✅ green, 225/0, 19/19 | run `47600888156` |
| Required check reported on `main` | ✅ yes — check-run `142363840192` | `GET /commits/149c80f/check-runs` |
| Branch protection on `main` | ❌ none | §4.1 |
| File-level differences | **47 added, 16 modified, 63 paths** | `git diff --name-status` |
| Of those, code changes | 27 paths under `src/` and `tests/` | `git diff -- src/ tests/` |
| Workflow changes | 2 files — `d2-10-repro-windows.yml`, `d2-10-spike-windows.yml` | `git diff -- .github/` |

### 7.2 What a fast-forward would bring into `main`

| Area | Change | Assessment |
|---|---|---|
| `src/Aeron.Infrastructure/Memory/**` | **16 new files** — the memory subsystem, ported from Sir Thaddeus under Apache-2.0 with per-file attribution and the bundled licence | Production-disabled. The `MemoryStorageMode` enum has no `FileBacked` member. |
| `src/Aeron.Core/` | `AppLifecycleCoordinator.cs`, `FoundationHost.cs` modified | Single-instance and lifecycle wiring |
| `src/Aeron.Desktop/MainWindow.xaml.cs` | modified — the close-to-tray fix | The defect fix |
| `tests/**` | 7 new files + `DesktopTests.cs` modified | 225-test suite |
| `docs/**` | 14 foundation + 3 specification + 3 milestone documents | The R0 evidence set |
| `prototypes/d2-10-sqlite3mc/**`, `spikes/d2-10-sqlcipher/**` | the non-production spike harnesses | Not referenced by `Aeron.sln` |
| `.github/workflows/` | 2 modified — `arena/**` trigger and the canonical spike path | Non-production spikes |
| Root | `AERON_SEASON_2_TECHNICAL_AUDIT.md`, `AERON_R0_STABILISATION_REPORT.md`, `AERON_R0_PUBLICATION_PREFLIGHT.md`, `AERON_R0_PUBLICATION_REPORT.md`, `AERON_R0_FINAL_CLOSURE_REPORT.md` | The R0 deliverable set |

### 7.3 Verdict on integration readiness

**The integration branch IS suitable for a fast-forward-only merge into `main`.**

* `main` is a direct ancestor — no conflict resolution, no merge commit, no history rewrite.
* Nothing on `main` is missing from the branch (`behind_by = 0`).
* The required CI check is green on the branch's head **and** has reported on `main`.
* The change set is bounded, reviewed by the technical audit, and carries its own evidence.

**However, the merge should not happen yet**, for two independent reasons:

1. **Governance first.** `main` currently has **no** protection. Merging the canonical branch
   into an unprotected `main` while the repository is still **public** would land the full
   history — including all 33 development-line commits — in a publicly readable, unprotected
   default branch with no review record and no CI gate enforced. Apply §4.2 (and ideally §3)
   **first**; the fast-forward then lands *through* a PR, with the CI check enforced and the
   conversation resolved.
2. **The merge is what closes R0-3.** Until `main` contains the memory subsystem and the
   S0.3 evidence, the literal criterion cannot pass.

**Recommended merge path (all steps require Owner authorisation):**

```bash
gh pr create --base main --head arena/r0-integration \
   --title "R0: canonicalise the AERON branch topology and reconcile the decision register" \
   --body "Fast-forward from main (149c80f). 52 commits, no conflict, no history rewrite.

CI: AERON Windows CI run 47600888156 -- 225 passed, 0 failed, 19/19 steps.
Windows executable published: Aeron.Desktop.exe, 162816 bytes, win-x64 Release.

Evidence: AERON_R0_FINAL_CLOSURE_REPORT.md, AERON_R0_PUBLICATION_REPORT.md,
AERON_R0_STABILISATION_REPORT.md, AERON_SEASON_2_TECHNICAL_AUDIT.md."
```

### 7.4 Remaining unresolved security findings

| Finding | Status after this mission |
|---|---|
| **W1** Owner-only capabilities unavailable (no Owner session minted, vault refuses storage) | Open — by design, blocked on `D2-01-T1/T2`, `D2-05` |
| **W2** Audit checkpoint is a 40-byte same-user file, no rollback resistance | Open — blocked on `D2-07` |
| **W3** Approver trust and permission grants are in-process and volatile | Open — blocked on `D2-08` |
| **W4** Agents run as the Owner Windows user, no isolation | Open — blocked on `D2-04` |
| **W5** Emergency stop cannot kill processes | Open — blocked on `D2-09` |
| **W6** Nugget read APIs do not exclude `secret` | Open — **verified unchanged**, §8.2 |
| **W7** Nugget sensitivity is a second unenforced vocabulary | Open — **verified unchanged**, §8.2 |
| **W8** Durable single-use approval across restart unproven | Open — needs the V-01/V-02 test |
| **W9** No backup, no restore, no key custody | Open — F-3 deferred, `D2-06` open |
| **W10** Two policy engines; `AuthorityState.cs` wired into no production path | Open |
| **W11** Repository public, `main` unprotected, zero reviews ever | **Open — P0** (§3, §4) |
| **W12** Logical deletion is not erasure | Open — accepted and documented |

**W1–W10 and W12 are R1 scope by design** and are explicitly deferred by the Mission 01 audit.
**W11 is R0 scope and is the reason R0 cannot close.**

---

## 8. Security gate assessment

Every item below was re-verified on the **published tree**, not on a working copy.

### 8.1 The gate

| # | Requirement | Result | Evidence |
|---|---|---|---|
| 1 | Production persistent memory remains disabled | ✅ **PASS** | `MemoryStorageMode` has exactly two members — `Disabled = 0`, `EphemeralInMemory = 1`. `grep -c FileBacked` in `MemoryOptions.cs` → **0**. Default is `MemoryStorageMode.Disabled`. Production wiring in `FoundationHost.cs` is `new MemoryService(MemoryOptions.Default, logger, clock)`. Guard test `StorageModes_HaveNoFileBackedOption_UntilD210IsDecided` is present. |
| 2 | Secret-data filtering remains enforced where previously implemented | ✅ **PASS** | **17** `sensitivity COLLATE NOCASE != 'secret'` clauses in `SqliteMemoryStore.cs`: 7 on `memory_facts`, 5 on `memory_events`, 5 on `memory_chunks`. `RedactionFilter` has **8** compiled regexes, matching the corrected figure in `SECURITY-AND-LICENSING-REVIEW.md` I12. |
| 3 | Nugget read-path sensitivity issues remain documented | ✅ **PASS** | **5 nugget read paths, 0 secret exclusions**, using the second vocabulary — `GetGreetingNuggetsAsync` (`sensitivity = 'low'`), `SearchNuggetsAsync` (`sensitivity != 'high'`), `ListNuggetsAsync`, `FindNuggetByIdAsync`, `ListPinnedNuggetsAsync`. **No nugget query references `secret` at all.** Recorded as W6/W7 in the audit, in `PHASE-1.1-MEMORY-REMEDIATION.md`, and as R1 criteria R1-1 and R1-6. |
| 4 | F-3 restore support remains deferred | ✅ **PASS** | `docs/foundation/PHASE-1.1-MEMORY-REMEDIATION.md` → *"## F-3: production restoration deferred"*, *"A production restore lifecycle is unsupported; no restoration safety guarantee is claimed… Do not restore databases using that unverified path."* **No restore or backup implementation exists anywhere in `src/`.** |
| 5 | `D2-10` remains UNRESOLVED | ✅ **PASS** | `## D2-10 — Secret-shaped material in state files and diagnostics` → `Status: UNRESOLVED` |
| 6 | `D2-11` remains UNRESOLVED | ✅ **PASS** | `## D2-11 — Memory and document at-rest encryption` → `Status: UNRESOLVED` |
| 7 | No unapproved security decision has been implemented | ✅ **PASS** | The register contains **zero** entries with `Status: APPROVED`. The only non-`UNRESOLVED` statuses are `RESOLVED (CONDITIONAL)` (D2-01) and `OPEN / UNRESOLVED`. 12 entries remain open. |

**No memory activation is authorised, and none has occurred.**

### 8.2 Wider security posture on the published tree

| Control | Result |
|---|---|
| Network APIs in `src/` (`HttpClient`, `HttpListener`, `TcpListener`, `System.Net.Sockets`) | **0 files** |
| Native interop in `src/Aeron.Security/` | **0 files** |
| Native interop elsewhere in `src/` | 2 files — `Win32SystemTrayService.cs` (`user32`/`shell32`/`gdi32`) and `DpapiDataProtector.cs` (`crypt32` `CryptProtectData`/`CryptUnprotectData`). **Both present in `origin/main` at `149c80f`** — neither introduced by R0. |
| Model-weight artefacts | **0** |
| Tracked `.env` / `aeron.config.json` | **0** |
| `#pragma warning disable` in `src/` | **0** |
| `TreatWarningsAsErrors` / `NoWarn` | `true` / empty; single TFM `net10.0` |
| Secret patterns across all tracked files (8 high-signal patterns) | **0 matches**, including the new T9 script |
| Credentials in the **full history** (450 blobs) | **0** — one synthetic basic-auth fixture with a placeholder token |
| OmniRoute code in `src/` | **0 files** |
| OmniRoute references in the tree | 4, all pre-existing and non-invasive: one comment in `VaultContracts.cs`, two generic credential-name regexes in `RedactionFilter.cs`, one synthetic fixture in `InfrastructureTests.cs` |

### 8.3 Static re-verification (24 / 24 pass)

Re-run on the published tree: build configuration, single-TFM, no experimental theming, no
pragma suppression, 5 source projects, zero package references in `Contracts`/`Security`, no
SQLite/socket/HTTP in `Desktop`, memory isolation, no network API, all 16 required governance
files, no forbidden binaries, no secret patterns, no file-backed memory mode, `D2-11` present, no
`APPROVED` entry, zero APEX `PENDING` rows, close-to-tray fix present, OmniRoute untouched.

**These are static assertions. They are not a substitute for the CI run** — but the CI run
exists, is green, and is quoted in §2.1.

---

## 9. All 16 acceptance criteria

Vocabulary: **PASS** · **FAIL** · **BLOCKED** · **NOT VERIFIED**. A blocked criterion is **not**
counted as passed.

### R0-1 — Exactly one branch is canonical for AERON development

| | |
|---|---|
| **Required outcome** | `git ls-remote --heads` shows a single active development line; the others are archived. |
| **Status** | **BLOCKED** |
| **Evidence** | `arena/r0-integration` is the designated canonical line and its content subsumes all 13 other heads (PR #1's tree is byte-identical to merged PR #2; PR #3's and PR #8's heads are ancestors). But **13 other remote heads remain, none archived** — the literal check requires archiving, which is an Owner act. |
| **Outstanding dependency** | Branch consolidation / archiving of the superseded `arena/*` and `fix/m1-tray-lifecycle` heads. |
| **Owner action** | Authorise the archiving of the superseded heads (excluding `main` and the recovery-safety branch). |

### R0-2 — The canonical branch contains both `Memory/**` and `docs/foundation/S0.3-*.md`

| | |
|---|---|
| **Required outcome** | Both present on the canonical head. |
| **Status** | **PASS** |
| **Evidence** | 16 files under `src/Aeron.Infrastructure/Memory/`; `docs/foundation/S0.3-AUDIT-AND-PLAN.md` and `docs/foundation/S0.3-SQLITE3MC-INTEGRATION-REPORT.md` present. Verified on the published tree. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-3 — `git diff main..HEAD` shows no memory, spike or S0.3 file

| | |
|---|---|
| **Required outcome** | No memory, spike or S0.3 path differs between `main` and the canonical head. |
| **Status** | **BLOCKED** |
| **Evidence** | The literal check **fails**: `git diff --name-status origin/main HEAD` shows 47 added paths including all 16 memory files and the spike documents. No such file is *deleted* or *lost* — `--diff-filter=DM` shows only the 2 intended modifications. The canonical branch is a strict superset; `main` is its ancestor, so nothing is stranded. The criterion can only pass once `main` itself contains them. |
| **Outstanding dependency** | The Owner's fast-forward merge of the canonical branch into `main`. |
| **Owner action** | Merge after §4.2 is applied (§7.3). |

### R0-4 — `D2-10-SPIKE-REPORT.md` holds both the §1–§9 lineage and the newer §10 evidence

| | |
|---|---|
| **Required outcome** | Both present, no silent overwrite. |
| **Status** | **PASS** |
| **Evidence** | §10 at line 281; §1–§9 headings intact at lines 13, 24, 34, 48, 79, 87, 99, 127, 265. Both run sets retained. Independently corroborated by run `47542385176`, which reproduced the recorded 49/49 and 44/49 results with byte-identical DLL hashes. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-5 — Exactly one canonical spike path and one trigger glob (`arena/**`)

| | |
|---|---|
| **Required outcome** | One spike path and one branch trigger. |
| **Status** | **BLOCKED** |
| **Evidence** | The **trigger glob is exactly one** — `arena/**` — applied to all three spike workflows ✅ (`d2-10-repro-windows.yml`, `d2-10-s0.3-windows.yml`, `d2-10-spike-windows.yml`). The canonical CI, `ci-windows.yml`, triggers on `main` **plus** `arena/**` — two branch *entries*, but still one *glob*. The **executed** path is exactly one — `prototypes/d2-10-sqlite3mc/**` (1667-line harness); no build or run step references the older harness ✅. **But the literal path filter contains two entries**: the canonical path plus the retained legacy `spikes/d2-10-sqlcipher/**` (1178 lines), which is present so the retained harness cannot rot, because §10.3 of the spike report points at it. |
| **Outstanding dependency** | An Owner decision on harness consolidation — it cannot be done silently, because the spike report cites the retained path. |
| **Owner action** | Decide: consolidate to `prototypes/d2-10-sqlite3mc/` and retire the legacy harness, or formally accept the retained filter. |

### R0-6 — PR #3's close-to-tray fix is in the canonical tree

| | |
|---|---|
| **Required outcome** | The fix is present on the canonical head. |
| **Status** | **PASS** |
| **Evidence** | `src/Aeron.Desktop/MainWindow.xaml.cs:35` — `if (!_viewModel.IsExplicitExitInProgress && _viewModel.CloseToTray)` → `e.Cancel = true; _viewModel.MinimizeToTray();`. Merged as `6b3974c`; the whole R0 diff under `src/` is 2 files, 10 insertions / 5 deletions. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-7 — X hides to tray and does not exit; explicit Exit performs full shutdown

| | |
|---|---|
| **Required outcome** | PR #3's `MainWindow_CloseEvent_CloseToTrayEnabled_KeepsWindowAlive` and `ViewModel_RepeatedHideRestoreCycles…` pass. |
| **Status** | **PASS** |
| **Evidence** | Both facts exist (`DesktopTests.cs:304` and `:483`, the latter driving the real WPF close event on an STA thread) and **both now execute and pass**: the desktop suite is **14/14** on the published head, up from the 12/12 baseline — the +2 is exactly these two. |
| **Outstanding dependency** | The *physical* confirmation (tray icon, no ghost icon) is covered by T9 — §5, item 2 and item 7 — and is tracked under R0-11, not here. |
| **Owner action** | None for this criterion. Perform T9 for R0-11. |

### R0-8 — `M1-APEX-VERIFICATION.md` contains zero `PENDING OWNER APEX RUN`

| | |
|---|---|
| **Required outcome** | Zero occurrences. |
| **Status** | **PASS** |
| **Evidence** | `grep -c` → **0**. APEX-01 `VERIFIED (owner run)`, APEX-02/03/05 `PASS`, APEX-04 `PASS WITH OWNER-ACCEPTED DEVIATION` (≈ 280 MB against a ≤ 120 MB target, matching `D-M1-06`). |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-9 — `M2-DECISION-REGISTER.md` contains a `D2-11` entry

| | |
|---|---|
| **Required outcome** | A `D2-11` entry exists. |
| **Status** | **PASS** |
| **Evidence** | `## D2-11 — Memory and document at-rest encryption` at line 337, status `UNRESOLVED`. Opening it resolved nothing and authorised nothing. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-10 — CI green on the canonical head: 5 assemblies, 0 failures, security ≥ 60, total ≥ 110 (expected 225)

| | |
|---|---|
| **Required outcome** | A green CI run on the canonical head. |
| **Status** | **PASS** |
| **Evidence** | Run **`47600888156`** on the published head: `TotalPassed=225 | Failed=0 | Suites(5)`, `SecurityTestsExecuted=96` (≥ 60), 225 ≥ 110, **17/17 steps green**. The check-run is `Build, Test & Publish (Windows x64 · .NET 10 LTS)`, conclusion `success`. The preflight's source-counted prediction of **225** was exact; the desktop suite moved 12/12 → 14/14, exactly PR #3's two facts. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-11 — Every test in the §11 T1–T9 table passes on the canonical tree

| | |
|---|---|
| **Required outcome** | T1 through T9 all pass. |
| **Status** | **BLOCKED** |
| **Evidence** | **T1 PASS** — CI step 8 *Build solution (Release, warnings as errors)* green. **T2 PASS** — 5 assemblies, 0 failures, security 96, total 225. **T3 PASS** — architecture 9/9. **T4 PASS** — memory isolation within the 9. **T5 PASS** — desktop 14/14 including both PR #3 facts. **T6 PASS** — hygiene scan green. **T7 PASS** — `Self-test PASSED`. **T8 PASS** — the spike workflow started and ran on the canonical path. **T9 NOT PERFORMED** — the owner APEX re-verification (AT-M1-APEX-01…05) against the merged tree has not been done; the M1-era rows in the table predate this branch and predate PR #3's fix reaching the merged tree. |
| **Outstanding dependency** | The physical APEX machine and a human operator. The procedure and tooling are prepared (§5); the measurement is not. |
| **Owner action** | Execute the T9 checklist in §5 on APEX and record the measured values. |

### R0-12 — The seven named files no longer contain the claims listed in §6.3

| | |
|---|---|
| **Required outcome** | None of the §6.3 drift claims survive. |
| **Status** | **PASS** |
| **Evidence** | All ten §6.3 rows re-checked individually on the published tree — every one **FIXED**: `README.md` (Current Milestone → Milestone 2, not Owner-accepted), `AERON-FOUNDATION-ROADMAP.md` (223 tests, 12 open entries), `M2-BUILD-PROGRESS.md` (223 executed / 223 passed), `M2-ACCEPTANCE-CRITERIA.md` (gates 6–8 `SATISFIED (CI)`), `M2/README.md` (specification lock clarified, not `BLOCKED`), `MIGRATION-MAP.md` (real 16-file inventory), `SECURITY-AND-LICENSING-REVIEW.md` (8 static regexes), `M2-PREPARATION.md` (branch and run annotated historical), `D2-10-SPIKE-REPORT.md` (§10 present), `M1-APEX-VERIFICATION.md` (0 PENDING). Two further drifts were found and fixed by Mission 02. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-13 — The repository is private and `main` requires the CI check and at least one review

| | |
|---|---|
| **Required outcome** | `private == true`; `main` protected with the CI check required and at least one required review. |
| **Status** | **BLOCKED** |
| **Evidence** | `visibility: public`, `private: false`. `main` `protected: false`, `required_status_checks.checks: []`, `enforcement_level: "off"`, 0 rulesets, 0 reviews on any PR ever. The **required check now exists and has reported** (both on the branch and on `main`'s own HEAD), so the protection rule will be accepted. The visibility change is additionally **credential-blocked** — the installation token cannot perform it (§3.2). |
| **Outstanding dependency** | The Owner's web-UI visibility flip and the protection-rule application, plus the decision about the review model. |
| **Owner action** | §11.1 (visibility) and §11.2 (protection). Note that with one collaborator, `required_approving_review_count` must be **0** or the repository becomes unmaintainable (§4.2). |

### R0-14 — PR #1 and PR #8 are closed with a pointer to their successors

| | |
|---|---|
| **Required outcome** | Both closed with a pointer. |
| **Status** | **BLOCKED** |
| **Evidence** | Both remain **open** and untouched: #1 `dirty`, #8 `draft`/`dirty`. Both are fully classified with preservation evidence (§6.2) — #1's tree is byte-identical to merged PR #2; #8's head is an ancestor of the published branch with all 49 files present. Neither was closed, because automatic closure is forbidden. |
| **Outstanding dependency** | Owner authorisation to close. |
| **Owner action** | Approve the closures in §6.2; decide PR #3's retarget vs close. |

### R0-15 — No file-backed memory mode exists in the tree

| | |
|---|---|
| **Required outcome** | `grep -n 'FileBacked' src/Aeron.Infrastructure/Memory/MemoryOptions.cs` → no match. |
| **Status** | **PASS** |
| **Evidence** | `MemoryStorageMode` contains exactly `Disabled` and `EphemeralInMemory`; `grep -c FileBacked` → **0**; the default is `MemoryStorageMode.Disabled`; the guard test `StorageModes_HaveNoFileBackedOption_UntilD210IsDecided` is present; production wiring uses `MemoryOptions.Default`. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### R0-16 — `dotnet build` produces zero warnings with `-warnaserror`

| | |
|---|---|
| **Required outcome** | A warnings-as-errors build with zero warnings. |
| **Status** | **PASS** |
| **Evidence** | CI step 8 *Build solution (Release, warnings as errors)* → **success**, with `TreatWarningsAsErrors=true` and an empty `NoWarn` in `Directory.Build.props`, a single TFM, and no `#pragma warning disable` anywhere in `src/`. |
| **Outstanding dependency** | None. |
| **Owner action** | None. |

### 9.1 Tally

| Status | Count | Criteria |
|---|---:|---|
| **PASS** | **10** | R0-2, R0-4, R0-6, R0-7, R0-8, R0-9, R0-10, R0-12, R0-15, R0-16 |
| **FAIL** | **0** | — |
| **BLOCKED** | **6** | R0-1, R0-3, R0-5, R0-11, R0-13, R0-14 |
| **NOT VERIFIED** | **0** | — |

---

## 10. Remaining blockers

| # | Blocker | Kind | Owner action needed | Severity |
|---|---|---|---|---|
| **B1** | The repository is **public**; `D-M1-04` (`CONFIRMED`) requires private and the `LICENSE` is proprietary. The installation token **cannot** change visibility. | Security / credential | §3.3 — web UI, or a classic PAT with `repo` scope | **P0** |
| **B2** | `main` is **unprotected**: no required checks, no PR requirement, no conversation resolution, no force-push or deletion lock, no rulesets. | Security / governance | §4.2 — apply the prepared rule | **P0** |
| **B3** | **Zero reviews across the entire project history**, and one collaborator. | Governance | Add a second collaborator, then raise `required_approving_review_count` to 1 (§4.3) | **P0** |
| **B4** | **T9 not performed** against the published artifact. | Physical verification | Run the §5 checklist on APEX | **P0** |
| **B5** | PR #1, #3 and #8 remain open and stale. | Hygiene | §6.2 — approve closures and the retarget | P1 |
| **B6** | The canonical branch has **not** been fast-forwarded into `main`, so R0-3 cannot pass literally. | Integration | Authorise the merge (§7.3) | P1 |
| **B7** | The duplicate spike harness remains; the literal "exactly one path" of R0-5 is not met. | Technical / Owner decision | Consolidate or formally accept the retained filter | P1 |
| **B8** | The superseded `arena/*` and `fix/m1-tray-lifecycle` heads are not archived, so R0-1 cannot pass literally. | Hygiene | Authorise archiving (excluding `main` and the recovery branch) | P1 |
| **B9** | `D2-10` UNRESOLVED and `D2-11` UNRESOLVED ⇒ persistent memory stays disabled. | Owner decision | Resolve `OD-1`…`OD-8` | P1 |
| **B10** | 12 register entries open. The production posture is deliberately unusable: no Owner session can be minted, the vault refuses to store, the audit checkpoint does not resist rollback. | Owner decision | `D2-01-T1/T2`, `D2-05`/`D2-06`, `D2-07`, `D2-11` | P1 |
| **B11** | Two live policy engines and `AuthorityState.cs` wired into no production path. | Technical | Reconcile or quarantine with an architecture test | P1 |
| **B12** | Nugget read APIs apply **no `secret` exclusion** and use a second unenforced vocabulary (`low`/`med`/`high` vs `Public/Personal/Secret`), with zero tests. *(The 17 exclusion clauses cover the fact, event and chunk paths; the five nugget paths have none.)* | Technical / security | Fix before any persistence is enabled — R1-1, R1-6 | **P0 for persistence** |
| **B13** | Durable single-use approval across restart is **unproven**. | Technical / security | Add the V-01/V-02 test | P1 |
| **B14** | No memory backup or restore path; the removed experimental path is explicitly unsafe. | Technical / Owner decision | `D2-06` before `D2-11` | P1 |
| **B15** | GitHub's own secret-scanning verdict is **unknown** (403 for this token — same root cause as B1). The in-repo and full-history scans found nothing. | Security / credential | Enable secret scanning in the web UI, then re-check | P1 |
| **B16** | Dependabot alerts are **disabled**. | Security | Enable | P2 |
| **B17** | The M2 specification pack remains `PROPOSED / OWNER REVIEW REQUIRED`, not locked. | Owner decision | Review and lock | P1 |
| **B18** | The M1 working set is ≈ 280 MB against a ≤ 120 MB target, accepted for M1 closure only (`D-M1-06`) and explicitly not extended to M2. | Technical | Profiling and optimisation | P2 |
| **B19** | SQLCipher leaks plaintext into sorter spill files and writes the database on dispose — reproduced again in run `47542385176` (5/49). SQLite3MC passed 49/49 in the same run. | Technical | Do not select SQLCipher without a new design — the dominant argument for `OD-2` | P2 |
| ~~B20~~ | ~~`scripts/verify-apex-t9.ps1` has not been parsed by a real PowerShell parser.~~ **CLOSED in Mission 06** — both scripts are parsed by `System.Management.Automation.Language.Parser` on the Windows CI runner with **0 errors**, and the script's exit-code contract is covered by a **20/20** automated suite (CI run `47600888156`). See §13. | Verification | ✅ Closed | — |

---

## 11. Owner authorization requirements

Nothing in this section has been executed. Each item needs a separate, explicit Owner decision.

### 11.1 Repository visibility — B1

> **Authorise making `studioavenox-ux/aeron-core` private.**
>
> *Required because the current credential cannot do it (§3.2). Perform via the web UI (§3.3
> Path A) or re-authorise with a classic PAT carrying the `repo` scope (Path B).*
> *Decide first whether to accept the Actions-minutes consequence of a private repository.*
> *Verification required before this blocker may be closed:*
> `gh api repos/studioavenox-ux/aeron-core --jq '{visibility, private}'` → `{ "visibility": "private", "private": true }`.

### 11.2 Branch protection on `main` — B2, B3

> **Authorise applying the branch protection rule in §4.2.**
>
> *It requires: pull requests before merging; the check `Build, Test & Publish (Windows x64 · .NET 10 LTS)`; conversation resolution; no force pushes; no branch deletion; no bypassing required checks (including by admins).*
>
> **The review count must be 0 while there is one collaborator.** Setting it to 1 would make the
> repository impossible for the Owner to maintain and would block the R0 fast-forward itself.
> Raise it to 1 once a second collaborator exists.
>
> *Also decide: `enforce_admins: true` (recommended — the Owner must use PRs for every change,
> including emergencies) or `false`.*

### 11.3 Pull request dispositions — B5

> **Authorise closing PR #1 and PR #8** with the pointer comments in §6.2, and **decide PR #3**:
> retarget its base onto `arena/r0-integration` (recommended — preserves the review record for
> the tray-lifecycle fix) or close it as already-integrated.

### 11.4 Branch consolidation — B8

> **Authorise archiving the superseded remote heads** (`arena/8ed7a07b`, `arena/14c8988d`,
> `arena/1a69006b`, `arena/64f6701f`, `arena/878fc55f`, `arena/073280ba`, `arena/9c2318d0`,
> `arena/a05ebbcc`, `arena/c1cac97e`, `arena/e01239ac`, `arena/f3aabf10`,
> `fix/m1-tray-lifecycle`) so R0-1 can pass literally.
>
> **`main` and the local recovery-safety branch `r0-recovery-snapshot` are excluded from this
> authorisation.** The recovery branch requires a separate, explicit instruction to delete.

### 11.5 Main integration — B6

> **Authorise opening the PR `arena/r0-integration` → `main` and merging it as a
> fast-forward** (§7.3). It is a clean fast-forward — no conflict resolution, no merge commit,
> no history rewrite, `behind_by = 0`.
>
> *Recommended order: apply §11.2 first, so the merge lands through a PR with the CI gate
> enforced and the conversation resolved.*

### 11.6 T9 physical verification — B4

> **Authorise and schedule the T9 run on the APEX machine** (§5), using the published artifact
> from run `47600888156` and the checklist in §5.4.
>
> *Record the **measured** values. A green automated sweep is not a T9 pass; the 13 manual rows
> must each be performed and recorded.*
>
> *The tool is hardened and independently verified as of Mission 06: it parses with the real
> PowerShell parser with 0 errors, and its exit-code contract is covered by a 20/20 automated
> suite on a Windows runner (§13). What remains is the physical run itself.*

### 11.7 Remaining decisions

> **B7** — Decide the duplicate spike harness: consolidate to `prototypes/d2-10-sqlite3mc/` and
> retire `spikes/d2-10-sqlcipher/`, or formally accept the retained change-detection filter.
>
> **B9 / B10** — Confirm that `D2-10` and `D2-11` remain `UNRESOLVED` and that **no
> persistent-memory activation is authorised** during R0. Resolve `OD-1`…`OD-8` in R1, not now.
>
> **B15** — Enable secret scanning and Dependabot alerts in the web UI (the token cannot).

### 11.8 Explicitly not requested

| Action | Position |
|---|---|
| Force-push | **Refused** — and unnecessary; every push was a fast-forward |
| Merging into `main` | **Not performed** — §11.5 |
| Closing PRs | **Not performed** — §11.3 |
| Changing visibility | **Not performed** — credential-blocked; §11.1 |
| Changing branch protection, required checks or review rules | **Not performed** — §11.2 |
| Deleting branches | **Not performed** — §11.4 |
| Enabling persistent memory / adding `FileBacked` | **Refused** — §8.1 |
| Modifying OmniRoute | **Refused** — §8.2 |
| Modifying a security decision | **Refused** — the register holds zero `APPROVED` entries and stays that way |
| Executing anything on APEX | **Not performed** — no APEX operation was attempted; the tooling is prepared for the Owner to run |
| Beginning R1 | **Not begun** — R0 is not closed |

---

## 12. Final R0 verdict

### 12.1 Against the mission's closure requirements

| Closure requirement | Met? | Evidence |
|---|---|---|
| Successful remote Windows CI | ✅ **YES** | Run `47600888156` on the published head — 225 passed, 0 failed, 19/19 steps, executable published |
| Verified integration branch | ✅ **YES** | Published, 52 commits ahead / 0 behind `main`, fast-forwardable, 24/24 static checks, 24 files of security posture verified |
| Repository privacy resolved | ❌ **NO** | Still `public`; blocked by the credential (§3, §11.1) |
| Branch governance established | ❌ **NO** | `main` unprotected; 0 rulesets; 0 reviews (§4, §11.2) |
| Outstanding PRs accounted for | ⚠️ **PARTIAL** | All 11 inspected and classified with preservation evidence; **none closed** because closure is forbidden without authorisation (§6, §11.3) |
| T9 completed or explicitly retained as a blocker | ✅ **YES — retained as a blocker** | T9 has **not** been performed and is **explicitly retained as blocker B4**; the procedure and tooling are prepared (§5) |
| All 16 criteria accurately classified | ✅ **YES** | 10 PASS · 0 FAIL · 6 BLOCKED · 0 NOT VERIFIED (§9) |

### 12.2 Verdict

> ## R0 IS NOT CLOSED.
>
> **10 of 16 criteria PASS. 0 FAIL. 6 BLOCKED.**
>
> The engineering work that R0 required is **done and proven**: the branch topology is
> reconciled, the decision register carries its missing entry, the documentation drifts are
> corrected, PR #3's fix and the owner APEX evidence are in the tree, the memory subsystem is
> present but production-disabled, and the published branch is green on remote Windows CI at
> **225 passed, 0 failed, 17/17 steps** with a published win-x64 executable.
>
> **No criterion is blocked by missing engineering.** All six are blocked by an Owner action or
> by a physical machine this agent cannot reach:
>
> 1. **Privacy** — flip the repository to Private (B1).
> 2. **Governance** — apply the `main` protection rule (B2/B3).
> 3. **PR hygiene** — approve closing #1 and #8 and decide #3 (B5).
> 4. **Integration** — authorise the fast-forward into `main` (B6).
> 5. **Archival** — authorise archiving the superseded heads (B8).
> 6. **Hardware** — perform T9 on APEX (B4).
>
> **R1 must not begin until B1, B2/B3, B4, B5 and B6 are closed.** Blocker B12 (the nugget
> `secret` exclusion) is **P0 for persistence** and must be closed before any memory mode is
> enabled — and no memory mode may be enabled before `D2-11` is resolved.
>
> **A note on what has not been verified.** T9 has not been run against the published artifact.
> The APEX rows in `M1-APEX-VERIFICATION.md` are from the M1 era, against an earlier tree, and
> **must not be read as verification of this build**. The working-set figure of ≈ 280 MB is a
> historical M1 measurement under an accepted deviation; the fresh APEX run must record its own
> number.
>
> **What Mission 06 changed is the quality of the tool, not the status of the test.** As of
> Mission 06 the T9 script is parsed by the **real PowerShell parser** with 0 errors and its
> exit-code contract is covered by a **20/20** automated suite on a Windows runner (§13). The
> full sweep itself has **still never been executed**, because it needs a human at the tray, so
> **T9 remains a release blocker** and **R0-11 remains BLOCKED**.

---

## 13. Mission 06 — T9 verification hardening

Mission 05 produced `scripts/verify-apex-t9.ps1` but could not execute it: no PowerShell was
available in the authoring environment and the binary distribution hosts were unreachable. The
script was therefore delivered **structurally validated but never parsed and never executed**.
Mission 06 closes that gap.

### 13.1 The discovered defect

The stated defect was in `-ObserveOnly`:

| | Before |
|---|---|
| No AERON process running | recorded as **`FAIL`**, but the script still **`exit 0`** |
| Three AERON processes running | recorded **three `PASS` rows** — one per process — and **`exit 0`** |

The second case is the more serious one. The original loop was:

```powershell
foreach ($p in $observed) {
    Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'PASS' ...
}
```

Every process produced its own `PASS` row, so a machine with three stray instances produced
three passing assertions and a successful exit code. **Several unexpected AERON instances were
therefore reported as a successful single-instance observation** — the exact outcome the mission
forbids. The report's automated-assertion counter could not detect it either, because every row
it counted was `PASS`.

The first case was an inconsistency rather than a false pass: a `FAIL` row existed but the exit
code said success, so a caller checking only `$LASTEXITCODE` would read a failed observation as
a successful one.

**Two further defects were found by the test suite during Mission 06** (§13.4):

| # | Defect | Consequence |
|---|---|---|
| D2 | A parameter rejected by the PowerShell **parameter binder** — an out-of-range value, or a missing mandatory parameter — aborts *before the script body runs*, and PowerShell maps that to **exit 1**. | A usage error was indistinguishable from a failed assertion, in both directions. |
| D3 | Returning a `List` from a PowerShell function **enumerates** it, so an empty problem list came back as `$null`. | `$null.Count` under `StrictMode` is a terminating error, which the catch block turned into **exit 2** — every invocation failed. |

### 13.2 The correction

**The exit-code contract is now uniform across every mode and is stated in the script header:**

| Exit | Meaning |
|---:|---|
| **0** | Every automated assertion that could be evaluated held. |
| **1** | The script ran to completion and **at least one automated assertion FAILED**. |
| **2** | The script **could not perform its function**: a runtime, executable, environment or output-path prerequisite was missing, an invocation was invalid, or the run aborted on an unexpected error. |

Three rules make that contract hold:

1. **A missing prerequisite is not an assertion failure.** The operating-system baseline, the
   desktop runtime, the executable and the report output path are now reported with status
   **`BLOCKED`**, never `FAIL`, and any of them produces **exit 2**. A `BLOCKED` row can no
   longer be mistaken for a passing assertion, and the automated-failure counter — which only
   counts `AUTO`+`FAIL` — can no longer dilute a real failure.
2. **`-ObserveOnly` is an assertion, not a report.** Exactly one instance → `PASS` → exit 0. No
   instance → `FAIL` → exit 1. More than one instance → `FAIL` → exit 1, with the count and the
   PIDs in the evidence. The multi-instance case now has a single row, so the counter sees it.
3. **Every invalid invocation exits 2.** The declarative `Mandatory`, `ValidateNotNullOrEmpty` and
   `ValidateRange` attributes were removed from the public parameters and the contract is now
   enforced in the script body, which parses and range-checks each value and reports every
   problem at once (`INVALID PARAMETER: …`).

**`ObserveOnly` never launches or terminates anything, and `-PreflightOnly` never launches
anything.** Both are asserted by the suite, not merely asserted in prose.

Further hardening applied in the same pass:

| Area | Change |
|---|---|
| Report creation | A report that cannot be created is **exit 2** with a clear message, instead of an unhandled terminating error (which PowerShell maps to exit 1). The report is also **validated as written and non-empty** on every exit path. |
| Executable start | A failure to start the executable is now **exit 2**, not an unhandled error. |
| Operator exit | The sweep now **waits** for the operator to perform the explicit tray Exit before the clean-shutdown assertion is evaluated. Previously `T9-08a` was evaluated against a state the operator had not yet reached. |
| Abort cleanup | An aborted run stops **only** the instance the script itself started, so a stray instance is never left behind. A normal completion leaves the machine exactly as the operator left it. |
| Folder snapshot | The walk is **bounded** (`-MaxFiles`), **skips reparse points** so it cannot loop or leave the requested root, and **excludes the report file itself** — writing the report into the Documents folder could previously produce a spurious `T9-05c` failure. |
| Snapshot independence | The Documents and OmniRoute snapshots are now independent; an OmniRoute path can be supplied even when the Documents folder is absent. |
| Runtime probe | The desktop-runtime probe **falls back to the shared framework directory**, so a runtime-only installation (no SDK, no `dotnet` host on `PATH`) is still detected. |
| Machine-readable output | The report now carries a stable, unwrapped block: `RESULT\|<id>\|<method>\|<status>\|<evidence>`. It is what the test suite asserts against, and it makes the report machine-checkable by any later tooling. |

### 13.3 Parser validation — with a real PowerShell parser

**The parser used is `System.Management.Automation.Language.Parser`, the one inside PowerShell
itself.** No text-level approximation, no bracket counting, no regex heuristic.

The authoring environment has no PowerShell and the release-asset hosts are unreachable
(`objects.githubusercontent.com` and the S3 release bucket both fail the TLS handshake). The
authoritative parse therefore runs on the **Windows CI runner**, which ships PowerShell 7.

A dedicated CI step parses **both** scripts and fails the build on any parse error:

```yaml
- name: Parse the T9 APEX verification script with the real PowerShell parser
  shell: pwsh
  run: |
    $files = @('.\scriptserify-apex-t9.ps1', '.\scripts	est-verify-apex-t9.ps1')
    ...
    [void][System.Management.Automation.Language.Parser]::ParseFile($resolved, [ref]$tokens, [ref]$errors)
```

**Result on the final commit (`58c9550`, run `47600888156`): the parse step passed.** Both
scripts parse with **0 errors**. The suite's own `T-01` and `T-02` repeat the same parse
independently, so the file is validated twice by two different code paths.

For fast local feedback during authoring, a `tree-sitter` PowerShell grammar was also used to
parse the scripts locally. That is a genuine parse, but it is **not** the PowerShell parser and
is **not** what the report relies on — the PowerShell parser on CI is.

### 13.4 Test evidence

`scripts/test-verify-apex-t9.ps1` (542 lines) runs the script under test as a **child process**
and asserts its **real exit code** and the contents of the report it produced. It never launches
the real AERON executable and never touches a real application state directory: a renamed copy
of the system `ping` utility stands in for an instance, under a unique process name
(`AeronT9Test`), and is always stopped again.

**Result on the final commit: 20 tests run, 20 passed, 0 failed** (CI run `47600888156`,
step *Verify the T9 APEX verification script exit-code contract and safety invariants*).

| ID | Test | Result |
|---|---|---|
| T-01 | The script under test parses with the **real** PowerShell parser | ✅ 0 parse errors |
| T-02 | This test suite parses with the **real** PowerShell parser | ✅ 0 parse errors |
| T-03 | ObserveOnly with **no** running process reports `FAIL` and exits **1** | ✅ |
| T-04 | ObserveOnly with **exactly one** running process reports `PASS` and exits **0** | ✅ |
| T-05 | ObserveOnly **neither launches nor terminates** an instance | ✅ count before = count after |
| T-06 | ObserveOnly with **multiple** running instances reports `FAIL` and exits **1** | ✅ `found 2 … NOT a successful single-instance observation` |
| T-07 | Preflight **success** reports `PASS` and exits **0** | ✅ |
| T-08 | **PreflightOnly never launches** an instance | ✅ count before = count after |
| T-09 | Preflight **failure** reports `BLOCKED` and exits **2** | ✅ |
| T-10 | A **missing executable** reports `BLOCKED` and exits **2** | ✅ |
| T-11 | A **missing runtime** reports `BLOCKED` and exits **2** | ✅ |
| T-12 | An output path that is a **directory** exits **2** with a clear message | ✅ |
| T-13 | An output directory that **cannot be created** exits **2** with a clear message | ✅ |
| T-14 | The **only file created** is the configured report | ✅ exactly 1 file, named `report.txt` |
| T-15 | The script contains **no operation that could modify the machine** | ✅ all 11 prohibited-operation classes absent |
| T-16 | The **only process** the script starts is the executable under test | ✅ 2 `Start-Process` calls, both on `$ExecutablePath` |
| T-17 | `New-Item` is used **only** to create the report directory | ✅ 1 occurrence, `-ItemType Directory` |
| T-18 | The exit-code contract is **documented in the script header** | ✅ |
| T-19 | An **out-of-range parameter** exits **2**, not 1 | ✅ |
| T-20 | A **missing required parameter** exits **2**, not 1 | ✅ |

T-15 asserts, against the script's own source, the absence of: registry writes
(`Set-ItemProperty`, `New-ItemProperty`, …), destructive filesystem operations
(`Remove-Item`, `Move-Item`, `Rename-Item`, `Copy-Item`), arbitrary file writes
(`Set-Content`, `Add-Content`, `Out-File`, `Export-Csv`, `Export-Clixml`), firewall changes,
Defender changes, software installation, network access, dynamic code execution, credential
access, service control, and **any** `Stop-Process` used with `-Name` — the script can only ever
stop an instance by explicit PID.

**D2 and D3 (§13.1) were found by this suite, not by inspection.** T-09 initially failed because
it used a build number outside the parameter's valid range and was therefore testing the
invalid-parameter path rather than the unmet-prerequisite path it was written for. Fixing the
test exposed D2. Fixing D2 exposed D3, which made every invocation exit 2. Both are fixed, and
the suite now covers both classes explicitly (T-09 and T-19/T-20).

### 13.5 Remaining limitations

These are stated plainly; none of them is hidden by a passing test.

| # | Limitation | Effect |
|---|---|---|
| L-1 | **The full sweep has never been executed.** CI exercises `PreflightOnly`, `ObserveOnly` and the error paths; it does not launch the real AERON executable, because the sweep needs a human for the explicit tray Exit. | `T9-03a` … `T9-12c` are still unverified against a running instance. **T9 remains a release blocker.** |
| L-2 | The **manual** rows (13) are unverified by definition. | They require a human on APEX. |
| L-3 | The `T9-09a` / `T9-10a` / `T9-11a` resource figures come from `scripts/measure-apex-m1.ps1`, which is a separate helper with its own self-test. | The M1 helper's counter logic is CI-verified; the **measured values** are not. |
| L-4 | The suite's stand-in instance is a renamed `ping` utility, not the real application. It proves the **instance-count contract**, not the application behaviour. | The application behaviour is what T9 is for. |
| L-5 | The suite's runtime scenario is **environment-derived**: it uses the default desktop-runtime requirement when that runtime is installed, and an equivalent override when it is not. | The **default** requirement is exercised on a machine that has it; the *unmet* path is exercised deliberately by T-11. |
| L-6 | The script was **not** executed on APEX, and no APEX operation was attempted during Mission 06. | The Owner runs it. |
| L-7 | The parser check proves the file is **syntactically valid PowerShell**. It does not prove the behaviour is correct on APEX. | T-1 … T-20 and the T9 checklist together. |
| L-8 | The CI log archive host (`productionresultssa14.blob.core.windows.net`) is unreachable from the authoring environment. | The suite result is therefore also emitted as a **check annotation**, which is readable from the API and the pull-request view. The full log remains available to the Owner in the GitHub UI. |

### 13.6 Effect on the R0 verdict

**None of the sixteen criteria changes status.** T9 has still not been performed on the physical
APEX machine, so **R0-11 stays BLOCKED** and **R0 remains open**. What changed is the quality of
the evidence behind the remaining blocker:

* The T9 procedure now rests on a script that is **parsed by the real PowerShell parser**,
  covered by a **20-scenario automated suite that passes on a Windows runner**, and whose
  exit-code contract is **unambiguous**.
* Blocker **B20** in §10 is **closed**: the script no longer rests on a structural approximation.
* The Owner can now run the checklist with a trustworthy tool and a documented pass/fail
  interpretation, and the report it writes is machine-readable.

The four gates that remain are unchanged: **B1** privacy, **B2/B3** governance, **B5** PR
hygiene, **B4** the physical T9 run itself.

---

*Mission 05 was read-only with respect to GitHub. The only file added to the repository is
`scripts/verify-apex-t9.ps1`, a read-only verification helper, together with this report. No
visibility change, branch-protection change, PR closure, merge into `main`, branch deletion,
force-push, memory activation, OmniRoute modification, security-decision modification, or
operation on APEX was performed. No measurement was fabricated. No decision was approved.*

---

*AERON — Build for reliability. Engineer for intelligence. Protect the owner.*
