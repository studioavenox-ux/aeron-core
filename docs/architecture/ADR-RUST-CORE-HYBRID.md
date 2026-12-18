# ADR-RUST-CORE-HYBRID — Rust-First Hybrid Architecture and Phased Migration

> Copyright (c) 2026 Avenox Studio. All Rights Reserved.

- **Identifier:** `ADR-RUST-CORE-HYBRID`
- **Owner:** Aditya Nayak, Project Owner
- **Date:** 2026-12-07
- **Revision:** 2026-12-07 — independent technical-review corrections incorporated
- **Status:** `CONFIRMED — Owner-selected target architecture` / `PROPOSED — corrected engineering contract and phased migration plan` / `NOT IMPLEMENTED` / `PHASE 1 DESIGN CORRECTIONS DOCUMENTED — IMPLEMENTATION NOT AUTHORIZED`
- **Decision scope:** Language responsibilities, native interoperability boundary, security preservation rules, and dependency-ordered migration governance.
- **Implementation authority:** **Not granted by this ADR.** Each implementation phase requires separate explicit authorization after its design-completion gate.
- **Relationship to existing records:** Extends `ADR-TECH-001-DOTNET10-WPF.md`; does not supersede its C# 14 / .NET 10 LTS / WPF / Windows 11 25H2 Build 26200+ `x64` decisions. Does not amend `CONSTRAINTS.md`, the Decision Ledger, the M2 Decision Register, ADR-AUTH records, the Owner Decision Pack, or `BLUEPRINT.md`. The precise future `BLUEPRINT.md` reconciliation required by finding `R-11` is documented in §2.5 and must be separately authorized.
- **Review basis:** `docs/architecture/ADR-RUST-CORE-TECHNICAL-REVIEW.md`, verdict `APPROVED WITH REQUIRED CORRECTIONS`. All 29 review findings are accounted for in §17. Documentation correction is not implementation verification.
- **Basis:** Owner-selected Rust-first hybrid architecture; existing AERON architecture, M2 security implementation, governance constraints, CI, acceptance records, and the independent technical review.

---

## 1. Executive decision

AERON will use a **Rust-first hybrid** architecture:

| Layer | Language / runtime | Responsibility |
|---|---|---|
| Native Windows desktop interface | **C# / WPF** | Windows shell, views, view models, tray, dialogs, accessibility, and desktop presentation |
| Windows integration and desktop lifecycle | **C# / .NET 10** | OS baseline detection, app lifecycle, single-instance coordination, Windows services, packaging integration, and host composition |
| AERON Core engine | **Rust** | New engine-domain logic, deterministic computation, orchestration primitives, and responsibilities selected for migration |
| Future agent orchestration and runtime | **Rust** | Bounded agent coordination, message routing, scheduling, and runtime lifecycle after M2 authority and isolation gates are satisfied |
| Performance-critical system modules | **Rust** | Modules with measured CPU, memory, latency, or concurrency justification |
| Development and verification utilities | **Python** | Supporting scripts, analysis, test orchestration, and verification only; never the product runtime |
| AI inference | **Remote approved provider architecture** | Remains remote through the approved provider/OmniRoute architecture; no local inference and no paid fallback |

“Rust-first” means **new Core-engine and orchestration work defaults to Rust when it fits the boundary**. It does not mean rewriting every C# component. WPF, Windows integration, desktop lifecycle, existing M2 security, and other working C# components remain in C# unless a later ADR explicitly approves migration.

The native boundary will be a **Rust `x86_64-pc-windows-msvc` C-ABI DLL** consumed by C# through source-generated `LibraryImport` P/Invoke. The boundary will use explicit layouts, opaque handles, defined ownership, version checks, redacted errors, cooperative cancellation, secure loading, and fail-closed behavior.

The independent technical review found the responsibility split sound but the initial contract insufficiently specified for implementation. This revision corrects the design at the documentation level. **Phase 1 design may proceed; Phase 1 implementation is not authorized or technically ready until the design-completion and implementation acceptance criteria in §12 are met and verified.**

**No Rust integration exists in the repository today.** This ADR specifies a target and a plan; it does not claim a working DLL, FFI bridge, migrated module, benchmark improvement, or production authorization.

---

## 2. Context

### 2.1 Current implemented foundation

The repository currently implements a C# / .NET 10 LTS / WPF application with:

- `Aeron.Contracts`: zero-dependency shared contracts;
- `Aeron.Security`: M2 identity, policy, approval, audit, preemption, and vault scaffolding;
- `Aeron.Infrastructure`: Windows integration, DPAPI, ACLs, configuration, logging, SQLite, and the production-disabled memory prototype;
- `Aeron.Core`: lifecycle, event bus, health, composition, and security wiring;
- `Aeron.Desktop`: native WPF shell, tray, single-instance coordination, and security/status surfaces;
- Windows CI with Release warnings-as-errors, five test assemblies, `win-x64` publish, automated renders, and T9 script tests.

The current architecture tests enforce an exact managed project list and dependency graph. They also prohibit WPF/network coupling in headless modules and forbid `DllImport` / `LibraryImport` inside `Aeron.Security`. Those protections must not be weakened to accommodate Rust.

### 2.2 Why a hybrid architecture is being selected

The Owner has selected Rust for Core-engine, future agent-runtime, and performance-critical responsibilities while retaining C# / WPF for the native Windows interface and .NET for Windows integration. The selected architecture aims to obtain Rust's memory-safety and concurrency guarantees without discarding AERON's existing WPF, Windows, M2 security, or operational investment.

The primary engineering challenge is not the language choice itself. It is preserving a **stable, narrow, testable boundary** between managed and native code while keeping AERON's authority model intact.

### 2.3 Non-negotiable constraints

This ADR operates under the existing confirmed constraints:

- **C-01:** ₹0 development and operating budget.
- **C-02:** native Windows desktop executable; no web app or localhost UI.
- **C-03/C-04/C-06:** remote-only inference; no local model weights/runtimes; no paid or local fallback.
- **C-05:** OmniRoute installation, configuration, and data remain untouched.
- **C-07:** AERON owns its agent, permission, and execution engines.
- **C-08:** no mandatory third-party agent framework.
- **C-09:** no skill-script execution in v1.
- **C-10/C-11:** ultimate Owner authority and mandatory approval for consequential actions.
- **C-12:** zero secret exposure in configs, logs, prompts, or memory.
- **G1–G4 / L0–L3:** existing authorization domains and local authority tiers remain unchanged.
- **M2 security:** existing fail-closed behavior and authority boundaries remain in force.

### 2.4 Current acceptance and decision limitations

M2 is implemented only in part and is not Owner-accepted. The Owner Decision Pack records 12 open entries: `D2-01-T1`, `D2-01-T2`, and `D2-02` through `D2-11`. Production Owner authentication, credential-vault composition, independent audit anchoring, OS isolation, and persistent memory remain blocked or partial.

This ADR does not resolve those entries. In particular, it does not authorize:

- Owner authentication or MFA activation;
- persistent memory or real-user memory storage;
- tool execution or skill scripts;
- a production SQLCipher/SQLite3MC adoption;
- a bypass of fail-closed policy, approval, audit, or preemption;
- any OmniRoute modification or provider connection;
- paid APIs, paid inference fallback, or local inference.

### 2.5 Technical-review corrections and documentation authority

The independent review verdict is `APPROVED WITH REQUIRED CORRECTIONS`. The corrections in this revision are design decisions and verification requirements, not claims that Rust or FFI code exists.

The documentation conflict is narrow and must be handled explicitly:

- `ADR-TECH-001` remains authoritative for C# 14, .NET 10 LTS, WPF, Windows 11 25H2 Build 26200+ x64, warnings-as-errors, and desktop behavior. None of those decisions changes.
- `BLUEPRINT.md` §1 has a global `Language = C# 14` row, while §3 places `Aeron.Core` on `net10.0` and lists managed M4/M7 Core components. Read together, those entries conflict with this ADR only for **future eligible Core-engine and orchestration responsibilities**; they do not conflict with retaining the current C# composition/lifecycle assembly.
- The current C# `Aeron.Core` assembly remains the managed composition and lifecycle host. It is not deleted or rewritten by this ADR.
- The minimum future change to `BLUEPRINT.md` is a clearly scoped note in §1 and §3 stating that eligible future Core-engine responsibilities default to Rust under `ADR-RUST-CORE-HYBRID`, while WPF, .NET 10, Windows integration, desktop lifecycle, M2 security, and existing C# components remain unchanged unless separately approved.
- `BLUEPRINT.md` is **not modified by this mission**. The future reconciliation requires a separate documentation authorization and must preserve the historical record.

Until that future reconciliation is approved, this ADR is the Owner-selected target direction but does not silently override `BLUEPRINT.md`.

---

## 3. Options considered

| Option | Description | Assessment |
|---|---|---|
| **A. C#-only continuation** | Keep all current and future engine/orchestration code in C#/.NET | **Not selected as the target.** Preserves the current single-runtime model but does not satisfy the Owner-selected Rust Core/agent/performance direction |
| **B. Rust-only application** | Move UI and Windows integration to Rust as well | **Rejected.** WPF remains the selected native Windows interface; Rust UI would introduce a second desktop stack and discard existing WPF work |
| **C. Rust-first hybrid through a C ABI** | Keep C# / WPF and Windows integration; place selected engine/runtime responsibilities in Rust behind a narrow native DLL contract | **Selected.** Best fit for the Owner-selected responsibilities and existing AERON investment |
| **D. Rust sidecar process over IPC** | Run Rust as a separate process and communicate with C# over local IPC | Viable for strong process isolation or crash containment, but adds packaging, lifecycle, IPC security, latency, and deployment complexity. **Not selected as the primary integration model.** May be reconsidered later for a specific isolated agent host if D2-04 requires it |
| **E. COM / WinRT / C++ object ABI** | Expose Rust through Windows component protocols or a C++ boundary | Adds IDL/COM lifetime rules, C++ layout/toolchain coupling, or richer type projection than AERON needs. **Not selected for the initial boundary** |

The selected option is **C**. A future process-isolated Rust component can coexist with the C-ABI decision if a later security or reliability analysis justifies it; that would require a separate ADR.

---

## 4. Decision

### 4.1 Language responsibility policy

1. **C# / WPF remains the desktop presentation layer.**
2. **C# / .NET 10 remains the Windows integration and desktop lifecycle layer.**
3. **Rust is the default for new AERON Core-engine domain logic** that is platform-neutral, computational, concurrent, or long-lived.
4. **Rust is the target for future agent orchestration and runtime**, but only after the M2 authority, isolation, revocation, and acceptance dependencies are resolved.
5. **Rust may host performance-critical modules only when a benchmark or measured requirement justifies migration.**
6. **Python remains a development/verification utility language.** It is not loaded by the desktop product and does not become a runtime dependency.
7. **AI inference remains remote.** Rust does not acquire provider credentials, local model runtimes, or a direct paid/local fallback path.
8. **Migration is incremental and reversible at the module boundary.** No big-bang rewrite is authorized.

#### Candidate-role screening gate

A Rust module may be considered only if a separate module-level design proposal proves all of the following:

1. It is trusted, first-party, in-process engine code—not an authentication/authorization boundary, OS sandbox, or host for untrusted agents/plugins.
2. It factors into deterministic, independently testable logic without moving UI, WPF, Windows user interaction, or M2 policy into Rust.
3. It has no unconditional dependency on paid inference or model availability.
4. It offers documented engineering benefit: measured performance/throughput, deterministic lifecycle/resource control, reduced process complexity, or stronger native invariant enforcement—not novelty alone.
5. It has an ABI/lifecycle design, differential and adversarial test strategy, parity/rollback plan, and measurable acceptance budgets.
6. It passes §12 and a module-specific design review before implementation.

`OsBaselineEvaluator.EvaluateHost` does not pass the engineering-benefit gate. It is a rare Windows-integration read, not a CPU/allocation/lifecycle hotspot, and remains in C#. Any optional parity experiment is separate/default-off and cannot justify production migration.

#### Recommended candidates for future module-level design

