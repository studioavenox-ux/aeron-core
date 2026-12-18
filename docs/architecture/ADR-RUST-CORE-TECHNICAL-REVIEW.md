# ADR-RUST-CORE-TECHNICAL-REVIEW — Independent Engineering Review

> Copyright (c) 2026 Avenox Studio. All Rights Reserved.

- **Identifier:** `ADR-RUST-CORE-TECHNICAL-REVIEW`
- **Review date:** 2026-12-07
- **Reviewed proposal:** `docs/architecture/ADR-RUST-CORE-HYBRID.md`
- **Repository:** `studioavenox-ux/aeron-core`
- **Branch:** `arena/38741e26-aeron-core`
- **Review type:** Independent architecture and interoperability review; documentation only
- **Verdict:** **APPROVED WITH REQUIRED CORRECTIONS**
- **Implementation authority:** **None.** This review does not authorize Rust code, crates, projects, workflows, dependencies, security changes, or production integration.

---

## 1. Executive summary

The proposed division of responsibility is technically sound as a target architecture:

- C# / WPF should remain the native Windows interface.
- C# / .NET 10 should remain responsible for Windows integration and desktop lifecycle.
- Rust is a reasonable target for new Core-domain computation, future agent coordination, and measured performance-critical modules.
- Python should remain a development and verification utility language.
- Existing M2 security should remain in C# and remain the authority boundary.

The proposed C-ABI DLL boundary is also a reasonable primary integration model for a trusted, first-party in-process Rust component. However, the ADR is **not ready for Phase 1 implementation**. It is ready for Phase 1 design only after the required corrections in this review are incorporated into a separately authorized documentation update.

No `BLOCKER` prevents architecture design from proceeding. Eleven `HIGH` findings must be corrected before implementation begins. The most consequential are:

1. An in-process Rust DLL is not an OS security boundary and must be treated as trusted code.
2. `catch_unwind` only contains unwinding panics; the Rust panic strategy must be frozen.
3. `AppContext.BaseDirectory` alone is not a secure native-loading contract.
4. Raw pointer/length inputs and native resource tables require explicit validation and bounds.
5. Opaque handle encoding, ownership, generation, and destruction rules are incomplete.
6. The ABI handshake and required-export preflight are not concrete enough to implement safely.
7. The managed asynchronous bridge and deterministic shutdown are not yet defined.
8. Existing CI cannot build, test, or package Rust and contains exact-count gates that would reject the proposed new project/test assembly.
9. MSVC CRT and native dependency packaging are undecided.
10. Secret-safe diagnostics need structural enforcement, not only downstream C# redaction.
11. `BLUEPRINT.md` still describes C# Core responsibilities and must be reconciled with the Rust target before implementation.

The proposed first migration, `OsBaselineEvaluator.EvaluateHost`, is low-risk as an interoperability exercise but is **not justified as a production engine migration** because it runs rarely, has no performance relevance, and partially splits a Windows-integration responsibility away from C#.

**Phase 1 design:** ready with required corrections.

**Phase 1 implementation:** not technically ready.

**Rust integration implemented:** no.

---

## 2. Review methodology

### 2.1 Repository evidence inspected

The review compared the ADR against the actual repository, including:

- `docs/architecture/BLUEPRINT.md`
- `docs/governance/ADR-TECH-001-DOTNET10-WPF.md`
- `docs/governance/CONSTRAINTS.md`
- `docs/governance/ADR-AUTH-001.md`, `ADR-AUTH-002.md`, and `ADR-AUTH-003.md`
- `docs/specifications/M2/M2-DECISION-REGISTER.md`
- `docs/specifications/M2/M2-IMPLEMENTED-ARCHITECTURE.md`
- `src/Aeron.Core/FoundationHost.cs`
- `src/Aeron.Core/SecurityComposition.cs`
- `src/Aeron.Core/AppLifecycleCoordinator.cs`
- `src/Aeron.Core/CoreEventBus.cs`
- `src/Aeron.Infrastructure/SystemServices.cs`
- `src/Aeron.Infrastructure/DpapiDataProtector.cs`
- `src/Aeron.Desktop/App.xaml.cs`
- current `.csproj` files, `Directory.Build.props`, and `global.json`
- `tests/Aeron.Architecture.Tests/ArchitectureTests.cs`
- `.github/workflows/ci-windows.yml`

The review also searched the repository for Rust manifests, Rust source, toolchain files, native DLL build steps, and existing `SafeHandle`/`NativeLibrary` usage.

### 2.2 Authoritative documentation used

Claims about Rust and .NET interoperability behavior were checked against official Rust and Microsoft documentation. References are listed in §15 and cited throughout.

Important sources include:

- Rust Nomicon guidance that foreign-function declarations cannot be checked by the compiler and raw pointers are outside Rust's safe memory model [RUST-NOMICON].
- Rust documentation that `catch_unwind` catches only unwinding panics, not aborts, and that a custom panic hook runs before the panic is caught [RUST-CATCH-UNWIND] [RUST-PANIC-HOOK].
- Cargo documentation that `panic = "abort"` terminates the process and that debug/release profiles differ in assertions and overflow checks [CARGO-PROFILES].
- Rust Reference rules for `#[repr(C)]`, unmangled exports, and unsafe attributes [RUST-LAYOUT] [RUST-ABI] [RUST-UNSAFE-ATTRS].
- Microsoft guidance to use `LibraryImport` where possible, match native signatures exactly, prefer blittable structs, and use `SafeHandle` for unmanaged-resource lifetime [MS-PINVOKE-SOURCE] [MS-INTEROP-BEST-PRACTICES].
- Microsoft documentation for `SafeHandle.DangerousAddRef`, `SafeHandle.ReleaseHandle`, native-library resolvers, and export lookup [MS-SAFEHANDLE] [MS-DANGEROUS-ADDREF] [MS-RELEASE-HANDLE] [MS-DLLIMPORT-RESOLVER] [MS-TRY-GET-EXPORT].
- Microsoft documentation for .NET native-library loading and Windows DLL search order [MS-UNMANAGED-LOADING] [MS-DLL-SEARCH].
- Microsoft's x64 calling-convention documentation and Rust's Windows MSVC target documentation [MS-X64-ABI] [RUST-WINDOWS-MSVC].

