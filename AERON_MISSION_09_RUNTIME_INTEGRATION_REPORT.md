# AERON Mission 09 — Runtime Integration Report

Status: **Corrective task A0 (Priority A — explicit Exit) only.** Priorities B–F are **not started**
and are out of scope for this PR. Nothing in this report claims physical Windows or APEX verification.

## 1. Starting point and branch

- Correct starting mainline commit: **`fda9abc0aa15c4bc5d58b1bc8fecd1f847c7ae8d`** (`origin/main`,
  Merge PR #13). Mission 08 is included in this commit.
- The previous feature branch (`arena/29834a85-aeron-core`) was based on `2459109`, 79 commits behind
  `main`, and did not contain the Mission 07/08 `ShellViewModel` composition.
- **Branch decision.** The task asked for a new branch named `arena/mission-09-runtime-integration`.
  This session is fixed to its branch (`arena/29834a85-aeron-core`), and the session rules do not allow
  creating or pushing other branches. The corrective work is therefore on the existing branch, which is
  reconciled with `main` by a **merge of `origin/main` into the branch** (history is not rewritten, and
  no force-push is used). The resulting PR diff against `main` contains only the Exit correction.
- Do **not** merge into `main`. The PR is for Owner review.

## 2. Previous CI failure (run `47666300113`, commit `7fc1dee`)

Failed step: `Build solution (Release, warnings as errors)`. The build log could not be downloaded from
this sandbox (the log storage host is outside the allowed network), so the root causes below are taken
from the reported compiler diagnostics and verified against the source:

| Diagnostic | Cause | Correction |
| --- | --- | --- |
| CS0103 `Path` / `Directory` not found | `System.IO` not in scope in `ExitShutdownTests.cs`; implicit usings are not relied on | Explicit `using System.IO;` (and `System`, `System.Threading`, `System.Threading.Tasks`) |
| CS0246 `IOException` not found | Same missing `using System.IO;` | Same |
| CS0067 three unused events | `CountingTray` implemented `OpenRequested`, `MinimizeToTrayRequested`, `ExitRequested` without raising them | Replaced with the shared `RecordingSystemTrayService` test double, which raises all three; the tray-Exit path is now exercised by a test |

No warnings were suppressed (no `#pragma`, no `NoWarn`); `TreatWarningsAsErrors` is unchanged.

## 3. Root cause of the Exit defect (original Priority A analysis, still valid)

1. `AsyncRelayCommand` catches every exception and only logs it, so a failed Exit gave the owner no feedback.
2. The tray icon was removed **before** the lifecycle stopped, with no error handling. A failing or hanging
   stop left the window open, no tray icon, and a process with no visible path back.
3. The window-close path allowed the window to close as soon as an explicit exit had *started*, even if the
   stop had not completed. That could remove the only visible surface of a shutdown still in progress.

## 4. Timeout and single-operation design (corrected)

The previous version used `Task.WhenAny` with a 15 s timeout and then permitted a retry. A timed-out
`Task.WhenAny` does **not** cancel `StopAsync`, so a retry could overlap a stop still running.

`IAppLifecycle.StopAsync` accepts no `CancellationToken`, so **cancellation is not invented**. The design is:

- **One outstanding stop per attempt.** `RequestExitAsync` creates at most one `StopAsync` operation.
  A request made while a stop is outstanding (in flight, or finished but not yet applied) **joins** it:
  it reports "still in progress" and returns `false` immediately; it never starts another stop.
- **Timeout does not cancel.** When the wait exceeds `DefaultExitStopTimeout` (15 s; injectable for tests),
  the caller reports "Shutdown is still in progress. AERON has not exited yet…", keeps the tray icon, keeps
  the window visible, and attaches an observer to the operation.
- **Late completion is observed exactly once.**
  - Late success: lifecycle is `Stopped` → the exit completes once (tray removed, shutdown raised).
  - Late failure: the exception is logged (redacted via the logger) and a truthful status is shown.
  The outcome is applied once per operation (`_appliedStop` guard), so duplicate observers are harmless.
- **Retry only from a safe state.** Retry is permitted only when the failed stop left the lifecycle in
  `Running`. The real `AppLifecycleCoordinator` moves to `Stopping` before it can fail, and
  `Stopping → Stopping` is illegal, so in production a stop that has begun **cannot be retried**; the
  window stays open and says so ("restart AERON to complete shutdown"). This is a limitation of the current
  lifecycle contract and is documented here, not worked around.
- **Window cannot vanish mid-exit.** `HandleWindowClosing` returns `KeepRunning` while an exit has started and
  not completed; `MainWindow.OnClosing` cancels the close for `KeepRunning` and for `MinimizeToTray`, and
  allows the close only when `IsExitCompleted` is true.
- **Tray removal** happens only after `Stopped`. A failed or timed-out exit never removes the tray icon.
- Public surface: `RequestExitAsync` returns `Task<bool>` (true only when this call observed a completed
  shutdown); `IsExplicitExitInProgress`, `IsExitCompleted`, and `ExitStatusText` report the truth.

## 5. Teardown sequence (verified by code inspection)

Explicit exit, in order:

1. `RequestExitAsync` (Exit button, tray Exit, or close with CloseToTray off) sets the exit state under a lock.
2. `IAppLifecycle.StopAsync` runs once → `Stopping` → shutdown hooks → `Stopped` (journal written).
3. On success: tray icon removed → `ShutdownApplicationRequested` raised.
4. `App.OnShutdownApplicationRequested` closes the main window. `MainWindow.OnClosing` now sees
   `IsExitCompleted` and allows the close.
5. `App.TeardownAsync`: disposes `MainWindowViewModel`, `ShellViewModel`, `SecurityViewModel`, the tray
   (idempotent), the single-instance handle; then **skips `StopAsync` because the lifecycle is already
   `Stopped`** (previously a second, no-op stop was issued); then `_host.DisposeAsync()`.
6. `Shutdown(0)` is dispatched; WPF exits.

Known remaining double call: `AppLifecycleCoordinator.DisposeAsync` calls `StopAsync`, which returns
immediately when already `Stopped`. It is a no-op and was left unchanged to keep the coordinator untouched.

The Mission 07/08 `ShellViewModel` composition and `MainWindow` shell wiring are preserved; the exit
path still routes through `MainWindowViewModel.RequestExitAsync` (ShellViewModel's `RequestClose` and
`ExitApplicationCommand` both call it).

## 6. Files changed (this PR, relative to `origin/main`)

- `src/Aeron.Desktop/ViewModels/MainWindowViewModel.cs` — single-operation exit, timeout observation,
  retry gating, `KeepRunning` close decision, `IsExitCompleted`, `ExitStatusText`, optional timeout parameter.
- `src/Aeron.Desktop/MainWindow.xaml.cs` — `OnClosing` gated on `HandleWindowClosing` and `IsExitCompleted`.
- `src/Aeron.Desktop/App.xaml.cs` — guarded async-void teardown; no second lifecycle stop after a completed exit.
- `tests/Aeron.Desktop.Tests/ExitShutdownTests.cs` — rewritten regression suite (see §7).
- `AERON_MISSION_09_RUNTIME_INTEGRATION_REPORT.md` — this report.

## 7. Tests added (Priority A)

`ExitShutdownTests` (9 required scenarios plus tray and close-path cases):

1. Successful exit — tray removed, lifecycle `Stopped`, shutdown raised once, `CloseToTray` enabled.
2. Duplicate requests — second/third requests return `false` without a second stop; `MaxConcurrentStopCalls == 1`.
3. StopAsync throwing while `Running` — not reported as exited; tray kept; window kept; raw exception text not shown.
4. StopAsync throwing leaving `Stopping` — retry blocked, no second stop, window kept (`KeepRunning`).
5. StopAsync timing out — reports "still in progress", tray kept, no exit claimed, duplicate joins without a new stop.
6. Timed-out stop completing later — exit completes exactly once after the late success.
7. Timed-out stop failing later — truthful status, no shutdown, no blind retry.
8. Retry after a genuinely recoverable failure (`Running`) — second attempt succeeds, tray removed once.
9. Exit with CloseToTray enabled — no minimize to tray; close authorized only after completion.
Additional: tray Exit uses the same path and tray minimize never exits; window close during an in-flight exit is kept open.

Existing `DesktopTests` exit and close assertions are unchanged and must still pass.

## 8. Test and build results

- **Local (this sandbox):** no .NET SDK is installed and the network allowlist blocks the SDK installer, so
  `dotnet build` and `dotnet test` were **not run locally**.
- Local static checks that do run here, both passing:
  - `python3 tools/check-csharp-balance.py src tests` → passed (148 files).
  - `python3 tools/verify-xaml-resources.py` → passed (16 files, 426 references).
- Repository hygiene (`scripts/verify-repo-hygiene.ps1`) requires PowerShell, which is not installed here;
  reviewed manually: no secret-shaped strings, no `#pragma warning disable`, no tracked forbidden binaries.
- **Authoritative:** GitHub Windows CI (`AERON Windows CI`, `ci-windows.yml`), which runs the Release build
  with `-warnaserror`, all five test assemblies, the architecture tests, the XAML and C# structure checks, and
  the win-x64 publish.

**CI results:** see §9.

## 9. Actual Windows CI run

- Workflow: `AERON Windows CI` (`ci-windows.yml`), job `Build, Test & Publish (Windows x64 · .NET 10 LTS)`.
- Verified green run for code commit **`421cbf98a9282f10cdd9fc16633d82db2837dd88`**: run **`47676883471`**,
  conclusion `success`. Previous failing run `47666300113` was on `7fc1dee`.
- Steps verified `success`: SDK verification; repository hygiene scan; XAML design-system validation;
  C# structure check; APEX helper self-test; PowerShell parse; T9 script contract tests; restore;
  **Build solution (Release, warnings as errors)**; **Execute automated test suites (all five test
  assemblies, Part A CI gate)**; test summary; win-x64 publish; published-executable verification;
  Mission 08 screen-render and layout-audit steps.
- **Exact test counts: not retrieved.** The job log and test-result artifact live on a storage host that
  is blocked from this sandbox. The gate passed, which `dotnet test` only does when all tests pass. The
  pass count should be read from the run's job summary.
- The win-x64 executable (`aeron-desktop-win-x64`) was produced by the pipeline from this green build. It is
  a CI artifact only. No physical Windows or APEX verification was done.

## 10. Not verified / remaining physical Windows verification

- **Verified by CI only:** Release build with warnings-as-errors and the test gate on `421cbf9`
  (§9). Exact test counts were not retrieved.
- **Not verified:** actual process termination. No integration test proves the process exits; the tests are
  unit tests with a lifecycle double. The mission's "process exits after clean shutdown" requirement remains open.
- **Not verified:** tray icon removal on real Windows, the real window close behaviour, and the 15-second
  timeout under real lifecycle hooks.
- **Not verified:** APEX hardware behaviour and any physical installation.
- **Artifact:** the pipeline's win-x64 build artifact exists because this CI run was green. It was not
  published manually and has not been installed or run on APEX.

## 11. Blocked and out of scope

- Priorities B (maximize / full-screen), C (D:\AERON migration), D (providers), E (agents), F (assistant
  integration): **not started** by instruction.
- Owner enrollment and the credential-vault policy (decision register D2-05/D2-06) still block provider
  credentials and agent registration.
- A cancellable lifecycle stop, and a recoverable post-`Stopping` state, would be needed before a stuck
  shutdown can be retried safely. That is an `IAppLifecycle` contract change and is deliberately not made here.