These candidates are grounded in existing repository responsibilities and are stronger than `EvaluateHost` or `CoreEventBus`; none is selected or authorized by this ADR. The memory implementations are currently production-disabled prototypes, so D2-11/Track A and the §4.1 benefit gate remain prerequisites to any production use.

| Existing candidate | Architectural value | Proof required |
|---|---|---|
| `DocumentChunker` and pure preparation portions of `DocumentIngestion` in `src/Aeron.Infrastructure/Memory/Documents/DocumentIngestion.cs` | Deterministic UTF-8/text processing can improve sustained ingestion with a narrow input/result contract while C# retains storage and lifecycle | Byte-for-byte chunk parity on Unicode, whitespace, long-paragraph, and generated corpora; output bounds; throughput/allocation evidence |
| `IntentClassifier` in `src/Aeron.Infrastructure/Memory/IntentClassifier.cs` | Rules-based classification is pure, CPU work with no inference or I/O dependency | Exhaustive keyword/tie/case/whitespace differential tests and measured benefit; no user text in diagnostics |
| `Scoring` (`ScoreFactOrEvent`, `ScoreChunk`, `ComputeRecency`, `CosineSimilarity`) in `src/Aeron.Infrastructure/Memory/Scoring.cs` | Numeric vector/scalar computation is a natural native candidate for retrieval workloads once memory is approved | Fixed-clock recency parity, floating-point tolerance/ordering rules, NaN/infinity/dimension tests, and batch-throughput evidence |
| Pure relevance/extraction rules in `MemoryExtractionPolicy` and `RelevanceGate` | Deterministic policy-support calculations can be isolated without moving M2 authority or persistence | Complete rule parity, fail-closed malformed-input tests, and documented non-performance benefit if used |

Future workflow/orchestration and artifact/index modules may also become candidates once they actually exist in the repository and pass the same gate; they are not current implementation candidates.

`CoreEventBus` is not recommended as the first migration: .NET delegate/event/subscription, exception, and threading semantics create disproportionate FFI risk for a small component. Any proposal must preserve those semantics or retain the bus in C#.

### 4.2 Managed/native boundary policy

1. Rust will be packaged as a native Windows DLL using the **C ABI**.
2. C# will consume it through **`LibraryImport`** source-generated P/Invoke, not hand-written `DllImport` as the primary path. `LibraryImport` has no `CallingConvention` property; the adapter will use the platform-default Windows x64 convention or an explicit `UnmanagedCallConvAttribute`, with exact native signatures.
3. Rust-specific types—`String`, `Vec<T>`, enums, `Result`, traits, generics, and Rust-owned aggregates—will not cross the boundary directly.
4. The boundary will use fixed-width integers, `#[repr(C)]` structures, length-delimited UTF-8, opaque numeric handles, and explicit status codes.
5. Unsafe interop code will be isolated in a dedicated managed interop project and a dedicated Rust FFI crate.
6. `Aeron.Security` will not reference the native DLL or the managed interop project.
7. Missing, incompatible, corrupt, or unavailable native components will fail closed for security-dependent operations. A non-security computational fallback is permitted only when behavior is identical and the degraded state is visible.
8. The DLL will be loaded by full path through an explicit managed loader and per-assembly resolver, with required-export, architecture, version, hash, and trust checks before engine creation.
9. Every pointer/length input and native resource table will be validated and bounded on the native side; managed validation is not a substitute for native validation.
10. The FFI crate will use Rust 2024 edition, a pinned stable toolchain, `#[unsafe(no_mangle)]` exports, and `panic = "unwind"` in development and Release profiles.
11. The in-process DLL is trusted first-party code, not a sandbox or OS security boundary. Untrusted agents, plugins, model-generated code, and third-party native modules are prohibited in-process.

### 4.3 Security policy

1. **Rust cannot grant itself Owner permissions.** The C# M2 security kernel remains the authority for identity, policy, approvals, audit, and preemption.
2. In Phases 1–4, Rust will perform **pure computation or return plans/results**. It will not directly perform external side effects.
3. A consequential Rust-originated action must be returned to C# as a typed `EffectRequest`. C# must authenticate, evaluate policy, consume approval, verify audit health and preemption, and execute or revalidate the effect at the existing action boundary.
4. Future Rust agent orchestration may coordinate agents, but it may not self-elevate, approve its own requests, bypass Core, or invoke tools directly.
5. M2 security components will not be migrated until the relevant Owner decisions, compatibility requirements, and acceptance gates are resolved.
6. Rust receives no Owner credentials, vault secrets, raw OmniRoute secrets, or unrestricted filesystem/network capability by default.
7. All Rust diagnostics must be structured and redacted. C# remains the authoritative log sink and redaction boundary during the initial migration.
8. Unknown policy, permit, version, audit, cancellation, or handle states deny.

### 4.4 Migration policy

Every migrated module must have:

- a named responsibility and explicit non-responsibilities;
- a C# baseline or reference implementation;
- a narrow interface with no leaked native types;
- differential or property-based correctness tests;
- ownership, lifetime, cancellation, and failure tests;
- a benchmark or documented reason why performance is not the driver;
- a rollback path to the C# implementation;
- an Owner-approved acceptance record before production use.

---

## 5. Component responsibility matrix

| Component | Current implementation | Target language / owner | Target responsibility | Must not do |
|---|---|---|---|---|
| WPF shell, views, view models | C# / WPF | **C# / WPF** | Native Windows presentation, accessibility, tray/menu integration, user interaction | Host business authority, direct SQLite, direct Rust internals |
| Desktop lifecycle and shutdown | `Aeron.Core` / `Aeron.Desktop` | **C# / .NET 10** | Startup/shutdown ordering, single instance, cancellation root, WPF dispatcher integration, native-host lifetime | Delegate Owner authority to Rust; block Dispatcher on native waits |
| Windows integration | `Aeron.Infrastructure` / `Aeron.Desktop` | **C# / .NET 10** | OS queries, ACLs, DPAPI, named pipes, tray, runtime/packaging integration | Move Windows UI or security policy into Rust by implication |
| M2 security kernel | `Aeron.Security` | **C# until separately approved** | Identity, policy, approvals, audit, preemption, vault policy, dispatch authority | Reference Rust interop; accept Rust assertions as Owner evidence |
| Managed FFI adapter | Not implemented | **C# / .NET 10**, proposed `Aeron.Core.Interop` | `LibraryImport`, `SafeHandle`, ABI DTOs, loader, status mapping, async bridge | Contain business policy; expose unsafe code broadly |
| Native FFI boundary | Not implemented | **Rust**, proposed `aeron-ffi` | C ABI, handle table, panic containment, operation state, error objects | Implement policy or side effects independently |
| Core engine domain | Partly C# | **Rust**, proposed `aeron-core` | Pure domain computation, plans, deterministic state transitions, host-service requests | Direct Windows UI, provider credentials, unrestricted I/O |
| Async runtime | C# lifecycle today | **Rust**, later `aeron-runtime` | Scheduling, operation lifecycle, cooperative cancellation, bounded concurrency | Run inference locally; bypass C# authority |
| Agent orchestration | Not started | **Rust**, later `aeron-agents` | Bounded coordination, message routing, agent lifecycle | Self-grant permissions, approve actions, invoke tools directly |
| Performance modules | Various C# prototypes | **Rust when justified** | Measured CPU/memory/latency/concurrency hotspots | Migrate solely for language preference |
| Remote inference gateway | Not started; BLUEPRINT proposes C# `Aeron.Gateway` | **C# host boundary unless separately decided** | Approved OmniRoute `CLIENT_API`, ₹0 allowlist, G1/G2 guards | Be modified by this ADR; expose raw secrets to Rust |
| Memory | Production-disabled C# prototype | **Unchanged / disabled** | Existing prototype remains non-production | Enable persistence, migrate memory, or store real data under this ADR |
| Development/verification utilities | Python and PowerShell | **Python / PowerShell** | Scripts, analysis, verification, benchmark tooling | Become desktop runtime components |

### 5.1 Proposed managed dependency shape

The following is a **future design**, not the current project graph:

```text
Aeron.Desktop (C# / WPF)
        |
Aeron.Core (C# composition and lifecycle)
        |-------------------------------
        |                               |
Aeron.Security (C# authority)   Aeron.Core.Interop (C# FFI adapter)
                                        |
                                aeron_core_ffi.dll (Rust C ABI)
                                        |
                                aeron-core (Rust domain)
                                        |
                         aeron-runtime / aeron-agents (later)
```

Rules:

- `Aeron.Core.Interop` references `Aeron.Contracts` only and contains the managed native boundary.
- `Aeron.Core` references the interop adapter and composes it; `Aeron.Desktop` does not call the DLL directly.
- `Aeron.Security` remains isolated from native interop.
- `Aeron.Contracts` remains zero-dependency.
- The existing architecture tests must be updated explicitly and reviewed when the new project is introduced. They must not be disabled, bypassed, or weakened.

### 5.2 Proposed Rust workspace shape

The initial workspace should be small:

| Crate | Introduced | Responsibility | Safety policy |
|---|---|---|---|
| `aeron-ffi` | Phase 1 | `cdylib`, exported C ABI, handle table, operation state, error objects | Only crate allowed limited `unsafe`; every export audited |
| `aeron-core` | Phase 1 | Platform-neutral engine domain and pure computation | `#![forbid(unsafe_code)]`; no Windows, network, WPF, or secret storage |
| `aeron-runtime` | Phase 4/5 | Async scheduling, bounded concurrency, cancellation | `#![forbid(unsafe_code)]` |
| `aeron-agents` | Phase 5 | Agent coordination and message routing | `#![forbid(unsafe_code)]`; authority requested through host services |
| Benchmark/test harnesses | As needed | Differential tests and benchmarks | Development-only; not shipped runtime |

Do not create all crates at once. Add `runtime` and `agents` only when their phases are authorized. Prefer the Rust standard library and a minimal dependency set.

---

## 6. Native interoperability contract

### 6.1 ABI and platform

- **Target:** `x86_64-pc-windows-msvc`.
- **Crate type:** `cdylib`.
- **Canonical DLL name:** `aeron_core_ffi.dll`. The Rust `[lib]` name and every managed loader/build/test reference must use this exact name; `aeron-ffi.dll` is not an alias.
- **Calling convention:** C ABI; on Windows x64 this uses the Microsoft x64 calling convention. Export names must be unmangled and intentional.
- **Layout:** `#[repr(C)]` for every crossing structure; fixed-width integers only; compile-time size/alignment assertions.
- **Booleans:** represented as fixed-width integer flags, not Rust `bool` layout assumptions.
- **Enums:** represented as `u32`/`i32` discriminants with defined unknown-value behavior.
- **Strings:** UTF-8, length-delimited; NUL termination is not required.
- **Pointers:** valid only for the documented call duration unless an explicit ownership transfer is stated.
- **Rust-specific types:** never cross the boundary.

### 6.2 Proposed core ABI types

The exact numeric values and signatures must be frozen in a versioned ABI specification before Phase 1 exits. The following illustrates the required shape, not implemented code:

```c
typedef uint64_t AeronHandle; /* 0 = invalid; opaque, generation-checked */

typedef uint32_t AeronVersion; /* scalar (major << 16) | (minor << 8) | patch;
                                  each component is 8 bits; 0 means unavailable */

typedef struct AeronSlice {
    const uint8_t* data;
    uint64_t len; /* fixed-width on the supported Windows x64 target */
} AeronSlice;

typedef struct AeronStatus {
    uint32_t code;
    uint64_t error_handle; /* 0 when no error object is required */
} AeronStatus;
```

C# will see these as explicit structs or source-generated marshalling types. It will never see Rust `str`, `Vec`, `Option`, `Result`, `Arc`, `Mutex`, or trait objects.

### 6.3 Version handshake

The DLL must expose:

- `uint32_t aeron_ffi_abi_version(void)` — scalar ABI layout/symbol compatibility version, packed as defined above;
- `uint32_t aeron_ffi_api_version(void)` — scalar functional API version in the same packed format;
- `uint32_t aeron_ffi_limits_version(void)` — scalar normative limits-table version, so bounds cannot change silently.

The initial proposed ABI version is `1.0.0`, with the exact integer frozen in the authoritative header before implementation. All three version/limits functions must be callable during preflight, require no allocation, and cannot panic. The loader must call them only after export preflight succeeds.