### 2.3 Limitations

- No local `dotnet`, `rustc`, `cargo`, or `pwsh` executable was available in the review environment.
- No Rust code exists to compile or test.
- No native DLL, ABI header, managed interop project, or Rust CI job exists.
- The review therefore assesses architecture readiness and contract design, not runtime behavior.
- Existing C# structural and XAML validators were run; they do not validate Rust or FFI behavior.

### 2.4 Severity definitions

| Severity | Meaning |
|---|---|
| `BLOCKER` | Architecture cannot proceed to Phase 1 design until resolved |
| `HIGH` | Must be corrected before Phase 1 implementation; otherwise creates likely build, safety, security, or operational failure |
| `MEDIUM` | Must be resolved during detailed design or before the affected phase exit gate |
| `LOW` | Clarity, consistency, or maintainability issue |
| `INFORMATIONAL` | Observation or confirmed strength; no corrective action required |

---

## 3. Current repository baseline

| Area | Verified current state | Review implication |
|---|---|---|
| Rust implementation | No `.rs`, `Cargo.toml`, `Cargo.lock`, or `rust-toolchain*` files | All Rust/FFI behavior is proposed, not implemented |
| Managed projects | Five source projects and five test projects | Adding `Aeron.Core.Interop` changes enforced counts |
| Architecture tests | Exact source-project list and exact dependency graph | New interop project requires an explicit reviewed test update |
| CI test gate | Requires exactly five TRX test assemblies | A sixth FFI test assembly fails the current gate |
| CI publish | `dotnet publish ... -r win-x64 --self-contained false`; no Rust build or DLL copy | Native artifact would not be produced or packaged |
| .NET interop precedent | `DpapiDataProtector` uses `LibraryImport` with `AllowUnsafeBlocks=true` | Source-generated P/Invoke is already used successfully in the managed codebase |
| Security isolation | `Aeron.Security` has no packages, no WPF, no network, and no `DllImport`/`LibraryImport` | This isolation must remain intact |
| Security composition | `SecurityComposition.CreateKernel` wires unapproved Owner-factor and vault policies | Owner authentication and vault storage remain fail-closed |
| Lifecycle | `AppLifecycleCoordinator` has root cancellation, LIFO shutdown hooks, and a five-second hook timeout | Native shutdown must integrate with this lifecycle rather than rely on finalizers |
| OS baseline | Windows 11 25H2 Build 26200+ x64 | Rust MSVC x64 target is compatible, but packaging must be proven on clean Windows |
| Remote inference | C-03/C-04/C-05/C-06 remain binding | Rust must not introduce local inference, paid fallback, or OmniRoute mutation |

---

## 4. Responsibility assessment

### 4.1 Components that should remain in C#

| Component | Recommendation | Reason |
|---|---|---|
| WPF shell, views, view models, tray, dialogs | **Remain C# / WPF** | Native Windows UI, accessibility, dispatcher affinity, and existing investment |
| Desktop lifecycle and shutdown coordination | **Remain C# / .NET 10** | Owns WPF dispatcher, startup/teardown ordering, single instance, and host lifetime |
| Windows OS queries and baseline detection | **Remain C# / .NET 10** | Direct platform integration belongs in the managed Windows layer |
| DPAPI, ACLs, named pipes, tray Win32 calls | **Remain C# / .NET 10** | Existing Windows integration is working and testable; Rust would add boundary cost without clear benefit |
| M2 identity, policy, approvals, audit, preemption, vault policy | **Remain C# until separately approved** | Authority boundary is implemented and fail-closed; migration has unresolved D2 dependencies |
| Remote inference gateway and secret handling | **Remain C# host boundary unless separately decided** | Preserves OmniRoute restrictions, G1/G2 guards, and secret containment |
| SQLite and production-disabled memory prototype | **Remain unchanged** | D2-11 and memory-safety work are unresolved; no migration is justified |
| `CoreEventBus` | **Remain C# for now** | Managed delegates, subscription identity, and exception isolation add callback/ABI complexity |
| Python/PowerShell verification utilities | **Remain tooling only** | No product-runtime role |

### 4.2 Components appropriate for Rust

Rust is appropriate when a component is:

- platform-neutral Core-domain logic;
- CPU-, memory-, latency-, or concurrency-sensitive with measured benefit;
- long-lived and benefits from Rust's ownership/concurrency model;
- expressible through a narrow data-oriented ABI;
- testable against a C# reference or property specification;
- not dependent on unresolved Owner/security decisions.

Good future candidates include deterministic prioritization or scheduling calculations after their U-3/U-4 policies are approved, bounded message routing, and runtime primitives with measured value. These are candidates, not migration commitments.

### 4.3 Assessment

The high-level split is sound. The ADR should not be interpreted as a wholesale C# replacement. The review recommends preserving the managed Windows and security layers and allowing Rust to grow only where its responsibilities are clear and evidence-based.

---

## 5. Findings register

No `BLOCKER` findings were identified for Phase 1 design. The following findings apply to implementation readiness.

