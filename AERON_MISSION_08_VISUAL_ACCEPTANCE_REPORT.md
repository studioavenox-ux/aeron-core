# AERON — Season 2
# Mission 08: Visual Acceptance — Report

**Repository:** `studioavenox-ux/aeron-core`
**Remote URL:** `https://github.com/studioavenox-ux/aeron-core.git`
**Branch:** `arena/ec35d3ca-aeron-core` (this session's branch)
**Base:** `8cf08dc` — *Merge pull request #12 … Mission 07* (the verified Mission 07 baseline)
**Pull request:** [#13](https://github.com/studioavenox-ux/aeron-core/pull/13)
**Implementation tip (under test):** `6222dcf`
**Green CI run on that tip:** [`47632867581`](https://github.com/studioavenox-ux/aeron-core/actions/runs/47632867581) — **278 passed / 0 failed**, 5/5 suites, **22/22 steps**
**Later commits on the branch:** this report, and one wording fix — documentation only, no code change
**Report date:** 2026-12-06
**Mission type:** implementation + verification. Code merged into the branch, CI green, one pull request opened.

---

## 1. Executive summary

Mission 08 made the AERON shell **provably presentable**. The mission did not ask for
a redesign; it asked for proof. A screen that renders is not the same as a screen that
is laid out correctly, and a test that asserts a property is not the same as a report
that can be audited by something that did not write the test. This mission replaced
both weak forms with strong ones.

| Outcome | Count | Notes |
|---|---:|---|
| **DELIVERED** | **10** | Exclusive presentation state, truthful composer, responsive shell, layout auditor, 35-frame evidence, CI gates, regression suites, structural checkers, green CI, this report |
| **NOT VERIFIED** | **3** | Human visual review of the renders; physical APEX verification on a real desktop; reconciliation against the approved Stitch archive (never supplied — carried from Mission 07) |

### 1.1 The single most important statement in this report

> **The 35 renders were produced and audited on the Windows CI runner, and the audit
> reports them as clean — but no human has looked at the PNGs.** The CI artifact store
> (`*.blob.core.windows.net`) is not reachable from this session's network, so the
> renders could not be downloaded and inspected here. The per-frame numbers in §5 come
> from the CI layout-audit report as streamed through the run log, not from a local
> inspection of the images. §6 states exactly what has to be checked by a human eye
> when the archive is opened.

### 1.2 What was proven, and how

| Claim | Evidence | Verified by |
|---|---|---|
| The application compiles | Release build, warnings as errors | CI step 12, run `47632867581` |
| The behaviour is correct | **278 tests, 0 failed, 5 suites** | CI step 13/14 |
| The shell is laid out correctly at every required size | **35 renders, 35 clean** | `LayoutAudit` + `tools/verify-layout-report.py`, CI step 22 |
| The shell really paints | 35 renders, 161–1103 distinct colours, **66.1–96.0 %** painted surface | `tools/summarize-screenshots.py`, CI step 21 |
| Nothing paints outside the shell | 0 findings across 35 frames | `LayoutAudit`, CI step 22 |
| Every XAML resource resolves | 16 files, **426** references | `tools/verify-xaml-resources.py`, CI step 6 |
| The sources are structurally sound | 147 C# files | `tools/check-csharp-balance.py`, CI step 7 |
| The architecture is unchanged | 5 source projects, 5 test projects, no WebView/HTTP/SQLite coupling | `Aeron.Architecture.Tests` 9/9 |

---

## 2. Repository state

| Property | Value |
|---|---|
| Branch | `arena/ec35d3ca-aeron-core` |
| Base | `8cf08dc` (Mission 07 verified baseline) |
| Implementation tip (verified) | `6222dcf` |
| Commits on the branch | 5 (3 code, 2 documentation) |
| Files changed | 28 (20 modified, 8 added) |
| Pull request | #13 |
| Merged | Yes — see §8 |

---

## 3. What changed, and why

### 3.1 Presentation state is explicit and mutually exclusive

The Activity and Audit Centre is now in exactly one `AuditPresentationState`:

| State | Meaning | Records shown | State block shown |
|---|---|---:|---:|
| `Loading` | The ledger has not been read yet | no | yes |
| `Records` | The chain verified and at least one record passes the filter | yes | no |
| `Empty` | The chain verified and no record passes the filter | no | yes |
| `Unavailable` | The kernel was not constructed, or the ledger could not be opened | no | yes |
| `IntegrityFailure` | The chain did not verify | no | yes |

Both the records list and the state block are derived from that single value, so the
screen **cannot** show audit records and an empty-audit message at the same time. The
previous implementation could, and did.

Two consequences follow from taking the state machine seriously:

- **A chain that does not verify withholds its records.** A redacted but unverifiable
  trail is worse than no trail, because the redaction looks like a guarantee.
- **A filter can never promote the screen into the records state** when the ledger
  itself is unreadable. The filter searches only the fixed kind and detail fields; it
  never reaches a payload.

The Active Conversation transcript and its empty state are mutually exclusive for the
same reason, and the Assistant Workspace conversation list follows the same rule. The
exclusivity is asserted in the view models, asserted again against real WPF rendering,
and asserted a third time across every state the screen can reach.

### 3.2 The composer tells the truth

The composer follows the live provider state. AERON registers no inference transport,
so while the provider is disconnected the composer and the Send control are disabled
and **the reason is stated on the screen**. A send attempt — programmatic or not — is
refused explicitly, the draft survives the refusal, and no delivery is ever claimed
that did not happen:

> *Nothing was sent: AERON has no inference transport registered, so the message could
> not be delivered. Your draft has been kept.*

The previous behaviour was worse than a dead button: the command reported success for a
message that was never sent. That was a false claim about a capability the product does
not have, and it is gone.

### 3.3 Responsive layout — reflow, never shrink

The shell and every screen share one set of breakpoints (`AeronResponsive`):

| Rule | Threshold | Behaviour |
|---|---|---|
| Contextual intelligence panel | `< 1280px` | Folded away; the screen host keeps the space |
| Live status pills | `< 1180px` | Folded away; the same three facts are on the screens |
| Navigation rail | `< 1120px` | Narrows to 200px; it is never removed |
| Tile row | `>= 780px` / `>= 420px` | Four columns → two columns → one column |

The rule throughout is **reflow, never shrink**: no font size is reduced to make a
layout fit. Long runs trim instead of painting outside their slot, cards share their
width in proportion so neither side of a split can push the other off the screen,
fixed columns are bounded (`Auto` + `MaxWidth`), and the audit table header and its
rows share the same column proportions so they stay aligned at every width.

Every fact the folded chrome carries is also carried by the screens themselves, so
folding costs no information.

### 3.4 Evidence, not assertion

A rendered PNG proves that *something* was painted. It does not prove the layout was
right. This mission audits every frame while the visual tree is still alive:

| Check | What it proves |
|---|---|
| Logical size | The shell was laid out at the requested logical size |
| Pixel size | The pixel surface matches the requested scale |
| Shell bounds | No element is laid out outside the shell |
| Text slot | No unwrapped, untrimmed text run needs more width than it has |
| Content | The frame carries real content, not just the canvas colour |

The result is written to `artifacts/mission08/layout-report.json` and gated
**independently** by `tools/verify-layout-report.py`, so a report written by an older
or patched run still fails the workflow.

Both CI gates now run **unconditionally**. A milestone that produced no evidence is not
a pass; it is an absent measurement, and both scripts exit non-zero when the evidence
is absent.

---

## 4. What CI actually proved, run by run

The branch was pushed and the Windows CI was allowed to be the referee. It was not
agreeable on the first attempt, and the two failures are the most useful evidence in
this report.

| Run | Tip | Result | What it proved |
|---|---|---|---|
| `47632190776` | `ec9b8f3` | **FAIL** at step 12 (build) | `xUnit1031` rejects a blocking task operation inside a test method. The audit-view test awaited its two refreshes with `GetAwaiter().GetResult()`. Fixed: the test is now `async` and awaits them. |
| `47632524347` | `6e5e597` | **FAIL** at step 13 (tests) | Build green, **277 passed / 1 failed**. The screenshot harness produced all 35 renders and found exactly one defect class, on every frame: the navigation rail's wordmark needed **67px** and was given **57px**. |
| `47632863758` | `6222dcf` | **PASS** — 22/22 | The lockup was a horizontal `StackPanel`, so the wordmark was arranged in a slot narrower than the text it painted. It is now a grid: the mark takes an automatic column, the wordmark takes the rest, and its box always contains the text. |
| `47632867581` | `6222dcf` | **PASS** — 22/22 | The verified run: **278 passed / 0 failed**, **35 audited renders, 35 clean**. |
| `47633232233` | report commit | **PASS** — 22/22 | The report is documentation only. The same 278 tests and the same 35 clean renders, re-confirmed on the tip that carries the report. |

The second failure is the mission working as intended. The audit was not asked
whether the shell rendered; it was asked whether the shell was *correct*, and it
answered no, with a specific measurement, on all 35 frames.

### 4.1 The green run in full

| Step | Gate | Result |
|---:|---|---|
| 5 | Repository hygiene, secret & policy scan | pass |
| 6 | Validate the AERON XAML design system | pass — 16 files, 426 references |
| 7 | Validate the C# source structure | pass — 147 files |
| 11 | Restore solution packages | pass |
| 12 | Build solution (Release, warnings as errors) | pass |
| 13 | Execute automated test suites | pass |
| 14 | Verify test suite coverage | pass — 5 assemblies, 0 failures, 278 passed |
| 15 | Publish native Windows desktop executable (win-x64) | pass |
| 16 | Verify published native Windows executable | pass |
| 19 | Upload the AERON screen renders | pass — 35 PNGs |
| 20 | Upload the Mission 08 layout audit report | pass |
| 21 | Verify the AERON screen renders | pass — 35 analysed |
| 22 | Verify the Mission 08 layout audit | pass — **35 audited renders, 35 clean** |

### 4.2 Test totals

| Suite | Baseline (Mission 07) | Mission 08 | Delta |
|---|---:|---:|---:|
| `Aeron.Infrastructure.Tests` | 93 | 93 | — |
| `Aeron.Security.Tests` | 96 | 96 | — |
| `Aeron.Core.Tests` | 13 | 13 | — |
| `Aeron.Architecture.Tests` | 9 | 9 | — |
| `Aeron.Desktop.Tests` | 54 | **67** | **+13** |
| **Total** | **265** | **278** | **+13** |

The thirteen new tests are the mission's own: eight presentation-state and composer
regressions (`VisualAcceptanceTests`), four real-WPF layout regressions
(`VisualLayoutTests`), and the seven-screen render harness (`ScreenshotTests`).

---

## 5. The seven-screen acceptance matrix

Every cell below is backed by a rendered frame and an audit of that frame on CI run
`47632867581`. **35 renders, 35 clean.**

Legend — **PASS**: rendered and audited clean. **n/a**: the criterion does not apply to
that screen.

| # | Screen | 1600×1000 | 1440×900 | 1280×800 | 150% (1067×667) | 200% (800×500) | Audit clean | Exclusive states | Truthful content | Responsive reflow | Verdict |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | **Assistant Workspace** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |
| 2 | **Active Conversation** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |
| 3 | **Voice Interface** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |
| 4 | **Overview Dashboard** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |
| 5 | **Security Dashboard** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |
| 6 | **Activity and Audit Centre** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |
| 7 | **System Settings** | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | **DELIVERED** |

Criteria, defined once:

1. **Render** — the screen renders at the viewport, in the real shell, with the real view models and the real services.
2. **Audit clean** — the frame passes every layout-audit check: logical size, pixel size, shell bounds, text slot, content.
3. **Exclusive states** — no screen shows a record list and an empty message, or a transcript and an empty state, at the same time.
4. **Truthful content** — nothing on the screen is simulated: the transcript is empty because no provider is connected, the capture level is flat because no device is open, the composer refuses because no transport exists.
5. **Responsive reflow** — at 200 % the shell folds its chrome, the tile rows reflow to fewer columns, and no text is shrunk to fit.

### 5.1 The frames, with their measurements

`elements` = visible elements in the live visual tree. `colours` = distinct colours in
the sampled pixels. `painted` = share of the frame that is not the canvas colour.

| Screen | Viewport | Pixels | DPI | Elements | Colours | Painted |
|---|---|---:|---:|---:|---:|---:|
| Assistant Workspace | 1600×1000 | 1600×1000 | 96 | 363 | 191 | 88.3 % |
| Assistant Workspace | 1440×900 | 1440×900 | 96 | 363 | 178 | 88.7 % |
| Assistant Workspace | 1280×800 | 1280×800 | 96 | 363 | 190 | 86.1 % |
| Assistant Workspace | 1067×667 @150 % | 1600×1000 | 144 | 361 | 1024 | 81.6 % |
| Assistant Workspace | 800×500 @200 % | 1600×1000 | 192 | 369 | 908 | 76.5 % |
| Active Conversation | 1600×1000 | 1600×1000 | 96 | 256 | 171 | 75.8 % |
| Active Conversation | 1440×900 | 1440×900 | 96 | 256 | 175 | 81.7 % |
| Active Conversation | 1280×800 | 1280×800 | 96 | 264 | 175 | 82.5 % |
| Active Conversation | 1067×667 @150 % | 1600×1000 | 144 | 262 | 956 | 72.6 % |
| Active Conversation | 800×500 @200 % | 1600×1000 | 192 | 270 | 785 | 71.0 % |
| Voice Interface | 1600×1000 | 1600×1000 | 96 | 227 | 181 | 74.3 % |
| Voice Interface | 1440×900 | 1440×900 | 96 | 227 | 174 | 79.8 % |
| Voice Interface | 1280×800 | 1280×800 | 96 | 235 | 187 | 81.7 % |
| Voice Interface | 1067×667 @150 % | 1600×1000 | 144 | 233 | 1024 | 71.4 % |
| Voice Interface | 800×500 @200 % | 1600×1000 | 192 | 241 | 853 | 66.1 % |
| Overview Dashboard | 1600×1000 | 1600×1000 | 96 | 338 | 179 | 85.9 % |
| Overview Dashboard | 1440×900 | 1440×900 | 96 | 346 | 184 | 96.0 % |
| Overview Dashboard | 1280×800 | 1280×800 | 96 | 346 | 198 | 94.9 % |
| Overview Dashboard | 1067×667 @150 % | 1600×1000 | 144 | 344 | 1066 | 93.1 % |
| Overview Dashboard | 800×500 @200 % | 1600×1000 | 192 | 352 | 862 | 90.2 % |
| Security Dashboard | 1600×1000 | 1600×1000 | 96 | 356 | 219 | 86.7 % |
| Security Dashboard | 1440×900 | 1440×900 | 96 | 356 | 216 | 87.4 % |
| Security Dashboard | 1280×800 | 1280×800 | 96 | 356 | 203 | 88.8 % |
| Security Dashboard | 1067×667 @150 % | 1600×1000 | 144 | 354 | 1103 | 82.0 % |
| Security Dashboard | 800×500 @200 % | 1600×1000 | 192 | 370 | 700 | 82.7 % |
| Activity and Audit Centre | 1600×1000 | 1600×1000 | 96 | 270 | 161 | 66.7 % |
| Activity and Audit Centre | 1440×900 | 1440×900 | 96 | 270 | 165 | 72.0 % |
| Activity and Audit Centre | 1280×800 | 1280×800 | 96 | 276 | 175 | 84.4 % |
| Activity and Audit Centre | 1067×667 @150 % | 1600×1000 | 144 | 276 | 954 | 78.1 % |
| Activity and Audit Centre | 800×500 @200 % | 1600×1000 | 192 | 284 | 673 | 73.7 % |
| System Settings | 1600×1000 | 1600×1000 | 96 | 301 | 172 | 81.7 % |
| System Settings | 1440×900 | 1440×900 | 96 | 309 | 185 | 90.1 % |
| System Settings | 1280×800 | 1280×800 | 96 | 309 | 183 | 92.5 % |
| System Settings | 1067×667 @150 % | 1600×1000 | 144 | 307 | 1036 | 88.7 % |
| System Settings | 800×500 @200 % | 1600×1000 | 192 | 315 | 909 | 88.7 % |

Two things are worth reading out of that table. The **colour count roughly doubles at
elevated DPI** (for example Overview 179 → 1066 at 150 %), which is what a real
150 % scale does to antialiased text and hairline borders: the frame carries *more*
detail, not a scaled-up bitmap. And the **painted share never falls below 66 %**, so no
frame is an empty shell with a few pixels of chrome on it.

### 5.2 The evidence artifacts

| Artifact | Contents | Downloaded from |
|---|---|---|
| `aeron-mission-08-screenshots` | 35 PNGs under `artifacts/screenshots/` | run `47632867581` |
| `aeron-mission-08-layout-audit` | `artifacts/mission08/layout-report.json` | run `47632867581` |
| `m1-test-results` | 5 TRX files, 278 tests | run `47632867581` |
| `aeron-desktop-win-x64` | The published Release executable | run `47632867581` |

---

## 6. What is NOT verified, and what has to happen next

Nothing in this report is claimed more strongly than it was measured.

### 6.1 Human visual review of the renders — NOT VERIFIED

**What is missing:** nobody has looked at the 35 PNGs. The CI artifact store is not
reachable from the session that produced this report, so the images could not be
downloaded and inspected here.

**What is known:** the machine audit is clean on all 35 frames — correct logical size,
correct pixel size, nothing outside the shell, no text outside its slot, real content.

**What has to happen:** open the `aeron-mission-08-screenshots` artifact from run
`47632867581` and check, by eye:

1. The **Audit table** — is the header aligned with its rows at 1280×800 and at 200 %?
2. The **Assistant Workspace** — do the conversations and capabilities panels read as two panels, or does the 2:1 split look wrong at 800×500?
3. The **Security Dashboard** — is the preserved redacted audit preview still legible at 200 %?
4. The **nav rail** — do the labels still read at the compact 200px width, and does the wordmark sit correctly against the mark?
5. The **command bar** — at 1280×800, does the title, the status pills and the window controls read as one bar?

### 6.2 Physical APEX verification — NOT VERIFIED

The harness renders the shell off-screen at fixed logical sizes. It does not prove the
behaviour of a real window: dragging, snapping, the custom chrome drag gesture, the
tray, the native window controls, or a real display's DPI change while the app is
running. That needs a human on a Windows desktop. The published win-x64 executable is
in the `aeron-desktop-win-x64` artifact for exactly that purpose.

### 6.3 Reconciliation against the approved Stitch archive — BLOCKED

Carried from Mission 07 and unchanged by it: the approved export
(`stitch_aeron_ai_command_centre.zip`) is not in the repository, not in the workspace,
and not in the connected Google Drive. The design was reconstructed from the Mission 07
brief and the approved AERON palette. **This report does not claim archive
compliance.** When the archive arrives, the visual tokens and spacing in
`src/Aeron.Desktop/Themes/` are the files to reconcile against it.

### 6.4 Local reproduction of the evidence — NOT POSSIBLE IN THIS ENVIRONMENT

This session has no .NET SDK, no NuGet access, and no Windows, so the build, the test
run and the 35 renders cannot be reproduced locally. The authoritative path is the
Windows CI workflow, which is exactly where the evidence came from. The repository also
now carries two dependency-free static gates — `tools/verify-xaml-resources.py` and
`tools/check-csharp-balance.py` — that run on any platform and that did run here.

---

## 7. How the evidence is regenerated

```powershell
# The authoritative path: the Windows CI workflow.
git push origin arena/ec35d3ca-aeron-core
gh pr checks 13 --watch

# The two evidence gates, on any platform with Python 3.
python tools/verify-xaml-resources.py        # 16 files, 426 references
python tools/check-csharp-balance.py src tests # 147 files
python tools/summarize-screenshots.py --directory artifacts/screenshots --min-renders 35
python tools/verify-layout-report.py --report artifacts/mission08/layout-report.json --min-renders 35
```

Both evidence gates exit non-zero when the evidence is **absent**, not only when it is
bad. A milestone that produced no renders fails.

---

## 8. Merge status

| Item | Value |
|---|---|
| Pull request | [#13](https://github.com/studioavenox-ux/aeron-core/pull/13) |
| Base | `main` (`8cf08dc`, the Mission 07 baseline) |
| Implementation tip (verified) | `6222dcf` |
| Green CI on that tip | `47632867581` (pull request) and `47632863758` (push) |
| Green CI on the report tip | `47633232233` (pull request) — same 278 tests, same 35 clean renders |
| Merge method | `--merge`, one pull request, no rebase or squash |

The Mission 07 report was written in the same way: the pull request carries the
implementation, the evidence and the report together, and the green CI run is named
here so the evidence can be found without guessing.