Compatibility policy:

- **Major mismatch:** reject the DLL; no engine or operation calls are made.
- **Minor newer than managed adapter:** reject unless the adapter explicitly declares support for that additive minor.
- **Minor older:** accept only if every required symbol/behavior is present.
- **Patch changes:** permitted only when the ABI and behavior contract remain compatible.
- The managed loader records the native version and fails closed on unknown values.
- DLL and managed adapter are shipped as a matched app-local pair.

No symbol, structure layout, enum value, ownership rule, or calling convention may change incompatibly within an ABI major version. Resource limits may not change silently: a change requires an ABI major change or an explicitly negotiated additive limits capability supported by both sides. Silent tightening by the DLL is prohibited.

Before any create/start call, the loader must preflight every required export with `NativeLibrary.TryGetExport`, verify the PE architecture is `AMD64`, check the scalar ABI/API/limits versions, and compare the loaded DLL SHA-256 and path with the approved app-local manifest. A versioned C header, matching C# layout definitions, and an export inventory are the single authoritative ABI specification. Rust and C# must both assert size, alignment, offset, and padding for every crossing structure; CI must compare the native export inventory and ABI conformance results. Initial version `1.0.0` is a design value, not a claim that a DLL exists.

### 6.4 Opaque handles and lifetime

The Phase 1 handle encoding is frozen as follows:

- `AeronHandle` is a 64-bit numeric ID, never a raw pointer. Bits 63–60 hold the kind (`1` engine, `2` operation, `3` result, `4` error); bits 59–28 hold a nonzero 32-bit generation; bits 27–0 hold a nonzero 28-bit table index. `0`, kind `0`, generation `0`, and index `0` are invalid.
- Each handle kind has a separate generation-checked table. A handle from another kind is `InvalidHandle`.
- Reusing a slot increments its generation. At generation exhaustion the affected table permanently refuses new allocations and is destroyed during bounded shutdown; it never wraps to a live generation.
- Every successful create/start call returns exactly one owned handle and no partial ownership on failure.
- Every handle has one explicit destroy function. Native destruction is thread-safe: the first valid destroy returns `OK`; duplicate or stale destruction returns `InvalidHandle` without touching another object. Managed `Dispose` is idempotent and treats that response as already released.
- Destroy never calls into C# and never throws. Finalization is only a backstop.

Ownership and destruction ordering:

| Handle | Native owner / references | Destruction rule |
|---|---|---|
| Engine | C# engine `SafeHandle` owns it; active child handles keep their managed and native engine references alive | Reject destruction while any operation/result/error child is active; after shutdown, destroy operations/results/errors first, then the engine |
| Operation | C# operation `SafeHandle` owns it; it retains the managed engine `SafeHandle` and native engine until terminal and released | Destroy once terminal, after transferring/copying any required result/error; a timed-out wait does not release it |
| Result | Owned by the caller; exactly one consumer unless synchronized explicitly; retains the managed engine `SafeHandle` and native engine until destroyed | Copy into managed memory, then destroy exactly once; no retention of the caller buffer |
| Error | Owned by the caller for the failing call; exactly one consumer; retains the managed engine `SafeHandle` and native engine until destroyed | Read/copy and destroy exactly once; never process-global and never shared between operations |

Managed `SafeHandle` derivatives own every native handle. P/Invoke calls keep the owning `SafeHandle` alive for the full call. `DangerousAddRef`/`DangerousRelease` is permitted only when a manual lifetime extension is unavoidable and must be paired in `finally`. Deterministic disposal precedes process exit; native shutdown cannot cascade-destroy objects still reachable by managed callers.

### 6.5 Buffer and string ownership

The initial model is normative:

- **Input:** C# pins caller-owned memory for the duration of the call. The caller guarantees a readable, correctly aligned range for `len` bytes. Rust checks null/alignment rules and performs checked address-range/length arithmetic and conversions before constructing a slice or dereferencing it; it never retains input pointers. Native checks cannot prove that an arbitrary foreign pointer is readable, so the managed adapter's pointer validity is an explicit safety precondition.
- **Output:** Rust retains the result in an operation/result handle. C# queries required size, rents a buffer, copies the result, and destroys the handle. Size query and copy must detect concurrent mutation/version mismatch and return a retryable bounded failure rather than a torn result.
- **Variable UTF-8:** use the same two-call size/copy pattern; no Rust allocation is handed to C# as an unowned pointer. Validate UTF-8 at the native boundary.
- **Large payloads:** reject values above §6.13 limits before allocation, with explicit `BufferTooSmall` only for a caller buffer smaller than a valid native result.
- **Zero-length buffers:** `data` may be null only when `len == 0` and the operation explicitly permits empty input; otherwise null is `InvalidArgument`. Non-null data with zero length is permitted only by the header.
- **Secrets:** prohibited in all FFI inputs, outputs, error objects, and diagnostics in Phases 1–4.

This model avoids requiring C# to call a Rust allocator's free function and makes ownership auditable.

### 6.6 Error propagation

Use a stable status code plus an optional per-operation error handle. Do not use a process-global “last error” value.

The proposed numeric contract is:

| Code | Symbol | Required managed behavior |
|---:|---|---|
| `0` | `OK` | Validate the returned handle/result according to the call contract |
| `1` | `InvalidArgument` | Reject the call; do not retry unchanged |
| `2` | `InvalidHandle` | Reject the call; destroy/recreate through the owning adapter |
| `3` | `VersionMismatch` | Refuse native initialization and deny native-dependent operations |
| `4` | `Unauthorized` | Deny; preserve fail-closed authority state |
| `5` | `PolicyDenied` | Deny; no effect is executed |
| `6` | `ApprovalRequired` | Return through the C# approval flow; no effect is executed |
| `7` | `Cancelled` | Treat the operation as cancelled only after a terminal state is confirmed |
| `8` | `Timeout` | Return a bounded failure to the caller; do not assume cancellation or completion |
| `9` | `Unavailable` | Fail closed for security-dependent work; use a verified fallback only where explicitly allowed |
| `10` | `BufferTooSmall` | Re-query size, validate the bound, and retry with an adequate buffer; never allocate an unbounded buffer |
| `11` | `InvalidUtf8` | Reject the payload; do not substitute lossy text |
| `12` | `PanicContained` | Fail and poison the affected operation/engine; do not retry automatically |
| `13` | `Internal` | Deny/fail closed and emit a redacted diagnostic |
| `14` | `ResourceExhausted` | Reject/backpressure; do not retry in a tight loop |
| `15` | `EnginePoisoned` | Fail closed and recreate the engine through managed composition; do not retry against it |
| `16` | `InvalidState` | Reject the transition; do not reinterpret or retry without a new valid state |

Rules:

- Unknown nonzero status codes map to `Internal` and deny.
- Error messages are redacted, bounded, and optional.
- Errors must not contain secrets, raw private paths, provider responses, panic payloads, or Rust type names that expose implementation detail.
- C# maps native statuses to the existing `Result`/exception style at the adapter boundary.
- Security-relevant failures remain fail-closed even if a message is unavailable.
- A wait timeout is not proof that the operation stopped. The operation remains nonterminal until completion, cancellation acknowledgement, or its own deadline; the adapter must still poll/destroy it safely.
- No failed operation may be retried automatically if it could have produced an external effect.
- A failed status with an error handle transfers exactly one owned error handle to the caller. A success status must return error handle `0`; a status that requires an error object must not return `0`. `PanicContained`, `EnginePoisoned`, and `ResourceExhausted` use fixed status-only failures with error handle `0` and a managed-generated redacted message so containment does not require allocation. Unknown codes deny and likewise use a managed-generated redacted error.
- An operation owns its internal result until retrieval transfers a result handle. Result and error handles are single-consumer by default; concurrent reads require a documented synchronized wrapper in the adapter, not concurrent native reads.
- Result/error handle values are valid only for their documented terminal operation and until destroyed; expiry, engine shutdown, or a second retrieval invalidates them according to the frozen header. The adapter must not free an error handle that it does not own.

### 6.7 Panic containment and profiles

Rust panics must never unwind across a C ABI boundary.

Required design:

1. Every exported entry point is wrapped in a panic-containment boundary such as `catch_unwind`; no user-controlled or fallible work runs outside it except the allocation-free, panic-free preflight functions.
2. A panic is converted to `PanicContained` or `Internal`, and the affected engine/operation is poisoned. A poisoned engine rejects subsequent work with `EnginePoisoned`.
3. One initializer, called once under a process-wide synchronization lock, owns the Rust panic hook. The production hook suppresses the default payload/source output and emits at most a fixed redacted event code. It must not acquire the FFI locks, allocate, call C#, or reenter the diagnostic queue. Test hooks must be explicitly scoped/restored under the same lock; parallel tests must not race global hook replacement.
4. No panic payload is sent to C#, stderr, event logs, or files.
5. Ordinary panics are contained; double panic, abort, stack overflow, access violation, or fatal runtime failure may still terminate the process and must be handled by process-level crash recovery.
6. Tests deliberately trigger panics only in an isolated test build/harness and prove the host remains alive or fails closed as designed.
7. The FFI crate pins Rust 2024 and uses `#[unsafe(no_mangle)] extern "C"` exports with a safety comment. Export/link attributes and every `unsafe` block require explicit review.

`panic = "unwind"` is mandatory for the development, test, and Release profiles of the in-process DLL. Release CI must reject abort overrides and run the panic harness against the actual Release DLL. If a future sidecar design chooses process abort, that is a separate reliability/isolation decision.

| Profile | Permitted use | Required behavior |
|---|---|---|
| Development/test | CI and local differential tests | Explicit runtime validation and assertions may add diagnostics, but security/ownership checks must not depend on them |
| Release | Only shipped profile | All ABI, bounds, UTF-8, status, and ownership checks are runtime checks; debug assertions and debug-only overflow behavior are not a safety control |

Arithmetic at the FFI boundary uses checked operations in both profiles. Any intentional wrapping arithmetic is localized and documented; release overflow-checks may be enabled as defense in depth, never used as the sole validation.

### 6.8 Thread safety

- The engine handle is designed for concurrent calls; internal state uses Rust synchronization primitives.
- No `static mut`, unchecked global mutable state, or unlocked cross-thread mutation is permitted.
- Locks must not be held across an FFI return, await point, host call, or cancellation wait.
- C# may call engine operations concurrently; operation-result consumption follows the documented single-consumer or synchronized rule.
- The WPF Dispatcher must never block on `aeron_operation_wait`.
- Rust thread-pool size and queue bounds are configuration, not unbounded defaults. Phase 1 defaults are at most 8 native workers, 256 queued operations per engine, and 64 nonblocking managed polls per 1 ms scheduler tick.
- Rust state transitions use atomic compare/exchange or a mutex with a documented lock order. Poisoning and cancellation are terminal once published; no late completion may change them.
- Native worker threads are owned by the engine and joined during shutdown. A worker must check cancellation at bounded checkpoints and may not hold a lock while calling host code or waiting for another operation.

### 6.9 Asynchronous operations and cancellation

The initial FFI will not use Rust async functions directly and will not require callbacks into C#.

Recommended operation model:

1. `aeron_operation_start(...)` validates inputs and returns an operation handle quickly.
2. `aeron_operation_poll(...)` returns `Queued`, `Running`, or a terminal state without blocking.
3. `aeron_operation_wait(handle, timeout_ms)` provides a bounded blocking wait for non-UI callers.
4. `aeron_operation_cancel(handle)` requests cooperative cancellation and is idempotent.
5. Proposed state wire values are `Queued = 0`, `Running = 1`, `Succeeded = 2`, `Failed = 3`, `Cancelled = 4`, and `TimedOut = 5`; unknown values fail closed.
6. Terminal states are immutable: `Succeeded`, `Failed`, `Cancelled`, or `TimedOut`.
7. Result retrieval is valid only for the documented terminal state.
8. Engine shutdown stops accepting work, cancels operations, waits for a bounded grace period, and then fails closed if work does not terminate. `aeron_engine_shutdown` initiates it and `aeron_engine_shutdown_poll` reports nonblocking terminal readiness; managed code must not infer completion from initiation.