| ID | Severity | Finding |
|---|---|---|
| `R-01` | `HIGH` | In-process Rust is not an OS security boundary |
| `R-02` | `HIGH` | Panic containment depends on an unfrozen panic strategy |
| `R-03` | `HIGH` | Native loading and trust verification are underspecified |
| `R-04` | `HIGH` | Pointer/length validation and native resource limits are missing |
| `R-05` | `HIGH` | Opaque handle encoding and ownership graph are incomplete |
| `R-06` | `HIGH` | ABI handshake, export preflight, and layout contract are not frozen |
| `R-07` | `HIGH` | Managed async bridge and deterministic shutdown are not concrete |
| `R-08` | `HIGH` | Existing CI cannot build, test, or package Rust |
| `R-09` | `HIGH` | MSVC CRT and native dependency packaging are undecided |
| `R-10` | `HIGH` | Secret-safe diagnostics lack structural end-to-end enforcement |
| `R-11` | `HIGH` | Authoritative documentation conflicts with the Rust Core target |
| `R-12` | `MEDIUM` | `LibraryImport` calling-convention guidance is inaccurate |
| `R-13` | `MEDIUM` | Rust edition and export-attribute syntax are not pinned |
| `R-14` | `MEDIUM` | Error/result handle lifetime and concurrency semantics are incomplete |
| `R-15` | `MEDIUM` | The panic hook is process-global and needs an ownership/test policy |
| `R-16` | `MEDIUM` | Debug/release behavior and overflow checks need an explicit matrix |
| `R-17` | `MEDIUM` | `EvaluateHost` is not justified as a production migration |
| `R-18` | `MEDIUM` | The first-migration adapter must preserve managed layering |
| `R-19` | `MEDIUM` | Supply-chain and reproducibility controls need concrete tooling |
| `R-20` | `MEDIUM` | Managed unhandled-exception handling does not cover native crashes |
| `R-21` | `MEDIUM` | Benchmark and acceptance budgets remain unset |
| `R-22` | `LOW` | Native DLL naming is inconsistent |
| `R-23` | `LOW` | ABI version return type can be simplified |
| `R-24` | `LOW` | Diagnostic drain API is not listed in the initial ABI surface |
| `R-25` | `INFORMATIONAL` | The responsibility division is technically sound |
| `R-26` | `INFORMATIONAL` | Existing M2 security isolation is preserved by the proposal |
| `R-27` | `INFORMATIONAL` | No Rust implementation or integration currently exists |
| `R-28` | `INFORMATIONAL` | Existing DPAPI `LibraryImport` usage is a useful managed precedent |
| `R-29` | `INFORMATIONAL` | Remote-only inference and OmniRoute restrictions remain intact |

---

## 6. High-priority findings

### R-01 — HIGH — In-process Rust is not an OS security boundary

**Issue:** The ADR correctly keeps M2 authority in C#, but it does not explicitly state that a Rust DLL loaded into the desktop process shares the same address space and Windows identity as the C# security kernel.

**Technical reason:** Rust's safe-code guarantees do not make the FFI crate or process memory incorruptible. The Nomicon states that raw pointers fall outside Rust's safe memory model and that the compiler cannot validate foreign-function declarations [RUST-NOMICON]. A native memory-safety defect can affect managed state; a fatal native fault can terminate the whole desktop process.

**Consequence:** Treating the DLL as a sandbox would overstate the security boundary. Untrusted agents, plugins, model-generated code, or third-party Rust modules must not be loaded into this process under the assumption that C# M2 will contain them.

**Proposed correction:** Declare the Phase 1–4 Rust DLL to be trusted, first-party, signed/provenanced code. Prohibit untrusted native plugins and agent code in-process. Require a separate process, restricted token, AppContainer, or equivalent OS boundary for untrusted or potentially hostile agent execution. Add this trust statement to the threat model and Phase 1 acceptance criteria.

### R-02 — HIGH — Panic containment depends on an unfrozen panic strategy

**Issue:** The ADR requires `catch_unwind` but only says `panic = "abort"` is "not recommended." It does not require `panic = "unwind"` for the shipped `cdylib`.

**Technical reason:** `catch_unwind` catches only unwinding panics. Cargo documents that `panic = "abort"` terminates the process [CARGO-PROFILES]. Rust's `catch_unwind` documentation also states that an `extern "C"` function aborts if a panic reaches the boundary and that not all panics are catchable [RUST-CATCH-UNWIND].

**Consequence:** A Release profile or environment override using abort would invalidate the containment design and kill the desktop process. Tests could pass in a debug/unwind harness while production aborts.

**Proposed correction:** Pin `panic = "unwind"` for the FFI library's development and Release profiles, prohibit abort overrides in release CI, wrap every export in a containment boundary, and test the actual Release DLL. Document that aborts, stack overflows, access violations, and double panics remain process-fatal and require crash recovery.

### R-03 — HIGH — Native loading and trust verification are underspecified

**Issue:** The ADR says the loader resolves the DLL from `AppContext.BaseDirectory` and avoids PATH, but it does not define an explicit load/verify sequence.

**Technical reason:** .NET native loading involves the assembly load context, `DllImportResolver`, default probing, and OS loading [MS-UNMANAGED-LOADING]. Windows can use the loaded-module list and searches dependent DLLs by module name even when the top-level DLL was loaded by full path [MS-DLL-SEARCH]. .NET 10 also changes native search behavior for single-file apps [MS-NET10-NATIVE-SEARCH].

**Consequence:** A wrong-architecture DLL, stale loaded module, missing dependent runtime, or replaced app-local binary could be loaded or cause late failure. `AppContext.BaseDirectory` is a location, not a trust decision.

**Proposed correction:** Specify a managed loader that constructs the full expected path, calls `NativeLibrary.Load` on that path, registers a per-assembly `DllImportResolver`, verifies every required export with `NativeLibrary.TryGetExport`, checks architecture and ABI/API versions, and records the loaded path/hash. Define app-directory ACL and Authenticode/hash verification policy. Test missing, corrupt, wrong-architecture, and substituted DLLs.

### R-04 — HIGH — Pointer/length validation and native resource limits are missing

**Issue:** The ABI uses raw pointer-plus-length slices and native handle tables, but the ADR does not define maximum lengths, null rules, overflow checks, handle counts, operation counts, queue bounds, diagnostic bounds, or backpressure.

**Technical reason:** Native code must treat every pointer and length as untrusted input. The Rust compiler cannot prove that a foreign pointer is valid [RUST-NOMICON]. A `u64` length can exceed addressable managed memory or native allocation limits if not checked before conversion or allocation.

**Consequence:** Undefined behavior, memory exhaustion, denial of service, or process crash from malformed or stale managed calls.

**Proposed correction:** Add a normative limits table: maximum input/output bytes, maximum UTF-8 length, maximum live engines/operations/results/errors, maximum queued operations, maximum diagnostic records, and shutdown deadlines. Require native-side checks for null/non-null pointers, length overflow, maximum allocation, and invalid handles before dereference or allocation. Add fuzz and resource-exhaustion tests.

