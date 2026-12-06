# AERON Mission 09 — Runtime Integration Report (partial, session 1)

Status: **PARTIAL.** Only Priority A (Exit) has code changes. Priorities B–F and the APEX
validation items are **not implemented in this session**. This report does not claim completion.

## Environment and constraints (this session)

- Branch: `arena/29834a85-aeron-core` (fixed for this session). The requested
  `arena/mission-09-runtime-integration` name cannot be used here; the current branch name is fixed.
- Base for this branch: `2459109` (docs: D2-10 S0.3). `origin/main` is `fda9abc`
  (Merge PR #13). Mission 08 is present on `origin/main`.
- No .NET SDK is installed in this sandbox, and the network allowlist does not permit the SDK installer.
  **The changes below were not compiled and the test suite was not run.**
- No Windows host is available. No tray, window-manager, DPI, D: drive, or APEX validation was performed.

## Priority A — Exit (code changed, UNVERIFIED by compiler and tests)

Root causes identified by inspection:

1. `AsyncRelayCommand.ExecuteAsync` catches all exceptions and only logs them. A failed Exit therefore
   produced no owner-visible feedback.
2. `MainWindowViewModel.RequestExitAsync` removed the tray icon **before** lifecycle stop, with no
   error handling and no timeout. If `StopAsync` threw or hung, the tray was gone, the window stayed,
   and the process remained alive with no path back.
3. `App.OnShutdownApplicationRequested` was an `async void` handler with no exception guard.

Changes:

- `src/Aeron.Desktop/ViewModels/MainWindowViewModel.cs`
  - `RequestExitAsync` now returns `Task<bool>`.
  - Lifecycle stop is bounded by `ExitStopTimeout` (15 s).
  - The tray is removed only after lifecycle reaches `Stopped`.
  - On failure or timeout: a redacted diagnostic is logged, `ExitErrorText` is set to a visible
    message, the window is restored, the exit flag is reset, and retry is allowed. Exit is never
    reported as successful.
  - Duplicate requests are still idempotent.
- `src/Aeron.Desktop/App.xaml.cs`
  - Teardown is wrapped. A fault logs a critical diagnostic and exits with code 1 instead of leaving an
    unobserved async-void exception.
- `tests/Aeron.Desktop.Tests/ExitShutdownTests.cs` (new)
  - Successful exit: tray removed, lifecycle `Stopped`, no minimize-to-tray, shutdown raised once.
  - Duplicate requests: teardown runs exactly once.
  - Failed stop: not reported as exited, tray kept, window restored, error text shown without the raw
    exception message.
  - Retry after failure succeeds.

Not yet covered: a real Windows process-exit integration test (process terminates after clean shutdown).

## Priority B — Maximize / full-screen — NOT IMPLEMENTED

## Priority C — D:\AERON data relocation and migration — NOT IMPLEMENTED

## Priority D — API & Providers, provider abstractions — NOT IMPLEMENTED

## Priority E — Agent Centre and registry — NOT IMPLEMENTED

## Priority F — Assistant Workspace integration — NOT IMPLEMENTED

## Blocked by Owner authorization

- Owner enrollment is required before agent registration and permission changes (per the mission).
- Credential vault is blocked by an unresolved security policy (decision register D2-05/D2-06). API
  credential persistence cannot be enabled until that is resolved.

## Blocked by unresolved security policy

- Credential persistence for providers (see above).
- Rollback resistance for the audit checkpoint (D2-07).

## Not verified

- Everything in this report: no build, no tests, no physical Windows or APEX run.
- Visual screenshots: not produced.
- Windows x64 Release artifact: not produced.

## Next steps

1. Run `dotnet build Aeron.sln -c Release` and `dotnet test` on a machine with the .NET 10 SDK, then fix any
   compile or analyzer issues in the Priority A changes (TreatWarningsAsErrors is enabled).
2. Validate Exit on Windows: tray icon removed, process exits, and a forced fault shows the error and keeps
   the window.
3. Plan Priorities B–F as separate, reviewable milestones.