C# exposes these operations as `Task`-based APIs through a single bounded managed bridge scheduler, not one blocked thread-pool thread or `Task.Run` per operation. A shared 1 ms timer serializes up to 64 short, nonblocking poll calls per tick over the active-operation set; a full 1,024-operation sweep therefore takes at most 16 ms of scheduler ticks, and callbacks never block the Dispatcher or thread pool. The bridge has at most 1,024 waiting operations and a bounded completion queue. When full, it stops polling new work, applies native backpressure, and surfaces `ResourceExhausted`; it does not create unbounded tasks. The native blocking wait export is reserved for non-UI diagnostics/tests, not the production async bridge. A future Windows event-handle wait bridge may be added only if benchmarks justify it and the frozen ABI supports it.

Cancellation is cooperative; Rust must not forcibly terminate threads. Cancellation acknowledgement wins over normal completion after the cancellation request is accepted, while a terminal success remains terminal. A caller cancellation token cannot erase an already-running native operation: the managed task reaches a terminal state only after native terminal acknowledgement or deadline-driven failure, and the operation handle remains owned until safely released. Native deadlines use a monotonic clock, not caller-supplied absolute timestamps.

The adapter integrates with the existing `AppLifecycleCoordinator` root cancellation and LIFO shutdown hooks. Native shutdown is registered as an explicit hook and executes before logger, security, and composition teardown. Its total managed budget is 4.5 seconds, below the existing 5-second per-hook timeout; finalization is not the shutdown mechanism.

### 6.10 Logging and diagnostics

- Rust core logic has no direct file logger in the initial design.
- Rust emits bounded structured diagnostic records with fixed event codes and redacted fields.
- C# drains those records through `aeron_diagnostics_drain` or an attached operation result, then forwards them through the existing redacting logger and audit-aware diagnostics. `aeron_diagnostics_drain(engine_handle, caller_buffer, capacity, out_record_count)` copies a bounded batch without transferring ownership, returns `BufferTooSmall` when necessary, and drops the oldest records after the §6.13 queue bound. It must not block, allocate unbounded memory, or invoke callbacks.
- No secrets, credentials, tokens, raw private paths, provider payloads, or unrestricted user text may enter any native diagnostic/error field. Only fixed event codes, bounded operation correlation IDs, fixed enum categories, sizes, and timings are permitted.
- Native panic/crash output must not bypass redaction.
- Debug logs are off in Release unless explicitly enabled for an approved diagnostic session.
- Crash dumps and native stderr are disabled by default because they may contain private data; any dump collection requires an Owner-approved retention and access policy.
- Debug-only diagnostics are not shipped by default. Any approved diagnostic mode must retain the structural field allowlist, bounds, and no-panic-payload rules.

### 6.11 Safe shutdown and resource cleanup

Shutdown order and deadlines:

1. Atomically stop accepting new operations.
2. Signal cancellation to all active operations and close the managed bridge to new submissions.
3. Wait up to 3 seconds for native terminal acknowledgement using nonblocking polls.
4. At the deadline, mark unresolved operations failed/`ResourceExhausted` or `Timeout`, deny further use of the engine, and keep handles owned until native release is proven. Do not claim success or forcibly free a running operation. The native implementation must guarantee worker checkpoint termination within this bound for Phase 1 workloads.
5. Within the remaining managed hook budget, drain at most the bounded redacted diagnostic queue through C# before the logger is disposed; records still dropped are counted and reported without payloads.
6. Destroy operation/result/error handles in the §6.4 order and release managed buffers.
7. Join native workers, destroy the engine handle, and complete the managed hook within 4.5 seconds. If terminal acknowledgement or safe release is not proven by then, do not forcibly free handles, destroy the engine, or unload the DLL; leave resources owned for process exit and report a redacted lifecycle failure.
8. Keep the DLL loaded until process exit in the initial design; do not dynamically unload it while managed callers or finalizers may still exist.

The managed adapter must tolerate partial initialization, missing DLLs, failed handshake, and repeated `Dispose` calls without leaking handles or leaving security-dependent operations enabled. A failure to complete native shutdown is logged as a redacted lifecycle failure and leaves the host in a denied/failed state; managed `AppDomain.UnhandledException` handlers do not provide native crash containment.

### 6.12 In-process trust boundary and native crash recovery

The Rust DLL is trusted, first-party, reviewed, and provenance-verified code. It shares the desktop process address space, Windows identity, and privileges with C# M2; it is **not** an OS sandbox. Safe Rust does not make raw-pointer FFI incorruptible, and a native memory-safety defect can corrupt managed state or terminate the process.

Untrusted agents, plugins, model-generated native code, and third-party native modules must not be loaded into this process on the assumption that M2 contains them. Any hostile or potentially hostile agent execution requires a separately approved process boundary with a restricted token/AppContainer or equivalent OS isolation. C# M2 remains the only authority root.

A native access violation, abort, stack overflow, double panic, or fatal runtime fault may bypass managed exception handling. The desktop host must use OS-level process supervision and Windows crash reporting that records only fixed redacted metadata. On abnormal exit, restart is fail-closed: native-dependent features remain disabled until loader trust/version preflight succeeds again, pending work is not presumed complete, and M2 re-establishes session/audit state through its existing authority. Crash dumps remain off by default. These controls limit recovery exposure; they do not turn the in-process DLL into an isolation boundary.

### 6.13 Normative native limits and backpressure

These are proposed Phase 1 defaults to freeze in the ABI header. They are measurable design limits, not implemented enforcement. Any increase requires a reviewed ABI/limits decision and exhaustion tests.

| Resource | Phase 1 limit / rule |
|---|---|
| Single input buffer | 1 MiB (1,048,576 bytes) per call; reject larger before allocation |
| Single output/result buffer | 64 MiB (67,108,864 bytes) per operation; size query must report a value within this bound |
| Aggregate native result storage | 128 MiB per engine and 256 MiB per process; reject/backpressure before exceeding the cap |
| Single UTF-8 field | 1,048,576 bytes; validate length and encoding before conversion |
| Live engines | 4 per process |
| Live operations | 1,024 per engine and 4,096 per process |
| Queued operations | 256 per engine; reject with `ResourceExhausted` when full |
| Results/errors | At most 1,024 live handles of each kind per engine; caller must destroy after consumption |
| Native workers | 8 per engine; no unbounded spawning |
| Managed waiting operations | 1,024 per bridge; bounded completion queue of 1,024 entries |
| Diagnostic queue | 4,096 records per engine; at most 512 bytes per record; drop-oldest with a fixed overflow event/counter |
| Diagnostic drain | Copies at most 64 records or the caller capacity per call; never blocks |
| Operation cooperative deadline | 30 seconds default; caller may request a shorter bounded deadline |
| Cancellation acknowledgement | At most 2 seconds under Phase 1 workloads |
| Native shutdown grace | 3 seconds; managed lifecycle hook total at most 4.5 seconds |
| Handle generations | 32-bit nonzero generation and 28-bit nonzero slot index; exhaustion permanently closes the affected table |

Rust must independently validate null/alignment rules, checked address-range plus length arithmetic, maximum lengths, UTF-8, handle kind/generation, table capacity, queue capacity, allocation size, aggregate storage, and checked integer conversion before dereference or allocation. It must never trust managed validation or cast a `u64` length to a narrower type unchecked. The managed caller must still guarantee a readable range for the entire call; no native length check can make an arbitrary invalid pointer safe. Managed code must enforce the same limits before pinning/marshaling. Exhaustion produces bounded status/backpressure, never a tight retry loop or process-wide allocation failure.

### 6.14 Secure native loading and deployment

The managed loader performs this sequence before any engine operation:

1. Construct the expected full path under `AppContext.BaseDirectory` using the canonical `aeron_core_ffi.dll` name; never search the current directory, user temp, registry, or PATH.
2. Resolve the assembly-relative trusted manifest entry containing the approved DLL SHA-256, architecture, ABI/API/limits versions, and dependent native DLL hashes. The app directory must be protected by Windows ACLs against standard-user modification; administrative replacement requires reinstall/update and a new approved manifest.
3. Compute and compare the file hash before load; record the canonical path/hash without secrets. Authenticode signing/provenance verification through `WinVerifyTrust` or an approved equivalent is required for release candidates and must match the approved publisher; local development may use an explicit test-only trust configuration, never a production bypass.
4. Call `NativeLibrary.Load` on that verified full path and register the per-assembly `DllImportResolver` before first `LibraryImport` use, returning that exact loaded handle. No implicit fallback probing is allowed after verification failure.
5. Verify PE `AMD64` architecture and preflight every required export with `NativeLibrary.TryGetExport`.
6. Call the no-fail scalar ABI/API/limits handshakes and reject any mismatch before creating an engine.
7. Load only the app-local dependency set. Full-path loading of the top-level DLL does not prevent Windows dependent-DLL search; all non-system dependencies must be app-local, hash-verified, and inventoried. A test runner uses a test-only resolver/artifact path and never changes production search rules.

Missing, wrong-architecture, hash-mismatched, unsigned/untrusted release, stale-loaded, export-incomplete, or version-incompatible components fail closed with a redacted diagnostic. Tests must cover each case, including a substituted app-local DLL and dependent-DLL substitution. The loader must detect an unexpected already-loaded module rather than assume its identity. .NET 10 single-file/publish probing must be verified if that deployment mode is proposed; the initial design requires an installed app-local layout with an explicit test/publish copy step.

---

## 7. Security architecture and authority flow

### 7.1 Authority remains in C# M2

The Rust engine is a **bounded delegate**, not an authority root. It cannot:

- mint Owner sessions;
- grant or revoke permissions;
- approve its own requests;
- alter policy versions;
- mark audit records healthy;
- clear emergency stop;
- treat a Windows SID as authentication;
- infer approval from agent output or model text.

The existing C# M2 kernel remains the source of truth for identity, capabilities, approvals, audit integrity, and preemption.

### 7.2 Required action flow for Rust-originated work

```text
Rust engine/agent
    -> typed ActionRequest + correlation ID
    -> C# M2 identity/policy/approval boundary
    -> explicit Owner approval when required
    -> C# audit + immediate pre-execution revalidation
    -> C# EffectRequest execution or approved host adapter
    -> redacted result returned to Rust
```

During Phases 1–4, Rust normally stops at a **plan/result**. It does not execute the effect. This preserves the existing `ActionDispatcher` as the only consequential side-effect gateway.

If a later phase requires Rust to perform a performance-critical local operation, the operation must be classified and approved first. The default remains host-mediated execution. Any direct native effect path requires a new security review and ADR amendment.

### 7.3 Permit and capability handling

- Capabilities are typed inputs validated by C#, not permissions Rust can invent.
- Approval/permit references are opaque, expiring, operation-bound, and single-use.
- Rust must treat missing, stale, mismatched, cancelled, preempted, or unknown permit state as denial.
- Rust must return an `EffectRequest` rather than execute when permit validation belongs to C#.
- Policy/version changes invalidate pending work.
- No raw Owner evidence or credential material crosses the FFI boundary.

### 7.4 M2 migration prohibition

No M2 security component is a Phase 3 or early Phase 4 migration candidate. In particular, do not migrate:

- `IdentityAuthority` or Owner factor policy;
- `SecurityPolicyEvaluator`, `PolicyDecisionEngine`, or `OwnerAuthorityGuard`;
- `ApprovalEngine`, `DurableApprovalStore`, or operation binding;
- `DurableAuditLedger` or checkpoint stores;
- `PreemptionState` or permission administration;
- `WindowsCredentialVault`, DPAPI, or Windows account identity;
- redaction or configuration policy validators.

A future security migration requires the relevant D2 decisions, an ABI/security design, compatibility evidence, and explicit Owner authorization.

---

## 8. Required engineering decisions and recommendations