### R-05 — HIGH — Opaque handle encoding and ownership graph are incomplete

**Issue:** `AeronHandle` is a single `uint64_t` described as "generation-checked," but the ADR does not define how index and generation are encoded, how generation exhaustion is handled, or the exact ownership relationships among engine, operation, result, and error handles.

**Technical reason:** A stale handle is safe only if reuse cannot make it refer to a different object. `SafeHandle` manages a managed wrapper's lifetime, but the native contract must still define destruction, idempotency, ordering, and thread safety. Microsoft documents that `ReleaseHandle` is called once for a valid handle and must not throw [MS-RELEASE-HANDLE].

**Consequence:** Stale-handle reuse, use-after-free, double destruction, leaks, or finalizer races.

**Proposed correction:** Freeze one handle scheme: either a monotonic never-reused-until-exhaustion ID or an explicit index/generation bit layout with wrap policy. Publish an ownership table and destroy-order rules. Require idempotent native destroy behavior, thread-safe destruction, `SafeHandle` ownership for every native handle, `DangerousAddRef`/`DangerousRelease` only where manual lifetime extension is necessary, and deterministic disposal before process exit.

### R-06 — HIGH — ABI handshake, export preflight, and layout contract are not frozen

**Issue:** The ADR provides illustrative C types but defers exact signatures and numeric values. It does not require a no-fail handshake, preflight of all required exports, or a single authoritative C header/C# layout specification.

**Technical reason:** `LibraryImport` requires exact managed/native signatures and supports only a subset of `DllImport` behavior [MS-PINVOKE-SOURCE]. Microsoft provides `NativeLibrary.TryGetExport` specifically to test symbol presence [MS-TRY-GET-EXPORT]. Rust `repr(C)` defines layout rules, but compile-time assertions and cross-language tests are still required [RUST-LAYOUT].

**Consequence:** Late `EntryPointNotFoundException`, silent layout mismatch, partial initialization, or incompatible DLL/adapter pairing.

**Proposed correction:** Make a versioned C header and matching C# struct definitions the authoritative ABI. Use scalar version functions or fully tested struct returns. Require handshake functions to be no-allocation/no-panic, preflight all required exports, assert size/alignment/offset/padding on both sides, and define exact error-handle ownership for every status. Add C/C#/Rust ABI conformance tests to CI.

### R-07 — HIGH — Managed async bridge and deterministic shutdown are not concrete

**Issue:** The ADR proposes operation handles with poll/wait/cancel and no callbacks, but does not choose the managed scheduling mechanism or define how native shutdown fits the existing lifecycle.

**Technical reason:** Blocking .NET thread-pool threads per native operation can cause starvation. The existing `AppLifecycleCoordinator` already has root cancellation, LIFO shutdown hooks, and a five-second per-hook timeout. Finalization is nondeterministic; Microsoft recommends deterministic `Dispose` for unmanaged resources [MS-UNMANAGED-CLEANUP].

**Consequence:** UI hangs, thread-pool exhaustion, operations continuing after Owner stop, logger disposal before native diagnostics drain, or use of a finalized handle.

**Proposed correction:** Select a bounded managed scheduler or Windows event-handle wait bridge; prohibit unbounded `Task.Run` blocking. Register native shutdown as an explicit lifecycle hook before logger/security teardown. Define cancellation precedence, grace period, unresolved-operation failure, handle destruction, and idempotent disposal. Treat finalizers only as a backstop.

### R-08 — HIGH — Existing CI cannot build, test, or package Rust

**Issue:** The current workflow installs only .NET, runs managed tests, and publishes the desktop without a Rust build. The architecture test expects exactly five source projects, and the CI test gate expects exactly five TRX assemblies.

**Technical reason:** A new `Aeron.Core.Interop` source project changes the enforced source-project set. A new FFI test project changes the five-assembly CI expectation. The publish output will not contain a Rust DLL unless a build/copy step is added.

**Consequence:** The first authorized integration PR would fail existing gates or, if gates are bypassed, produce an unverified native artifact.

**Proposed correction:** Define the minimum CI change set: pinned Rust toolchain and MSVC target; `cargo fmt --check`, Clippy, tests, and Release build; ABI/export checks; native integration tests; explicit update to expected project/test counts; DLL copy into test and publish outputs; hash/dependency manifest; and a clean Windows load smoke test. Preserve all existing security, render, hygiene, and T9 gates.

### R-09 — HIGH — MSVC CRT and native dependency packaging are undecided

**Issue:** The ADR selects `x86_64-pc-windows-msvc` but does not choose static versus dynamic CRT linkage or define packaging for VC runtime and other dependent DLLs.

**Technical reason:** Rust documents that CRT linkage is controlled by `crt-static`, is typically dynamic by default, and should be verified in the produced binary [RUST-LINKAGE]. Windows searches dependent DLLs by module name [MS-DLL-SEARCH].

**Consequence:** The DLL may build successfully but fail to load on a clean Windows 11 machine due to missing `vcruntime`/`msvcp` or another native dependency.

**Proposed correction:** Choose and record `+crt-static` or an app-local dynamic CRT policy. Inspect imports with `dumpbin`/equivalent, package every dependent DLL, run a clean-VM smoke test, and include the dependency set in the SBOM and release manifest.

### R-10 — HIGH — Secret-safe diagnostics lack structural end-to-end enforcement

**Issue:** The ADR requires redaction and C# log forwarding, but Rust error objects, panic hooks, diagnostic queues, native stderr, and crash output are not governed by a single structural no-secret contract.

**Technical reason:** Downstream C# redaction cannot protect data already written to native stderr, a crash dump, or an unmanaged buffer. Rust's default panic hook prints panic payload and source information to stderr [RUST-PANIC-HOOK]. C-12 and D2-10 require zero secret exposure.

**Consequence:** Secrets or private paths could leak through native diagnostics even if the managed logger is redacted.

**Proposed correction:** Prohibit secrets and raw private paths in all FFI inputs, error objects, and diagnostic records during Phases 1–4. Use fixed event codes and bounded redacted fields. Install a non-default panic hook that emits no payload. Disable native stderr and crash dumps by default. Define bounded diagnostic drain/drop behavior and add leak tests for logs, errors, panic output, and buffers.

### R-11 — HIGH — Authoritative documentation conflicts with the Rust Core target

**Issue:** `BLUEPRINT.md` and `ADR-TECH-001` still describe `Aeron.Core` and future Core modules as C#. The new ADR says Rust is the Core-engine target but does not explicitly supersede those language-placement statements.

**Technical reason:** `BLUEPRINT.md` is marked confirmed and is enforced as a required governance artifact. The new ADR says it extends the existing stack without rewriting the blueprint. Implementers would therefore have two authoritative-seeming records.

**Consequence:** Ambiguous implementation authority, review disputes, and accidental violation of the confirmed C#/.NET/WPF baseline.

**Proposed correction:** In a separately authorized documentation change, state the precise supersession scope: WPF, .NET 10, Windows integration, lifecycle, and M2 security remain C#; future eligible Core-engine responsibilities default to Rust. Preserve historical records and do not silently reinterpret them.

---

## 7. Detailed FFI assessment

### 7.1 C ABI compatibility

**Assessment:** Conditionally sound.

- `cdylib` is the correct Cargo output for a DLL loaded from another language [CARGO-TARGETS] [RUST-LINKAGE].
- `extern "C"` on `x86_64-pc-windows-msvc` maps to Microsoft's x64 convention [RUST-WINDOWS-MSVC] [MS-X64-ABI].
- `#[repr(C)]` is appropriate for crossing structs, but it does not replace compile-time layout assertions or C# layout tests [RUST-LAYOUT].
- Rust-specific types must not cross the boundary; the ADR correctly prohibits them.

**Required corrections:** Freeze the C header, exact signatures, export names, layout assertions, and Rust edition/export syntax. See `R-06`, `R-13`, and `R-23`.

### 7.2 C# `LibraryImport` compatibility

**Assessment:** Appropriate for .NET 10, with one factual correction.

Microsoft recommends `LibraryImport` for .NET 7+ when possible and requires static partial methods and exact native signatures [MS-PINVOKE-SOURCE]. The repository already uses it for DPAPI.

The ADR's statement that `LibraryImport` partial classes should have an "explicit C calling convention" is inaccurate: `LibraryImportAttribute` has no `CallingConvention` property. Calling convention is expressed through `UnmanagedCallConvAttribute` or the platform default [MS-PINVOKE-SOURCE]. On Windows x64 the conventions are unified, but the design must say so precisely.

**Required correction:** Use exact signatures, `AllowUnsafeBlocks=true` only in the interop project, and either the default x64 convention or an explicit `UnmanagedCallConv` declaration. See `R-12`.

### 7.3 Memory ownership and lifetime

**Assessment:** The chosen model is good: caller-owned pinned input, Rust-owned result handles, and two-call size/copy output. It avoids cross-allocator free mistakes.

**Missing requirements:**

- native-side pointer/length validation;
- maximum sizes and allocation limits;
- result immutability after terminal state;
- exact ownership of error handles;
- explicit destroy functions and ordering;
- no retained input pointers;
- deterministic managed disposal.

See `R-04`, `R-05`, and `R-14`.

### 7.4 Buffer management

**Assessment:** Two-call size/copy is appropriate for variable-length output and avoids exposing Rust allocations.

**Required corrections:**

- define null-pointer rules for zero-length slices;
- reject lengths above managed and native limits before conversion;
- define behavior if result size changes between calls;
- use bounded buffers and `BufferTooSmall`;
- test embedded NUL, invalid UTF-8, empty, oversized, and concurrent result reads;
- never place secrets in FFI buffers during early phases.

### 7.5 Opaque handles and `SafeHandle`

**Assessment:** Numeric opaque handles and `SafeHandle` are the correct direction. Microsoft recommends `SafeHandle` for unmanaged-resource lifetime [MS-INTEROP-BEST-PRACTICES].

**Required corrections:**

- exact index/generation encoding and wrap policy;
- bounded handle table;
- ownership graph among engine, operation, result, and error handles;
- idempotent native destroy;
- `SafeHandle.ReleaseHandle` must not throw [MS-RELEASE-HANDLE];
- use `DangerousAddRef`/`DangerousRelease` only when manually extending lifetime [MS-DANGEROUS-ADDREF];
- deterministic host-owned disposal before logger shutdown.

### 7.6 Error propagation

**Assessment:** Stable status codes and per-operation error objects are preferable to global last-error state.

**Required corrections:**

- exact numeric values and managed mapping;
- exact rule for when `error_handle` is nonzero;
- error-handle destroy function and lifetime;
- unknown codes deny;
- no secrets, paths, panic payloads, or provider responses in errors;
- no automatic retry after an operation that might have produced an effect;
- wait timeout must not be confused with operation cancellation.

### 7.7 Panic containment

**Assessment:** Correct intent, incomplete contract.

**Required corrections:**

- require `panic = "unwind"` for shipped profiles;
- wrap every export before returning across the C ABI;
- poison affected operation/engine state;
- suppress default panic payload output;
- define process-global hook ownership;
- test Release, not only debug/test profile;
- document non-catchable fatal failures.

See `R-02` and `R-15`.

### 7.8 Thread safety

**Assessment:** The ADR's rules are directionally correct: no `static mut`, no locks across FFI/await, bounded workers, and concurrent engine calls.

**Required corrections:**

- state which handles are `Send`/`Sync` and which are thread-affine;
- define lock ordering and poison behavior;
- define operation-result consumer rules;
- add bounded queues and backpressure;
- test concurrent create/destroy, cancellation, and shutdown.

### 7.9 Asynchronous execution and cancellation

**Assessment:** Operation handles with start/poll/wait/cancel and no callbacks are a reasonable first ABI.

**Required corrections:**