| Decision | Recommended approach | Trade-off / rationale |
|---|---|---|
| **Crate and module architecture** | Start with `aeron-ffi` + `aeron-core`; add `aeron-runtime` and `aeron-agents` only in later phases | Avoids premature crates; keeps unsafe code and business logic separate |
| **Native packaging** | App-local `cdylib` named `aeron_core_ffi.dll`, built for `x86_64-pc-windows-msvc` | Simple Windows deployment; no registry, system PATH, or global installation |
| **ABI** | C ABI with `repr(C)`, fixed-width integers, UTF-8 slices, numeric opaque handles | Smallest stable contract; avoids C++/COM/Rust type coupling |
| **ABI versioning** | Explicit major/minor/patch handshake; breaking changes require a major bump; matched managed/native pair | Prevents silent incompatibility and supports controlled rollout |
| **Error propagation** | Stable status code + per-operation redacted error handle; no global last error | Thread-safe, async-safe, and secret-safe |
| **Memory ownership** | Caller-owned pinned input; Rust-owned result handles; two-call size/copy output; explicit destroy | Avoids cross-allocator frees and retained pointers |
| **Threading** | Concurrent engine handle, synchronized internals, no locks across FFI/await, bounded workers | Uses Rust concurrency without introducing deadlocks or UI-thread blocking |
| **Async operations** | Operation handles with poll/wait/cancel; no callbacks in the initial ABI | Simplifies lifetime and thread-affinity reasoning; can optimize later |
| **Cancellation** | Cooperative, idempotent, terminal-state based; bounded shutdown | Forced thread termination is unsafe and unreliable |
| **Panic handling** | `catch_unwind` at every export, redacted panic hook, poison affected state | Contains ordinary panics without hiding catastrophic process failures |
| **Logging** | Rust emits redacted structured records; C# remains log sink/redactor | Preserves C-12 and existing logging behavior |
| **Testing** | Rust unit/property tests + C# FFI contract tests + differential tests + stress/crash/security tests | Native boundaries require proof beyond normal managed unit tests |
| **Windows build** | Pin Rust toolchain and MSVC target; Release build with warnings denied; app-local output | Matches AERON's Windows x64 baseline and avoids MinGW runtime surprises |
| **Dependencies** | Minimal crates, committed `Cargo.lock`, pinned toolchain, licence/vulnerability review, SBOM/hash manifest | Controls supply-chain and ₹0 operational risk |
| **CI** | Add Rust format/clippy/test/build/ABI checks without weakening existing .NET/security/render/T9 gates | Rust evidence becomes cumulative, not a replacement |
| **Performance claims** | Benchmark against the C# baseline before and after each migration | Rust is not assumed faster; evidence decides |

### 8.1 Managed interop implementation recommendation

When authorized, introduce a dedicated managed project such as `Aeron.Core.Interop`:

- `AllowUnsafeBlocks=true` only where the source-generated marshaller requires it;
- `LibraryImport` partial classes and static partial methods with exact signatures; use the platform-default Windows x64 C convention or an explicit `UnmanagedCallConvAttribute` where needed (`LibraryImportAttribute` has no `CallingConvention` property);
- `SafeHandle` derivatives for engine, operation, result, and error handles;
- no handwritten pointer arithmetic outside the adapter;
- no direct native references from `Aeron.Desktop` or `Aeron.Security`;
- a loader that resolves the DLL from `AppContext.BaseDirectory`, never the current working directory or system PATH;
- test-only resolver support for CI artifact paths;
- explicit status mapping and `Task`-based asynchronous APIs.

### 8.2 Rust implementation recommendation

When authorized:

- Use a pinned `rust-toolchain.toml` and committed `Cargo.lock`.
- Build only the Windows MSVC target for product CI.
- Apply `#![forbid(unsafe_code)]` to `aeron-core`, `aeron-runtime`, and `aeron-agents`.
- Permit `unsafe` only in `aeron-ffi` and audited platform adapters.
- Use `#[unsafe(no_mangle)] extern "C"` exports with a reviewed export list.
- Add compile-time ABI size/alignment checks.
- Keep `aeron-core` free of Windows API, network, database, WPF, and secret-storage dependencies.
- Prefer standard-library synchronization and data structures until a measured need justifies a crate.

### 8.3 Initial authoritative ABI inventory

The versioned C header must freeze the exact signatures and ownership annotations for at least this initial export set. The names below are the required preflight inventory, not implemented symbols:

| Export | Contract |
|---|---|
| `aeron_ffi_abi_version` | No-fail scalar `uint32_t`, no allocation/panic |
| `aeron_ffi_api_version` | No-fail scalar `uint32_t`, no allocation/panic |
| `aeron_ffi_limits_version` | No-fail scalar `uint32_t`, no allocation/panic |
| `aeron_engine_create` | Bounded config slice; returns one owned engine handle or status/error |
| `aeron_engine_destroy` | Single owned engine handle; §6.4 ordering and idempotency rules |
| `aeron_engine_shutdown` | Idempotent nonblocking shutdown initiation; returns `OK` when accepted or `InvalidState` for an incompatible state |
| `aeron_engine_shutdown_poll` | Nonblocking scalar shutdown state using the frozen state wire values; terminal success only after workers join and the engine is ready for ordered child-handle destruction |
| `aeron_operation_start` | Bounded input; returns one owned operation handle; queue backpressure |
| `aeron_operation_poll` | Nonblocking state/status query; no blocking wait |
| `aeron_operation_wait` | Bounded blocking wait for non-UI diagnostics/tests only |
| `aeron_operation_cancel` | Idempotent cooperative cancellation request |
| `aeron_operation_get_result` | Valid only for terminal success; transfers exactly one owned result handle, or `InvalidState` if already retrieved |
| `aeron_operation_get_error` | Valid only for documented terminal failure; transfers exactly one owned error handle, or `InvalidState` if already retrieved |
| `aeron_operation_destroy` | Single owned operation handle after terminal/release |
| `aeron_result_get_size` / `aeron_result_copy` | Two-call bounded retrieval; single consumer |
| `aeron_result_destroy` | Idempotent managed disposal; first native destroy releases exactly once |
| `aeron_error_get_message_size` / `aeron_error_copy_message` | Bounded UTF-8 retrieval; single consumer |
| `aeron_error_destroy` | Idempotent managed disposal; first native destroy releases exactly once |
| `aeron_diagnostics_drain` | Bounded nonblocking copy/drop behavior defined in §6.10 |

Every non-version export returns a stable status and obeys the handle, bounds, error-ownership, panic, and thread-safety rules in §6; the three version exports return only their frozen scalar values. CI compares the compiled export table with this inventory, rejects missing or unexpected exports, and runs Rust/C/C# ABI conformance tests. The exact C header and C# definitions must be reviewed together; no implementation may substitute illustrative signatures from this ADR for that reviewed contract.

---

## 9. Phased migration roadmap

No phase below is authorized by this document. Each phase begins only after the prior exit gate is met and the Owner explicitly authorizes the work package.

### Phase 0 — Architecture specification

**Purpose:** Formalize responsibilities, boundaries, FFI contracts, and security rules.

**Work:**

- Accept this ADR and resolve any Owner changes to the responsibility matrix.
- Freeze the initial ABI scope, versioning policy, handle model, error model, and shutdown semantics.
- Record benchmark and acceptance budgets for the first candidate module.
- Assign owners for native build, security review, and release provenance.
- Reconcile forward-looking architecture documentation in a separate authorized change.

**Exit gate:**

- Owner accepts the target architecture and Phase 1 scope.
- No source, project, test, workflow, package, or policy change has been made merely by accepting the specification.

**Current status:** This document prepares Phase 0. Implementation has not started.

### Phase 1 — Interoperability foundation

**Purpose:** First complete the design artifacts in §12.1; only after separate implementation authorization, build the minimum Rust DLL contract and managed interface without replacing existing functionality.

**Design work (documentation/design only until separately authorized):**

- Freeze the versioned C header, C# layout definitions, exact export inventory, scalar handshakes, status/error ownership, limits, and lifecycle diagrams.
- Select and record the exact Rust/MSVC toolchain, verify and record the static-CRT decision, managed/native project names, CI job design, dependency tooling, security reviewer, and release provenance policy.
- Approve numeric per-module benchmark and regression budgets before any performance-driven migration.
- Obtain separate authorization for implementation and for the minimum `BLUEPRINT.md` reconciliation described in §2.5.

**Implementation work after authorization:**

- Create the initial Rust workspace and managed interop project.
- Implement version handshake, handle table, status/error objects, buffer rules, and safe disposal.
- Implement operation start/poll/wait/cancel scaffolding and bounded diagnostic drain.
- Add `SafeHandle` and `LibraryImport` adapter code.
- Add secure app-local DLL loading, export preflight, trust/hash checks, and mismatch refusal.
- Update architecture tests explicitly for the new managed project while preserving all existing invariants.
- Add Rust and managed interop CI jobs and package the approved CRT/dependency set.

**Non-goals:**

- No production feature migration.
- No M2 security migration.
- No authentication, memory, or tool activation.
- No OmniRoute or provider integration.

**Exit gate:**

- Every design-completion item in §12.1 is approved and every implementation-acceptance item in §12.2 has objective evidence on Windows x64.
- Version mismatch, missing DLL, invalid handle, buffer sizing, cancellation, and disposal tests pass on Windows x64.
- Existing .NET CI, security tests, renders, and T9 script tests remain green.

### Phase 2 — Proof of interoperability

**Purpose:** Demonstrate the boundary in an isolated, non-production harness.

**Demonstration scope:**

- ABI/API version handshake;
- UTF-8 and binary buffer round trip;
- invalid argument and unknown status handling;
- operation start, poll, bounded wait, cancellation, and result retrieval;
- deliberate panic containment in a test build;
- repeated create/destroy and stale-handle rejection;
- concurrent calls without data races, deadlocks, or leaked handles;
- clean shutdown with active work.

**Exit gate:**

- All demonstration tests pass on Windows 11 x64.
- No panic crosses the C ABI boundary.
- No raw secret or private path appears in diagnostics.
- A 100,000-cycle handle create/destroy stress run reports zero leaked live handles.
- The harness is not wired into production composition.

### Phase 3 — Optional parity exercise, not a production migration

`OsBaselineEvaluator.EvaluateHost` in `src/Aeron.Infrastructure/SystemServices.cs` **remains in C#**. The independent review correctly found no engineering benefit in moving this rare, non-performance-critical Windows integration operation into Rust. It is not the recommended first production migration.

An optional parity harness may compare a separately implemented Rust calculation of host-facts decision flags with the C# reference. Such an experiment is not required for Phase 1 or Phase 2 acceptance and must be:

- separate from production composition and default-off;
- exposed only through a test/development harness, with C# retaining all Windows OS queries, argument validation, exceptions, `OsBaselineReport` construction, summary formatting, and production behavior;
- composed, if a managed `IOsBaselineEvaluator` adapter is needed, in `Aeron.Core`/`Aeron.Core.Interop`, never inside `Aeron.Infrastructure`;
- incapable of changing the minimum Windows baseline or any security invariant;
- justified as interoperability learning, not performance or production value.

A production migration of this function requires new documented engineering-benefit evidence and separate authorization. No such evidence exists today.

**Exit gate for the optional parity harness, if authorized:**

- Differential tests match the C# reference for valid-input non-Windows, 32-bit, below-minimum, exact-minimum, above-minimum, and generated boundary cases.
- Managed validation tests preserve the current exceptions for null/whitespace release and minimum build below 26200 in C#.
- Production composition and tests do not reference the Rust parity path.
- Existing tests remain green.

The first actual production migration must instead be selected from the benefit-gated Core candidates in §4.1 and approved in a module-specific design/acceptance record.

**Candidates explicitly deferred:**

- `CoreEventBus`: callback/delegate lifetime across FFI makes it a poor first migration.
- `AppLifecycleCoordinator`: too central and lifecycle-sensitive.
- M2 security components: prohibited until their decisions and gates are resolved.
- Memory scoring/retrieval: production memory is disabled and D2-11/Track A remain open.
- SQLite, DPAPI, ACL, tray, and WPF components: remain C# Windows integration.
- `OsBaselineEvaluator.EvaluateHost`: remains C# production code; optional default-off parity only.

### Phase 4 — Rust Core expansion

**Purpose:** Migrate appropriate engine responsibilities one module at a time.

**Selection criteria:**

- platform-neutral or pure enough for a narrow contract;
- measurable performance, reliability, or concurrency benefit;
- no unresolved security authority dependency;
- tractable differential/property tests;
- reversible C# fallback.