- choose the managed scheduler/event-wait mechanism;
- avoid blocking thread-pool threads per operation;
- define queued-versus-running cancellation;
- define completion/cancellation race precedence;
- make terminal states immutable;
- do not infer cancellation from a wait timeout;
- propagate Owner preemption and policy-version invalidation;
- integrate bounded shutdown with `AppLifecycleCoordinator`.

See `R-07`.

### 7.10 DLL loading and deployment

**Assessment:** App-local deployment is correct; the loading contract is not yet secure or complete.

**Required corrections:** full-path load, per-assembly resolver, required-export preflight, architecture/version/hash checks, app-directory ACL policy, dependent-DLL strategy, and clean-machine testing. See `R-03` and `R-09`.

### 7.11 ABI versioning

**Assessment:** Major/minor/patch handshake is appropriate.

**Required corrections:**

- use simple, no-fail version entry points;
- define additive-minor compatibility precisely;
- reject unknown major/minor values;
- verify all required symbols before engine creation;
- ship managed adapter and DLL as a matched pair;
- do not change layout, enum values, ownership, or calling convention within a major version.

See `R-06` and `R-23`.

### 7.12 Shutdown and crash recovery

**Assessment:** The ADR correctly notes that native crashes can terminate the process and that the DLL should remain loaded until process exit.

**Required corrections:**

- explicit lifecycle shutdown hook;
- bounded grace period compatible with existing lifecycle timeout;
- cancellation and draining before logger disposal;
- no reliance on finalizer ordering;
- native crash detection/recovery policy outside managed `AppDomain.UnhandledException`;
- fail-closed restart for security-dependent operations.

See `R-07` and `R-20`.

---

## 8. Windows, .NET 10, build, and CI assessment

### 8.1 Windows 11 x64 and Rust MSVC

`x86_64-pc-windows-msvc` is a Tier 1 Rust target with host tools and full standard-library support. Rust documents Windows 10+ as the client minimum and recommends current Visual Studio tooling [RUST-WINDOWS-MSVC]. This is compatible with AERON's Windows 11 25H2 x64 baseline.

The review does not assume the target alone is sufficient. The build must pin:

- Rust stable toolchain version;
- Rust edition;
- MSVC target;
- Visual Studio Build Tools and Windows SDK prerequisites;
- CRT linkage;
- linker and export behavior.

### 8.2 .NET 10

`LibraryImport` is supported and already used in the repository. The managed adapter should target `net10.0`, use C# 14, retain warnings-as-errors, and keep unsafe code isolated.

The current publish is framework-dependent and not single-file. If packaging later becomes single-file, .NET 10's native-search behavior must be rechecked [MS-NET10-NATIVE-SEARCH].

### 8.3 Release and debug builds

Rust debug and Release profiles differ in optimization, debug assertions, and overflow checks [CARGO-PROFILES]. The ABI must be identical, but behavior under invalid input must not depend on debug-only checks.

Required matrix:

- Debug Rust + Debug managed interop tests;
- Release Rust + Release managed interop tests;
- Release Rust + Release WPF publish;
- clean Windows load/run smoke test;
- no Debug native artifact in release packaging.

### 8.4 Minimum future CI changes

The existing workflow does not support Rust. A future approved integration would need at least:

1. Install a pinned Rust stable toolchain and `x86_64-pc-windows-msvc` target.
2. Verify `rustc`, `cargo`, MSVC linker, and Windows SDK availability.
3. Run `cargo fmt --check`.
4. Run `cargo clippy -- -D warnings`.
5. Run Rust unit/integration tests.
6. Build the Release `cdylib`.
7. Verify exported symbols and ABI layout/version checks.
8. Build the managed interop project with warnings-as-errors.
9. Run managed/native contract tests against the actual DLL.
10. Copy the DLL and any approved native dependencies into test and publish outputs.
11. Update the architecture test's exact source-project list and dependency assertions explicitly.
12. Update the CI TRX assembly count if a new test project is added; do not remove the security-suite minimum.
13. Generate DLL/package SHA-256 and dependency/SBOM manifests.
14. Run a clean Windows load smoke test.
15. Preserve all existing .NET, security, hygiene, render, and T9 gates.

### 8.5 Native dependency packaging

The release must state whether the CRT is static or app-local dynamic. All dependent DLLs must be packaged and hashed. The installer must preserve app-directory ACLs and must not rely on PATH, current directory, or a globally installed runtime.

---

## 9. Security review

| Mandatory invariant | Repository/ADR evidence | Assessment | Required action |
|---|---|---|---|
| Rust cannot independently authorize consequential actions | ADR routes Rust actions through C# `EffectRequest`; M2 `ActionDispatcher` remains the effect gateway | Directionally correct | Keep Rust side-effect-free in Phases 1–4; test forged/stale permit denial |
| C# M2 remains the authority | `Aeron.Security` has no native interop and remains isolated | Preserved | Do not add interop references to `Aeron.Security` |
| Fail-closed behavior | Security composition uses unapproved factor/vault policies and denies when unhealthy | Preserved | Native-unavailable and version-mismatch paths must deny security-dependent work |
| No memory/auth bypass | Memory remains disabled/ephemeral; Owner authentication remains unavailable | Preserved | No FFI path may enable persistence, authentication, or approval |
| No secret exposure | C-12, D2-10, redacting logger, structural vault/logger separation | At risk without native diagnostics rules | Apply `R-10` structural controls |
| Owner preemption | Lifecycle root cancellation and M2 epoch/latch exist | Partial until native propagation is designed | Native operations must observe cancellation/preemption and fail closed |
| OS isolation | D2-04 remains unresolved; current agents share the Owner Windows identity | Not provided by in-process Rust | Apply `R-01`; use a process/AppContainer boundary for untrusted agents |
| Remote-only inference | C-03/C-04/C-05/C-06 remain binding | Preserved | Rust must not gain raw provider secrets or local/paid fallback |

### 9.1 Security conclusion

The ADR's authority model is correct **only if Rust is treated as trusted in-process code**, not as a sandbox. The C# M2 kernel remains the policy and approval authority, but it cannot contain native memory corruption or a process-fatal native fault. This limitation must be explicit in the threat model and release claims.