**Possible future candidates, not commitments:**

- pure document preparation/chunking, intent classification, relevance/extraction rules, and numeric retrieval scoring from the existing memory prototype, only after D2-11/Track A and the §4.1 benefit gate are satisfied;
- deterministic prioritization calculations after the relevant U-3 rules are approved;
- scheduling calculations after U-4 rules are approved;
- retrieval scoring only after D2-11 and memory-safety work are resolved;
- bounded queues, message routing, and runtime primitives with measured benefit.

**Exit gate for every module:**

- C# baseline captured;
- parity/property tests pass;
- FFI ownership and stress tests pass;
- cancellation/failure/panic behavior is documented and tested;
- benchmark meets the pre-approved budget;
- M2 authority tests remain unchanged and green;
- rollback path is proven.

### Phase 5 — Agent orchestration

**Purpose:** Introduce Rust-based agent coordination while preserving M2 authorization boundaries.

**Work after authorization:**

- Implement bounded agent runtime, message routing, scheduling, and lifecycle in Rust.
- Keep identity, permissions, approvals, audit, and preemption in C# M2.
- Route every consequential action through the host-mediated `EffectRequest` flow.
- Add revocation, cancellation, stale-session, malformed-message, and no-self-elevation tests.
- Resolve D2-03/D2-04/D2-08/D2-09 dependencies before claiming device trust, OS isolation, cross-process approval separation, or comprehensive emergency containment.

**Exit gate:**

- No agent can approve, self-grant, bypass Core, or execute a consequential effect without C# authorization.
- Owner preemption and revocation propagate to Rust-coordinated work.
- Full security and regression suites pass.
- Owner accepts the agent-runtime evidence.

### Phase 6 — Optimization and stabilization

**Purpose:** Prove performance, Windows compatibility, crash behavior, and release readiness.

**Work:**

- Benchmark p50/p95/p99 latency, throughput, allocations, CPU, memory, and startup/shutdown cost against C# baselines.
- Run soak, concurrency, cancellation, panic, native crash, and recovery tests.
- Verify clean install/run on Windows 11 25H2 Build 26200+ x64 and the supported APEX profile.
- Verify DLL loading from the installed app directory only.
- Produce DLL/package SHA-256 manifests, dependency inventory/SBOM, and build provenance.
- Define crash-dump policy and redacted diagnostics.
- Integrate native artifacts into installer and release processes.
- Complete adversarial review and Owner acceptance.

**Exit gate:**

- All CI and objective gates in §12 pass.
- No unexplained performance regression remains.
- No unresolved critical/high security finding remains.
- Release artifacts are reproducible to the approved provenance level and signed when the M11 signing decision is implemented.
- Owner authorizes release; no tag/release is created by this ADR.

---

## 10. Testing strategy

### 10.1 Rust tests

- Unit tests for all pure domain logic.
- Property-based tests for canonicalization, bounds, enums, and state transitions where applicable.
- Concurrency tests for handle table, operation state, cancellation, and shutdown.
- Panic-containment tests in an isolated test configuration.
- `cargo fmt --check`, `cargo clippy -- -D warnings`, and `cargo test` in CI.

### 10.2 Managed FFI tests

- ABI/API version handshake and mismatch refusal.
- Struct size/alignment and enum discriminant checks.
- UTF-8, embedded NUL, invalid UTF-8, empty, oversized, and buffer-too-small cases.
- Handle creation, destruction, double dispose, stale generation, and invalid handle.
- Error-code mapping and unknown-code denial.
- Operation poll/wait/cancel/timeout/result lifetime.
- Concurrent calls and `SafeHandle` lifetime.
- Missing DLL, wrong architecture, corrupt DLL, and app-directory loading.
- No secret/private-path leakage in errors or logs.

### 10.3 Differential and regression tests

- C# reference versus Rust output for every migrated pure function.
- Generated boundary cases and randomized inputs.
- Documented floating-point tolerance only where exact bit parity is not required; Phase 3's recommended candidate uses integer/flag decisions.
- Full existing .NET suites remain mandatory.
- Existing security, render, hygiene, and T9 script gates are not replaced by Rust tests.

### 10.4 Stress, crash, and security tests

- Handle leak stress and concurrent create/destroy.
- Cancellation during start, running, result retrieval, and shutdown.
- Panic containment and poisoned-state denial.
- Native process crash recovery with security-dependent operations denied after restart.
- Attempted Rust self-elevation, forged permit, stale approval, audit failure, and preemption tests.
- No direct network/file/tool effect path from Rust in Phases 1–4.

---

## 11. Windows build, packaging, and supply chain

### 11.1 Build integration

When authorized:

- Pin an exact stable Rust toolchain in `rust-toolchain.toml`.
- Use `x86_64-pc-windows-msvc`; do not introduce MinGW runtime dependencies.
- Build Release with warnings denied and `panic = "unwind"`; test development and Release profiles.
- Use the MSVC `+crt-static` CRT policy for the initial DLL so the product does not depend on an unspecified system VC runtime. No C++ object, allocator, or runtime-owned buffer may cross the crate boundary; all native dependencies must be compatible with static linkage. Verify the decision from actual PE imports; any move to dynamic CRT requires a new reviewed packaging decision.
- Commit `Cargo.lock`.
- Inspect imports with `dumpbin /dependents` or equivalent and reject unexpected non-system DLLs.
- Package and hash every app-local dependent DLL with the main DLL; include the complete native set in the SBOM/manifest.
- Smoke-test on a clean Windows 11 x64 VM with no developer toolchain and only the approved runtime prerequisites.
- Produce `aeron_core_ffi.dll` as an app-local artifact next to the managed desktop output or in an explicitly documented native subdirectory.
- Resolve the DLL from `AppContext.BaseDirectory`; never from the current working directory, user-writable temp directory, or system PATH.
- Do not dynamically unload the DLL in the initial implementation.

### 11.2 CI requirements

Add, without removing existing gates:

- Rust formatting, Clippy, unit, and integration tests;
- Windows MSVC Release build;
- ABI layout/version tests;
- native artifact/dependency hash manifest and export/ABI conformance checks;
- Release panic containment, resource-limit/fuzz, and clean-Windows load smoke tests;
- managed/native integration tests with DLL copied into both test and publish outputs;
- dependency licence and vulnerability checks;
- benchmark smoke tests;
- existing .NET build/test/publish, security, architecture, hygiene, render, and T9 script gates.

The current architecture test's exact five-source-project list and the CI expectation of exactly five TRX assemblies must be changed only in the same authorized implementation PR that introduces the interop/test projects. The minimum expected shape is six source projects and six test assemblies if one interop source project and one interop test project are added; the exact intentional set must be reviewed and no invariant removed. Test discovery must enumerate the new interop assembly explicitly rather than silently dropping it. Rust jobs are additive and cannot replace managed/security gates.

### 11.3 Dependency and supply-chain management

- Prefer the standard library; add crates only for a documented need.
- No floating git dependencies; pin commit SHA if a git dependency is unavoidable.
- Review licences against AERON's proprietary distribution and ₹0 constraint.
- Pin concrete dependency-audit and licence-check tool versions in the authorized implementation—`cargo audit` and `cargo deny` or approved equivalents—and fail CI on unaccepted vulnerable or incompatible licences. Record explicit reviewed exceptions with an expiry rather than silently allowing them.
- Consider `cargo vendor` for release reproducibility; if vendoring is used, verify vendor hashes against the lockfile and include sources in provenance. Generate the SBOM with `cargo sbom` or an approved equivalent and record that tool's version.
- Record source SHA, toolchain version, target, flags, lockfile hash, every native DLL SHA-256, and the trusted manifest hash.
- Produce an SBOM for release candidates, including transitive crates and native dependencies.
- Compare two clean builds on isolated workers for identical DLL hashes; investigate toolchain/path/time nondeterminism. Reproducibility is a goal to prove, not a guarantee to claim before that comparison.
- Code signing and release provenance align with M11; this ADR does not create or authorize a release.

---

## 12. Objective acceptance criteria

These are proposed objective gates for future authorized phases. They are not claims of current implementation. **Completing §12.1 corrects the design record but does not authorize or make Phase 1 implementation ready.** Phase 1 implementation is ready only when §12.1 is approved, implementation is separately authorized, and every §12.2 item has reproducible evidence.

### 12.1 Phase 1 design-completion checklist

The following artifacts must exist and be reviewed before implementation authorization:

| Area | Required completed design artifact / measurable decision |
|---|---|
| FFI stability | Versioned C header plus matching C# definitions; exact export inventory; scalar ABI/API/limits versions; size/alignment/offset/padding assertions; no Rust-owned types; compatibility and export-drift policy |
| Loading security | Full-path app-local loader sequence; per-assembly resolver; trusted SHA-256/architecture/publisher manifest; required-export preflight; dependent-DLL policy; failure cases; app-directory ACL and Authenticode/release provenance policy |
| Memory ownership | Frozen §6.4 handle bit layout and ownership table; input/output/error lifetime; checked pointer/length rules; numeric §6.13 limits; backpressure and leak/stress acceptance method |
| Panic containment | Mandatory unwind in development and Release; export wrapper pattern; process-global hook owner and test isolation; poison behavior; explicit process-fatal cases and crash recovery |
| Errors | Complete status enum and transition mapping; exact error-handle ownership; single-consumer result/error rules; bounded redacted message schema; unknown-code denial |
| Thread safety | Lock order and state-transition model; worker/queue/connection bounds; `SafeHandle` lifetime rules; poison/cancel publication; proof that no lock spans FFI return, host call, await, or cancellation wait |
| Cancellation | Idempotent request/acknowledgement model; monotonic deadlines; cancellation-vs-completion precedence; 2-second acknowledgement budget; ambiguous-timeout handling |
| Shutdown | Lifecycle-hook registration before logger/security teardown; stop-accept/cancel/3-second grace/drain/destroy order; 4.5-second managed hook budget; unresolved-work denial and idempotent disposal |
| ABI compatibility | Cross-language layout/export/version tests in CI; matched managed/native pair; policy for major/minor/limits changes and old/new DLL refusal |
| Windows x64 integration | Exact `x86_64-pc-windows-msvc` toolchain and MSVC linker inputs; canonical DLL name; installed app-local/test/publish paths; clean-Windows-11 test matrix; no MinGW fallback |
| CI | Additive Windows Rust format/Clippy/test/Release/ABI/export jobs; managed interop tests; explicit six-project/TRX discovery updates; native artifact copy; preservation of all existing gates |
| Dependency packaging | Static-CRT decision and import verification; every dependent DLL hashed/app-local; pinned audit/licence tools; committed lockfile; SBOM/provenance and clean-build comparison plan |
| Security review | Named reviewer; §6.12 threat model; no untrusted in-process code; structural no-secret diagnostics; crash recovery; supply-chain review; no unresolved critical/high finding before authorization |
| Documentation authority | Separate authorized `BLUEPRINT.md` reconciliation proposal matching §2.5; unchanged WPF/.NET/Windows/M2 decisions; no silent supersession |
| Performance budgets | Approved numeric Phase 1 budgets in §12.3 and per-module budgets before any migration; baseline/hardware/sample method and rollback threshold |

### 12.2 Phase 1 implementation-acceptance evidence

After separate authorization, Phase 1 is accepted only when all items below pass on Windows 11 x64 with the actual Release DLL:

1. **FFI/ABI:** C/Rust/C# conformance tests prove every frozen layout, scalar version, signature, enum value, and export. Missing/unexpected exports and major/minor/limits mismatches are refused before engine creation.
2. **Loading:** tests reject missing, corrupt, wrong-architecture, hash-mismatched, untrusted release, export-incomplete, stale/wrong-loaded, and substituted dependent DLLs. A clean install resolves only the approved app-local paths.
3. **Memory/resources:** malformed length/null/UTF-8 tests and fuzzing within valid allocated buffers produce bounded statuses, never undefined behavior or unbounded allocation; invalid foreign pointers remain outside the managed caller's safety contract. Every §6.13 limit has an exhaustion test. A 100,000-cycle create/destroy/concurrent stale-handle stress run finishes with zero live native handles and zero outstanding adapter registrations after deterministic disposal.
4. **Panic:** every export is audited for containment; deliberate test panics return `PanicContained`/`Internal`, poison the engine, emit no payload, and leave the process alive. The actual Release DLL passes; abort overrides are rejected. Documented process-fatal faults trigger redacted crash supervision/fail-closed restart, not a false containment claim.
5. **Errors/results:** all status codes, unknown codes, invalid states, buffer-too-small retries, single-consumer transfer, duplicate destroy, and result/error-after-terminal/after-destroy behavior match the header. No process-global last error exists.
6. **Thread safety:** concurrent create/start/poll/cancel/get/destroy stress tests show no data race, deadlock, torn state, or finalizer/in-flight race. Lock-order review and sanitizer/verifier evidence are recorded where supported.
7. **Cancellation/shutdown:** cancellation at queued/running/result-retrieval/shutdown boundaries is deterministic; acknowledgement is within 2 seconds for Phase 1 workloads; the lifecycle hook completes within 4.5 seconds; unresolved work is denied and no logger/security dependency is used after teardown.
8. **Diagnostics:** canary-secret tests find no secret, raw private path, or panic payload in native stderr, error objects, diagnostic queues/drains, managed logs, crash metadata, or retained buffers. Queue overflow is bounded and counted.
9. **Managed integration:** `LibraryImport` signatures and `SafeHandle` lifetimes are reviewed; the bounded scheduler never blocks the Dispatcher or consumes one thread-pool thread per operation; deterministic `Dispose` is proven and finalization is backstop only.
10. **CI/build:** all Rust and managed interop jobs pass alongside the full existing .NET/security/architecture/hygiene/render/T9 gates. Test/publish outputs contain the exact approved DLL/dependency set and hashes; project and TRX discovery changes are explicit and reviewed.
11. **Packaging/supply chain:** PE import inspection matches the approved static-CRT/dependency policy; clean-VM load succeeds; lockfile, audit/licence results, SBOM, source/toolchain/flags/hash provenance, and clean-build comparison are attached.
12. **Security/governance:** the independent security reviewer signs off on the trust boundary, loading, diagnostics, crash recovery, and dependency set; no critical/high finding is unresolved; `BLUEPRINT.md` reconciliation is separately approved; Owner authorization is recorded. No production feature is enabled.

### 12.3 Cross-cutting module and benchmark gates

Every later native module must also pass §12.2's applicable boundary controls plus:

1. Responsibility and non-responsibilities are documented and it passes the §4.1 candidate gate.
2. A C# baseline/reference and complete differential/property corpus are captured before migration.
3. C ABI contains no Rust-specific types and all layout/ownership tests pass.
4. M2 authority remains in C#; all existing security tests pass unchanged.
5. Cancellation, timeout, shutdown, panic, and fatal-crash behavior is documented and tested.
6. Rollback to the C# implementation is proven with no behavior change when disabled.
7. Benchmark meets the budget approved before migration.
8. Owner acceptance is recorded before production enablement.

Proposed initial benchmark policy, to be approved or replaced numerically before implementation:

| Metric | Phase 1 / migration budget |
|---|---|
| Method | Release builds; 1,000 warm-up iterations; at least 10,000 measured iterations; five repeated runs; fixed documented CPU/Windows/build configuration; report distributions, not only averages |
| Small-call FFI overhead | Excluding native workload, p50 ≤ 1 ms, p95 ≤ 2 ms, p99 ≤ 5 ms |
| Async bridge notification | p95 ≤ 20 ms from native terminal state to managed continuation, excluding operation runtime |
| Cancellation / shutdown | Acknowledgement ≤ 2 s; native grace ≤ 3 s; managed hook ≤ 4.5 s |
| Performance-driven benefit | At least 20% improvement in p95 latency or throughput at equal-or-better p99 versus the C# baseline, unless a different numeric benefit is approved in advance |
| Allocation | At least 20% fewer combined managed+native allocated bytes per operation for a performance/allocator-driven migration; no hidden per-call growth |
| Memory / startup | Steady-state and peak working set no more than 5% above baseline without an approved explicit budget; native initialization ≤ 50 ms for the Phase 1 foundation |
| Regression/stop rule | Any unexplained p99 regression, memory growth across soak runs, missed deadline, or failed parity blocks promotion; rollback is mandatory until investigated |

For a migration justified by determinism, lifecycle control, or invariant enforcement rather than speed, the module design must state that benefit and still meet the no-regression, memory, and latency budgets. Benchmarks are design requirements until measured; no improvement is currently claimed.

### 12.4 Phase gates

| Phase | Objective exit criteria |
|---|---|
| **0 — Architecture specification** | ADR accepted; responsibility matrix, FFI scope, security rules, and Phase 1 authorization recorded |
| **1 — Interoperability foundation** | §12.1 design-completion checklist approved; §12.2 implementation evidence passes on Windows x64; no existing functionality replaced |
| **2 — Proof of interoperability** | Isolated demo passes on Windows x64; Release panic contained; no leaked handles in 100,000-cycle stress; no secrets in diagnostics; not production-wired |
| **3 — Optional parity exercise** | `EvaluateHost` parity, if separately authorized, stays in a default-off test harness; production `EvaluateHost` remains C#; existing CI green |
| **4 — Rust Core expansion** | Every migrated module meets §12.3; M2 tests unchanged/green; benchmark budget met; rollback proven |
| **5 — Agent orchestration** | No self-elevation/self-approval; every consequential action host-mediated; revocation/preemption/cancellation tests pass; relevant D2 dependencies resolved |
| **6 — Optimization and stabilization** | Full CI green; benchmarks stable; crash/soak/Windows compatibility pass; artifact hashes/SBOM/provenance recorded; no unresolved critical/high finding; Owner release acceptance |

### 12.5 Explicit non-claims

This ADR does **not** claim:

- that Rust is faster before benchmarking;
- that a Rust DLL or FFI bridge exists;
- that any C# component has been migrated;
- that M2 is accepted or its open decisions are resolved;
- that Owner authentication, persistent memory, or tool execution is enabled;
- that SQLCipher or any experimental encryption path is production-approved;
- that OmniRoute has been modified or connected;
- that local inference, paid fallback, or a web/localhost UI is permitted;
- that this document authorizes source, project, test, workflow, package, policy, branch, PR, tag, or release changes.

---

## 13. Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| FFI memory/lifetime defect | Process crash, data corruption, security exposure | Opaque handles, generation checks, `SafeHandle`, explicit ownership, stress tests, minimal unsafe surface |
| ABI drift | Load failure or undefined behavior | Version handshake, frozen layouts, major/minor policy, ABI tests, matched app-local pair |
| Panic or fatal native crash | Desktop termination or fail-open restart | Catch ordinary panics, poison state, redacted hook, fail-closed restart, crash tests |
| Deadlock or UI blocking | Unresponsive WPF shell | No locks across FFI/await; operation handles; no Dispatcher waits; bounded workers |
| Cancellation ambiguity | Work continues after Owner stop | Cooperative checkpoints, immutable terminal states, epoch/preemption propagation, shutdown tests |
| Security boundary erosion | Rust bypasses Owner/policy/audit | No direct effects in early phases; C# M2 remains authority; host-mediated `EffectRequest`; security review |
| DLL loading/packaging failure | App fails to start or loads wrong binary | App-local resolution, architecture/version checks, clean-install tests, hash manifest |
| Supply-chain compromise | Native code vulnerability or licence breach | Pinned toolchain/lockfile, minimal dependencies, audits, licence review, SBOM, provenance |
| Performance expectation not met | Migration cost without benefit | C# baseline, per-module benchmark budget, stop/go gate, rollback |
| Debugging complexity | Slower diagnosis across languages | Stable correlation IDs, structured redacted diagnostics, isolated repro harness, native symbols in controlled builds |
| Floating-point divergence | Differential test failures | Prefer integer/flag first migration; define tolerance only where justified |
| Third-party attribution burden | Licence non-compliance | Preserve existing notices; review any ported code/crate; update notices in implementation PR |
| Architecture-test conflict | CI rejects new project/native layout | Explicit reviewed test update; never disable or weaken invariants |
| M2 decisions still open | Security migration blocked | Keep M2 in C#; do not activate auth/memory/tools; resolve D2 entries separately |
| Process isolation later required | In-process DLL cannot contain catastrophic native faults | Evaluate sidecar/IPC under a future ADR if D2-04/reliability evidence requires it |

---

## 14. Dependencies and blocking decisions

| Dependency | Current state | Effect on this plan |
|---|---|---|
| Owner approval of detailed Phase 1 scope | Not recorded | No crate, project, workflow, or source change may begin |
| ADR-TECH-001 Windows/WPF baseline | Confirmed | Remains binding; this ADR does not replace it |
| C-01–C-12 and G1–G4/L0–L3 | Confirmed | Remain binding on both languages |
| M2 BUILD authorization | Recorded for the existing build | Does not authorize Rust security migration or M2 acceptance |
| D2-01-T1/T2 and D2-02 | Open | Owner authentication and recovery remain disabled |
| D2-03/D2-04/D2-07/D2-08/D2-09 | Open | Device trust, OS isolation, independent audit anchor, approval separation, and stop reach remain partial |
| D2-05/D2-06/D2-10/D2-11 and OD-1–OD-8 | Open | Vault, backup, diagnostics policy, and persistent memory remain blocked |
| M1 fresh T9/provenance and R0 governance | Open | Current physical/release evidence remains incomplete |
| Rust/MSVC toolchain pin | Not selected | Must be fixed before Phase 1 implementation |
| Benchmark budgets | Not selected | Must be approved before each performance-driven migration |
| Architecture-test update | Not authorized | Required only when the managed interop project is introduced |
| Windows APEX verification | Available only to Owner/operator | Required for physical compatibility and release evidence |
| M3 provider/OmniRoute allowlist | Not approved | No inference integration is authorized by this ADR |

---

## 15. Consequences

### 15.1 Positive

- Rust becomes the default for new Core-engine and future orchestration responsibilities without discarding WPF or Windows integration.
- A narrow C ABI limits coupling and makes ownership/versioning explicit.
- M2 authority remains centralized in C# during the migration.
- Incremental phases provide rollback and evidence gates.
- Python remains useful for verification without entering the product runtime.
- Performance claims become measurement-driven rather than language-driven.

### 15.2 Negative

- Two runtimes increase build, debugging, packaging, and testing complexity.
- FFI remains an unsafe boundary even when Rust business logic is memory-safe.
- Native crashes can still terminate the process; ordinary panic containment is not full fault isolation.
- ABI compatibility requires discipline and can constrain internal Rust changes.
- Initial migration may not improve performance and must be justified by risk reduction or future value.

### 15.3 Neutral

- Existing C# components remain supported and are not automatically deprecated.
- A future process-isolated Rust sidecar remains possible but would require a separate decision.
- Remote inference architecture and OmniRoute constraints are unchanged.

---

## 16. Conditions that would change this decision

A new ADR or explicit Owner decision is required if:

- WPF is replaced or the desktop UI technology changes;
- Rust becomes the UI or Windows lifecycle owner;
- the primary integration changes from in-process C ABI to process IPC;
- M2 security components are proposed for Rust migration;
- direct Rust network/file/tool effects are proposed;
- local inference, paid fallback, or OmniRoute mutation is proposed;
- a third-party agent framework or runtime dependency is proposed;
- the Windows baseline or `x64` packaging target changes;
- a benchmark shows the hybrid boundary cost outweighs the proposed benefit for a module.

---

## 17. Independent-review finding-to-correction matrix

The source of truth for finding severity and wording is `docs/architecture/ADR-RUST-CORE-TECHNICAL-REVIEW.md`, which is unchanged by this correction. “Design resolved” below means this ADR now specifies the correction; it does not mean implementation evidence exists. Every HIGH item has a resolution, design implication, and objective verification.

### 17.1 HIGH findings