No security implementation should change under this review. The required corrections are architecture and contract corrections for a future authorized phase.

---

## 10. First migration candidate assessment

### 10.1 Candidate

`OsBaselineEvaluator.EvaluateHost` in `src/Aeron.Infrastructure/SystemServices.cs`.

The ADR refines the scope to the deterministic host-facts decision logic, leaving Windows OS queries, argument validation, `OsBaselineReport` construction, and summary text in C#.

### 10.2 Assessment

| Criterion | Assessment |
|---|---|
| Complexity | Low: a small branch predicate over Windows/x64/build inputs |
| Dependencies | Low if inputs are passed explicitly and constants are not duplicated in Rust |
| Security relevance | Low: no Owner authority, credentials, audit, memory, or side effects |
| Testability | Good for differential tests, but current managed tests cover only a small inline matrix |
| Failure behavior | Straightforward: default-off Rust path with C# fallback |
| FFI cost | Nonzero, but the check runs rarely, so absolute cost is small |
| Performance relevance | **None demonstrated** |
| Architectural fit | **Weak:** OS baseline detection is Windows integration, which the ADR assigns to C# |
| Production value | **Low:** moving it does not improve user-visible behavior or a measured bottleneck |
| Risk if kept in C# | Minimal |
| Risk if migrated | Adds native load, ABI, version, packaging, and crash surface for little benefit |

### 10.3 Recommendation

`EvaluateHost` is a reasonable **non-production parity exercise** or temporary default-off vertical slice. It is not a compelling first production engine migration.

The preferred Phase 3 decision is:

- keep `OsBaselineEvaluator` in C#;
- use the Phase 2 isolated harness to prove FFI;
- select the first real Rust migration only when a Core-domain function has a real consumer and a documented performance, reliability, or concurrency rationale;
- if `EvaluateHost` is nevertheless used for a parity exercise, place the Rust-backed `IOsBaselineEvaluator` adapter in `Aeron.Core`/`Aeron.Core.Interop`, not inside `Aeron.Infrastructure`, and keep it disabled by default.

A better future candidate would be a pure prioritization or scheduling calculation from the M4 Core vertical slice after the relevant U-3/U-4 policy is approved. That candidate would be platform-neutral, repeatedly used, and aligned with the Rust Core responsibility. It is not currently implemented or approved, so this review does not select it as an immediate migration target.

See `R-17` and `R-18`.

---

## 11. Medium- and low-priority findings

| ID | Severity | Issue | Proposed correction |
|---|---|---|---|
| `R-12` | `MEDIUM` | `LibraryImport` has no `CallingConvention` property | Use the platform-default x64 convention or `UnmanagedCallConvAttribute`; state the mapping precisely |
| `R-13` | `MEDIUM` | Rust edition and `#[no_mangle]` syntax are not pinned | Pin edition/toolchain; in Rust 2024 use `#[unsafe(no_mangle)]` with a safety comment [RUST-UNSAFE-ATTRS] |
| `R-14` | `MEDIUM` | Error/result handle lifetime and concurrent consumption are ambiguous | Define single-reader versus synchronized multi-reader results, exact error-handle ownership, and destroy ordering |
| `R-15` | `MEDIUM` | Panic hook is process-global | Define hook ownership, interaction with test harness/other Rust components, and no-payload production behavior [RUST-PANIC-HOOK] |
| `R-16` | `MEDIUM` | Debug/release assertions and overflow checks differ | Test both profiles; never rely on debug-only validation; ship Release only [CARGO-PROFILES] |
| `R-17` | `MEDIUM` | `EvaluateHost` lacks production-migration justification | Keep it in C# or label it a parity exercise; choose a benefit-driven Core candidate later |
| `R-18` | `MEDIUM` | Migrating Infrastructure logic directly would invert layering | Keep Infrastructure C#; compose a Rust-backed contract adapter in Core |
| `R-19` | `MEDIUM` | Supply-chain controls are generic | Pin audit/licence tools, commit lockfile, consider vendoring, generate SBOM and provenance, verify reproducible clean builds |
| `R-20` | `MEDIUM` | Managed unhandled-exception handlers do not catch native access violations/aborts | Define process-crash detection, restart, and fail-closed recovery; do not claim `AppDomain.UnhandledException` covers native faults |
| `R-21` | `MEDIUM` | Benchmark budgets are not numeric | Approve per-module p50/p95/p99, allocation, CPU, memory, and regression budgets before migration |
| `R-22` | `LOW` | ADR uses both `aeron-ffi.dll` and `aeron_core_ffi.dll` | Choose one canonical DLL name and set the Cargo `[lib]` name explicitly |
| `R-23` | `LOW` | `AeronVersion` struct return adds unnecessary ABI surface | Prefer scalar `u32`/`u64` version functions unless struct returns are specifically tested |
| `R-24` | `LOW` | Diagnostic drain behavior is described but not listed as an ABI export | Add the drain/poll export and its ownership/bounds rules to the initial ABI inventory |

---

## 12. Required corrections before Phase 1 implementation

The following checklist is the minimum architecture-readiness gate. It does not authorize implementation.

### 12.1 Architecture and security

- [ ] State explicitly that in-process Rust is trusted code, not a sandbox (`R-01`).
- [ ] Add the native trust boundary and untrusted-agent isolation rule to the threat model (`R-01`).
- [ ] Reconcile `BLUEPRINT.md`/`ADR-TECH-001` with the Rust Core target in a separately approved documentation change (`R-11`).
- [ ] Reframe `EvaluateHost` as an optional parity exercise, not a justified production migration (`R-17`).
- [ ] Preserve C# ownership of Windows integration and M2 security (`R-18`).

### 12.2 ABI and memory safety

- [ ] Freeze the C header, exact signatures, numeric codes, and C# layouts (`R-06`).
- [ ] Define handle encoding, generation wrap, ownership graph, and destroy order (`R-05`).
- [ ] Define pointer/null/length validation and all native resource limits (`R-04`).
- [ ] Define error/result handle lifetime and result-consumer concurrency (`R-14`).
- [ ] Add compile-time and CI ABI layout/export tests (`R-06`).
- [ ] Add diagnostic drain/poll to the ABI inventory (`R-24`).

### 12.3 Rust build and panic policy

- [ ] Pin Rust edition and exact stable toolchain (`R-13`).
- [ ] Use Rust 2024-safe export attributes and a reviewed export allowlist (`R-13`).
- [ ] Require `panic = "unwind"` for shipped profiles (`R-02`).
- [ ] Define process-global panic-hook ownership and no-payload output (`R-15`).
- [ ] Define debug/release test matrix and overflow-check policy (`R-16`).
- [ ] Choose static or app-local dynamic CRT (`R-09`).

### 12.4 Loading, async, and shutdown

- [ ] Define full-path native load, resolver, export preflight, version/architecture/hash checks (`R-03`).
- [ ] Define dependent-DLL packaging and app-directory ACL policy (`R-09`).
- [ ] Select the bounded managed async scheduler/event-wait bridge (`R-07`).
- [ ] Define cancellation races, terminal states, and Owner-preemption propagation (`R-07`).
- [ ] Register native shutdown in the existing lifecycle and drain before logger disposal (`R-07`).
- [ ] Define native crash recovery outside managed exception handling (`R-20`).

### 12.5 CI and release evidence

- [ ] Add pinned Rust/MSVC CI steps (`R-08`).
- [ ] Update exact project/test counts explicitly without weakening security gates (`R-08`).
- [ ] Copy native artifacts into test and publish outputs (`R-08`).
- [ ] Add clean Windows load/run and dependency checks (`R-09`).
- [ ] Add SBOM, hashes, and provenance (`R-19`).
- [ ] Approve numeric benchmark budgets before any performance-driven migration (`R-21`).

---

## 13. Final verdict

# APPROVED WITH REQUIRED CORRECTIONS

The Rust-first hybrid architecture is technically credible and the responsibility split should be retained. The C-ABI DLL approach is appropriate for a trusted, first-party in-process Rust component, and the proposal correctly preserves C# / WPF, .NET Windows integration, and M2 authority.

**Phase 1 design may proceed**, but the high-priority corrections in §6 and the checklist in §12 must be incorporated and reviewed before Phase 1 implementation begins.

**Phase 1 implementation is not technically ready today.** No Rust code, crate, DLL, managed interop project, CI integration, migration, security activation, or production behavior has been implemented or verified by this review.

---

## 14. Review validation and change scope

This review is documentation-only. It does not modify the reviewed ADR or any application, test, workflow, manifest, policy, or governance record.

Validation performed:

- required review sections are present;
- all 29 findings have an allowed severity classification: 0 `BLOCKER`, 11 `HIGH`, 10 `MEDIUM`, 3 `LOW`, and 5 `INFORMATIONAL`;
- every `HIGH` finding includes issue, technical reason, consequence, and proposed correction;
- all 22 authoritative reference citations resolve to listed sources;
- Markdown tables have consistent column counts and there are no unclosed code fences;
- no trailing whitespace is present;
- C# structural validation passes for 148 files;
- XAML resource validation passes for 16 files and 426 references;
- no Rust manifest, lockfile, toolchain file, or Rust source file exists after the review;
- no tracked or staged file is modified;
- `AERON_OWNER_DECISION_PACK_M1_M2.md` remains unchanged with SHA-256 `0ce30719aeabc08e32a7bfef174050ef9975d96d2e630b3f4d2239cb663089dd`;
- `docs/architecture/ADR-RUST-CORE-HYBRID.md` remains unchanged with SHA-256 `a998e8e64790e0659c5503a810f373e7ce3ca9ea9f9cc76cf8c497ba3c97d9c4`.

The only file created by this mission is `docs/architecture/ADR-RUST-CORE-TECHNICAL-REVIEW.md`.

---

## 15. Authoritative references

Accessed 2026-12-07.

[RUST-NOMICON]: https://doc.rust-lang.org/nomicon/ffi.html
[RUST-CATCH-UNWIND]: https://doc.rust-lang.org/std/panic/fn.catch_unwind.html
[RUST-PANIC-HOOK]: https://doc.rust-lang.org/std/panic/fn.set_hook.html
[CARGO-PROFILES]: https://doc.rust-lang.org/cargo/reference/profiles.html
[CARGO-TARGETS]: https://doc.rust-lang.org/cargo/reference/cargo-targets.html#library
[RUST-LAYOUT]: https://doc.rust-lang.org/reference/type-layout.html#reprc
[RUST-ABI]: https://doc.rust-lang.org/reference/abi.html
[RUST-UNSAFE-ATTRS]: https://doc.rust-lang.org/edition-guide/rust-2024/unsafe-attributes.html
[RUST-LINKAGE]: https://doc.rust-lang.org/reference/linkage.html
[RUST-WINDOWS-MSVC]: https://doc.rust-lang.org/rustc/platform-support/windows-msvc.html
[MS-PINVOKE-SOURCE]: https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke-source-generation
[MS-INTEROP-BEST-PRACTICES]: https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices
[MS-SAFEHANDLE]: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.safehandle
[MS-DANGEROUS-ADDREF]: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.safehandle.dangerousaddref
[MS-RELEASE-HANDLE]: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.safehandle.releasehandle
[MS-DLLIMPORT-RESOLVER]: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.nativelibrary.setdllimportresolver
[MS-TRY-GET-EXPORT]: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.nativelibrary.trygetexport
[MS-UNMANAGED-LOADING]: https://learn.microsoft.com/en-us/dotnet/core/dependency-loading/loading-unmanaged
[MS-DLL-SEARCH]: https://learn.microsoft.com/en-us/windows/win32/dlls/dynamic-link-library-search-order
[MS-X64-ABI]: https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170
[MS-NET10-NATIVE-SEARCH]: https://learn.microsoft.com/en-us/dotnet/core/compatibility/interop/10.0/native-library-search
[MS-UNMANAGED-CLEANUP]: https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/unmanaged