| ID | Resolution and design implication | Objective verification | Status |
|---|---|---|---|
| `R-01` | §6.12 declares trusted first-party in-process code, prohibits untrusted native/agent/plugin code, and requires a separate OS-isolated process for hostile execution. M2 remains the sole authority; native faults are process-wide risks. | Threat-model/security sign-off; architecture review proves no untrusted module load path; process-supervision/fail-closed restart test; §12.2 security gate | Design resolved; implementation evidence pending |
| `R-02` | §6.7 mandates `panic = "unwind"` in development and Release, containment at every export, poisoning, and no abort override. `catch_unwind` cannot contain aborts, stack overflow, access violation, or double panic. | CI rejects abort profiles; actual Release DLL panic harness returns fixed status, emits no payload, and survives; fatal-fault recovery test is separately identified | Design resolved; implementation evidence pending |
| `R-03` | §6.14 fixes full-path app-local loading, per-assembly resolver, SHA-256/architecture/publisher trust, required-export preflight, scalar handshakes, loaded-module identity, and dependent-DLL controls. A path alone is not trust. | Negative tests for missing/corrupt/wrong-arch/hash/substitution/stale-loaded/export/version/dependent-DLL cases; clean-install smoke; §12.2 loading gate | Design resolved; implementation evidence pending |
| `R-04` | §6.13 freezes numeric input/output/UTF-8/handle/queue/worker/diagnostic/deadline limits; §6.5 requires native checked pointer/length/null validation and backpressure. Managed checks are not sufficient. | Boundary/fuzz tests and one exhaustion test per limit; 100,000-cycle leak stress; no unbounded allocation or tight retry; §12.2 memory/resources gate | Design resolved; implementation evidence pending |
| `R-05` | §6.4 freezes the kind-tagged 32-bit-generation/28-bit-slot encoding, separate typed tables, no-wrap exhaustion policy, ownership/destroy-order table, single-consumer results/errors, and `SafeHandle` rules. | Layout/handle tests; stale/wrong-kind/duplicate/concurrent destroy tests; finalizer/in-flight race tests; zero live handles after stress | Design resolved; implementation evidence pending |
| `R-06` | §6.3 and §8.3 make a versioned C header, matching C# layouts, scalar no-fail versions/limits, export inventory, and preflight authoritative. No late symbol/layout surprise is acceptable. | Rust/C/C# layout/offset/padding/signature conformance; compiled export inventory comparison; mismatch refusal before engine creation in CI | Design resolved; implementation evidence pending |
| `R-07` | §6.9 and §6.11 select a bounded shared managed polling scheduler, no per-operation blocked thread, and explicit lifecycle-hook shutdown before logger/security teardown with 2 s cancellation, 3 s grace, and 4.5 s total budgets. | Saturation/backpressure test; Dispatcher responsiveness test; cancellation boundary tests; hook timing and teardown-order test; unresolved-work denial | Design resolved; implementation evidence pending |
| `R-08` | §11.2 defines additive pinned Rust/MSVC CI, ABI/export/Release/panic/fuzz/integration/package tests, native copy to test/publish outputs, and explicit project/TRX discovery updates without weakening gates. | Authorized integration PR shows all old and new jobs green; five-TRX/project-count updates are reviewed; artifact presence/hash and clean-load checks pass | Design resolved; implementation/CI authorization pending |
| `R-09` | §11.1 selects MSVC `+crt-static` for the initial DLL, requires PE import inspection, hashes/packages every dependent DLL, and clean-VM validation. Dynamic CRT would require a new reviewed decision. | `dumpbin /dependents` or equivalent matches manifest; SBOM/hash inventory complete; clean Windows 11 x64 VM loads without developer tools | Design resolved; binary evidence pending |
| `R-10` | §6.7, §6.10, §6.12, and §6.13 impose a structural no-secret field allowlist, no panic payload/native stderr/dumps by default, bounded diagnostic queue/drain, and redacted crash metadata. Downstream redaction is not the first line of defense. | Canary-secret scans across errors, buffers, queues, logs, stderr, panic output, and crash metadata; overflow/drop tests; security sign-off | Design resolved; implementation evidence pending |
| `R-11` | §2.5 identifies the precise `BLUEPRINT.md` §1/§3 conflict and the minimum separately authorized future note. WPF/.NET/Windows/lifecycle/M2 remain C#; only eligible future Core-engine responsibilities default to Rust. `ADR-TECH-001` is not replaced. | Compare the future approved `BLUEPRINT.md` diff against §2.5 scope; governance review confirms no silent override or unrelated change | Future documentation change specified; `BLUEPRINT.md` intentionally unchanged |

### 17.2 All-findings accounting

| ID | Severity | Correction / preserved conclusion | ADR location | Disposition |
|---|---|---|---|---|
| `R-01` | `HIGH` | Trusted in-process boundary and OS-isolation requirement | §6.12, §12 | Design resolved; evidence pending |
| `R-02` | `HIGH` | Mandatory unwind/Release panic strategy and fatal-fault limits | §6.7, §11.1, §12 | Design resolved; evidence pending |
| `R-03` | `HIGH` | Secure full-path loading/preflight/trust/dependency sequence | §6.14, §12 | Design resolved; evidence pending |
| `R-04` | `HIGH` | Native pointer validation, numeric limits, and backpressure | §6.5, §6.13 | Design resolved; evidence pending |
| `R-05` | `HIGH` | Exact handle encoding, ownership graph, and destroy rules | §6.4 | Design resolved; evidence pending |
| `R-06` | `HIGH` | Authoritative header/layout/export/scalar handshake contract | §6.3, §8.3 | Design resolved; evidence pending |
| `R-07` | `HIGH` | Bounded managed async bridge and lifecycle-integrated shutdown | §6.9, §6.11 | Design resolved; evidence pending |
| `R-08` | `HIGH` | Additive Rust CI/build/test/package and explicit gate updates | §11.2, §12.2 | Design resolved; authorization pending |
| `R-09` | `HIGH` | Static-CRT decision, import inspection, and native dependency packaging | §11.1, §11.3 | Design resolved; binary evidence pending |
| `R-10` | `HIGH` | Structural secret-safe diagnostics across all native output paths | §6.7, §6.10–§6.13 | Design resolved; evidence pending |
| `R-11` | `HIGH` | Precise conflict and minimum future `BLUEPRINT.md` reconciliation | §2.5 | Future change specified; file unchanged |
| `R-12` | `MEDIUM` | Corrected `LibraryImport`: no `CallingConvention` property; default x64 or `UnmanagedCallConvAttribute` | §4.2, §8.1 | Corrected |
| `R-13` | `MEDIUM` | Rust 2024, pinned toolchain, `#[unsafe(no_mangle)]` and reviewed unsafe attributes | §4.2, §6.7, §8.2 | Corrected |
| `R-14` | `MEDIUM` | Result/error transfer, single-consumer concurrency, expiry, and destroy ordering | §6.4, §6.6, §8.3 | Design resolved |
| `R-15` | `MEDIUM` | Process-global panic-hook ownership, synchronization, no-payload behavior, and test isolation | §6.7 | Design resolved |
| `R-16` | `MEDIUM` | Development/Release matrix; runtime validation in both; Release-only shipping | §6.7, §11.1 | Corrected |
| `R-17` | `MEDIUM` | `EvaluateHost` remains C#; optional parity is separate/default-off; stronger actual candidates identified | §4.1, §9 Phase 3 | Corrected |
| `R-18` | `MEDIUM` | Infrastructure remains C#; any future contract adapter is composed through Core, not an Infrastructure-to-Rust inversion | §5, §5.1, §9 Phase 3 | Preserved/corrected |
| `R-19` | `MEDIUM` | Pinned audit/licence tooling, lockfile, optional verified vendoring, SBOM/provenance, clean-build comparison | §11.3 | Design resolved; tooling authorization pending |
| `R-20` | `MEDIUM` | Managed unhandled-exception handling is not native crash containment; OS supervision and fail-closed restart defined | §6.11, §6.12 | Design resolved; evidence pending |
| `R-21` | `MEDIUM` | Numeric FFI/latency/allocation/memory/startup/regression budgets and measurement method | §12.3 | Proposed; approval required |
| `R-22` | `LOW` | Canonical `aeron_core_ffi.dll`; Cargo `[lib]` name must match; stale alias removed | §5.2, §6.1, §11.1 | Corrected |
| `R-23` | `LOW` | Scalar packed `uint32_t` ABI/API/limits versions replace illustrative struct return | §6.2, §6.3, §8.3 | Corrected |
| `R-24` | `LOW` | `aeron_diagnostics_drain` added to initial export inventory with bounds/ownership/drop rules | §6.10, §6.13, §8.3 | Corrected |
| `R-25` | `INFORMATIONAL` | C# desktop/Windows/M2 plus Rust Core responsibility division remains technically sound | §4, §5 | Preserved |
| `R-26` | `INFORMATIONAL` | M2 isolation remains intact; `Aeron.Security` cannot reference interop/Rust | §4.3, §5.1, §7 | Preserved |
| `R-27` | `INFORMATIONAL` | No Rust implementation/integration exists; documentation is not implementation | §1, §12.5 | Preserved |
| `R-28` | `INFORMATIONAL` | Existing DPAPI `LibraryImport` in `DpapiDataProtector.cs` remains a valid managed precedent | §8.1, §18 | Preserved |
| `R-29` | `INFORMATIONAL` | Remote-only inference, no credentials to Rust, and OmniRoute restrictions remain intact | §4.3, §7, §12.5 | Preserved |

### 17.3 Unresolved items and readiness statement

The following remain unresolved and prevent an implementation-ready claim:

- exact reviewed C header/C# signatures and any module-specific ABI additions;
- exact Rust/MSVC toolchain and verified static-CRT/dependency artifact set;
- trusted manifest/publisher/signing implementation aligned with M11;
- named security reviewer and completed adversarial review;
- approved benchmark budgets and measured baselines;
- authorized updates to architecture tests, CI, package/publish steps, and `BLUEPRINT.md`;
- Rust/managed source, test, build, and packaging evidence;
- separate Owner implementation authorization and later production/release authorization.

**Readiness:** Phase 1 design corrections are documented. Phase 1 implementation is **not authorized and not yet technically verified/ready**. Correcting this ADR does not close implementation findings, create Rust artifacts, or establish performance, security, or release readiness.

---

## 18. Related records

- `docs/governance/ADR-TECH-001-DOTNET10-WPF.md`
- `docs/architecture/BLUEPRINT.md`
- `docs/architecture/ADR-RUST-CORE-TECHNICAL-REVIEW.md` (independent review; unchanged by this correction)
- `docs/governance/CONSTRAINTS.md`
- `docs/governance/DECISION_LEDGER.md`
- `docs/specifications/M2/M2-DECISION-REGISTER.md`
- `docs/specifications/M2/M2-IMPLEMENTED-ARCHITECTURE.md`
- `docs/specifications/M2/M2-ACCEPTANCE-CRITERIA.md`
- `AERON_OWNER_DECISION_PACK_M1_M2.md` (pre-existing uncommitted document; unchanged by this ADR)
- `src/Aeron.Infrastructure/DpapiDataProtector.cs` (existing managed `LibraryImport` precedent)
- `src/Aeron.Infrastructure/SystemServices.cs` (`OsBaselineEvaluator.EvaluateHost` remains C#)
- `src/Aeron.Infrastructure/Memory/Documents/DocumentIngestion.cs`, `IntentClassifier.cs`, `Scoring.cs`, `MemoryExtractionPolicy.cs`, and `RelevanceGate.cs` (existing future-candidate reference implementations; memory remains disabled)
- `.github/workflows/ci-windows.yml`
- `tests/Aeron.Architecture.Tests/ArchitectureTests.cs`

---

## 19. Final architecture statement

The confirmed target is a **Rust-first hybrid**: C# / WPF for the native Windows interface, C# / .NET 10 for Windows integration and desktop lifecycle, Rust for the Core engine and future agent/runtime responsibilities, Rust for justified performance-critical modules, and Python for supporting development and verification only.

The initial native boundary will be a versioned C-ABI Windows DLL with secure loading, explicit ownership, opaque handles, redacted errors, panic containment, cooperative cancellation, and safe shutdown. M2 remains the authority boundary. The independent-review corrections are incorporated as design requirements; Phase 1 implementation remains separately authorized and evidence-gated. No Rust code, crate, dependency, production integration, authentication, persistent memory, tool execution, local inference, paid fallback, or OmniRoute change is implemented or authorized by this record.
