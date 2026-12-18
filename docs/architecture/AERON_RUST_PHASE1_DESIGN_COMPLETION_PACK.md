# AERON Rust Phase 1 — Design Completion Pack

> **Status: `GATE-A CORRECTED PROPOSAL — OWNER DECISIONS AND RE-REVIEW REQUIRED`.**
>
> This revision addresses the independent Mission 11 audit findings F-01 through F-12. It remains a **design-only proposal**: it does not authorize implementation, create source or projects, approve a toolchain or release policy, resolve an Owner decision, appoint a reviewer, or enable a production feature.
>
> - **Prepared:** 2026-12-07 (UTC)
> - **Gate-A correction revision:** 2026-12-07 (UTC)
> - **Session branch:** `arena/38741e26-aeron-core`
> - **Base HEAD:** `ab51800187cb232bb1f4f1c4af35fc0563ae5b18`
> - **Document authority:** Proposed engineering specification subordinate to the confirmed governance records and the hybrid ADR.
> - **Companion decision brief:** [`AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md`](AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md)

---

## 1. Executive summary

The independent readiness assessment found that the hybrid ADR accounted for all 29 review findings but that Phase 1 was **not ready for implementation**. The missing work was not another assessment: it was a frozen ABI, an exact Windows toolchain and packaging design, a concrete native-loading trust sequence, lifecycle integration that respects the existing coordinator, a structural diagnostics contract, an additive CI plan, a benefit-based first-migration selection, and an Owner decision register.

This pack supplies those design artifacts as one reviewable specification.

### 1.1 Proposed decisions frozen here

The following are **proposed**, not confirmed or approved:

1. **ABI:** C ABI, `x86_64-pc-windows-msvc`, canonical `aeron_core_ffi.dll`, ABI/API/limits version `1.0.0`, **16 required exports**, fixed-width `repr(C)` layouts, numeric generation-checked handles, an explicit `operation_kind` and `operation_schema_version`, status-only direct failures, two-call result retrieval, and a bounded diagnostic record. Phase 1 permits only the foundation echo operation; DocumentChunker is excluded.
2. **Shutdown contract:** `aeron_engine_shutdown_poll` returns `AeronStatus` and writes a separate shutdown state. `ShutdownReady` means all operations are terminal **and native workers have joined**; managed code then destroys operation/result children and finally the engine. The proposed failure path transitions the host to `Faulted`, suppresses any clean-stopped claim, and retains unresolved handles, the DLL, security, and logger until process exit. This resolves the ADR's conflicting child-destruction/worker-join order and defines the proposed `RUST-OD-11` decision.
3. **Toolchain:** Rust **1.100.1** stable, Rust 2024 edition, `x86_64-pc-windows-msvc`, Visual Studio 2022 **17.14** Build Tools, MSVC **v143 14.44.35211**, Windows 11 SDK **10.0.26100.0**, x64 host tools.
4. **CRT:** MSVC `+crt-static` for the initial DLL, `panic = "unwind"` in development, test, and Release, with PE-import verification and no unapproved non-system dependency.
5. **Loading:** explicit app-local full-path loading, per-assembly resolver registered before first `LibraryImport` use, manifest/hash/architecture/publisher checks, required-export preflight, dependent-DLL preloading in dependency order, loaded-module identity checks, and fail-closed refusal.
6. **Lifecycle:** C# remains the lifecycle owner. The native hook self-enforces a **4.5 s** total budget inside the existing cooperative 5 s hook timeout, with a single **3 s** native grace period covering cancellation acknowledgement and worker join.
7. **Diagnostics:** fixed 512-byte records with a structural field allowlist, 4,096 records per engine, drop-oldest overflow counting, no arbitrary strings, no panic payload, no native stderr, and crash dumps disabled by default.
8. **CI:** add one managed interop source project and one interop test project to `Aeron.sln`; change the total project gate from 10 to 12, the source set from five to six, and the TRX gate from five to six named assemblies while preserving every existing security, architecture, hygiene, render, and T9 gate. Native build/copy ordering is explicit, and Rust evidence remains separate from managed TRX results.
9. **First migration selection:** `DocumentChunker` remains a future **synthetic-only, default-off parity/benchmark candidate**, not a Phase 1 workload or production migration. Its current UTF-16/surrogate-pair behavior does not yet have an exact Rust parity definition. `OsBaselineEvaluator.EvaluateHost` remains in C#. Production migration remains blocked by D2-11, memory approval, corrected parity semantics, benchmark evidence, and Owner authorization.

### 1.2 Readiness verdict

**Phase 1 implementation is not authorized and is not yet implementation-ready.**

This pack makes the design reviewable and identifies the exact remaining gates. Implementation readiness still requires:

- Owner approval of Phase 1 scope and the Gate-A decisions in the companion brief;
- separately authorized `BLUEPRINT.md` reconciliation before implementation;
- named engineering and independent security reviewers;
- approved signing/trust, supply-chain, performance, and release policies;
- Owner approval of the proposed lifecycle-failure semantics in §6.7;
- a scoped Owner decision adopting the Phase 1 native-diagnostics subset of D2-10;
- verified toolchain/PE evidence from an authorized build;
- implementation and reproducible Windows x64 acceptance evidence.

No Rust code, crate, manifest, lockfile, C# source, test, workflow, policy, ADR, BLUEPRINT, or decision register is created or changed by this pack.

---

## 2. Authority, evidence, and scope

### 2.1 Status vocabulary

| Label | Meaning |
|---|---|
| `CONFIRMED` | Already recorded in a binding governance or architecture record. |
| `PROPOSED` | Specified by this pack for review; not approved. |
| `UNRESOLVED` | No decision or evidence exists; no default is an approval. |
| `BLOCKED` | Work cannot begin until named dependencies are resolved. |
| `EVIDENCE PENDING` | A design exists, but no implementation or test evidence exists. |

### 2.2 Inputs inspected

| Input | Relevance | Verified SHA-256 |
|---|---|---|
| [`ADR-RUST-CORE-HYBRID.md`](ADR-RUST-CORE-HYBRID.md) | Primary hybrid architecture and 29-finding correction matrix | `35f6f704f2f69e925aa3f5fedd0ba4d78045ef5826f20de066c15a08b93b6222` |
| [`ADR-RUST-CORE-TECHNICAL-REVIEW.md`](ADR-RUST-CORE-TECHNICAL-REVIEW.md) | Independent readiness baseline: 29 findings | `afe043288cd343c90dd5f89c389ac3a547b8e66fe25726b0ede32d5e35ea84d1` |
| [`BLUEPRINT.md`](BLUEPRINT.md) | Confirmed managed blueprint; reconciliation remains separate | `2b65557b486afb0a838763abbcbb77610723f04dbfe7ba03286a6d7b6fdfd6ca` |
| [`AERON_OWNER_DECISION_PACK_M1_M2.md`](../../AERON_OWNER_DECISION_PACK_M1_M2.md) | Existing Owner governance record; no Rust approval inferred | `0ce30719aeabc08e32a7bfef174050ef9975d96d2e630b3f4d2239cb663089dd` |
| [`CONSTRAINTS.md`](../governance/CONSTRAINTS.md) | Binding C-01–C-12, G1–G4, L0–L3 | Inspected; unchanged |
| [`ADR-TECH-001-DOTNET10-WPF.md`](../governance/ADR-TECH-001-DOTNET10-WPF.md) | Confirmed C# 14/.NET 10/WPF/Windows baseline | Inspected; unchanged |
| [`M2-DECISION-REGISTER.md`](../specifications/M2/M2-DECISION-REGISTER.md) | Authoritative unresolved D2 decisions | Inspected; unchanged |
| [`AppLifecycleCoordinator.cs`](../../src/Aeron.Core/AppLifecycleCoordinator.cs) | Root cancellation, LIFO hooks, cooperative timeout behavior | Inspected; unchanged |
| [`ArchitectureTests.cs`](../../tests/Aeron.Architecture.Tests/ArchitectureTests.cs) | Exact project graph and count gates | Inspected; unchanged |
| [`ci-windows.yml`](../../.github/workflows/ci-windows.yml) | Exact managed CI and five-TRX gate | Inspected; unchanged |

### 2.3 Confirmed boundaries preserved

- C-01–C-12, G1–G4, and L0–L3 remain binding.
- C# 14, .NET 10 LTS, WPF, `win-x64`, and Windows 11 25H2 Build 26200 remain the confirmed desktop baseline.
- C# / .NET remains the desktop lifecycle and Windows integration owner.
- C# M2 remains the only identity, policy, approval, audit, preemption, and dispatch authority.
- `Aeron.Security` must not reference the native DLL or managed interop project.
- `Aeron.Contracts` remains zero-dependency.
- Remote-only inference, no local LLM/model weights, no paid/local fallback, and no OmniRoute mutation remain unchanged.
- The in-process Rust DLL is trusted first-party code, **not** an OS security boundary.
- Untrusted agents, plugins, model-generated native code, and third-party native modules must not be loaded into the desktop process.
- `OsBaselineEvaluator.EvaluateHost` remains in C#.
- D2-01-T1, D2-01-T2, D2-02 through D2-11, and OD-1–OD-8 remain unresolved unless the authoritative register already says otherwise.
- No production Owner session, vault, persistent memory, tool execution, or consequential dispatch is enabled by this document.

### 2.4 Scope of this pack

**In scope:** proposed ABI, C# interop declarations, Windows build/packaging, loader security, lifecycle/concurrency, diagnostics/crash handling, CI/architecture-test changes, first-migration analysis, Owner decisions, risks, and acceptance criteria.

**Out of scope:** creating or modifying Rust/C# source, crates, manifests, lockfiles, projects, tests, workflows, security policy, ADRs, BLUEPRINT, decision registers, packages, releases, branches, commits, or PRs.

### 2.5 Independent-review traceability

The independent review contains 29 findings: 11 `HIGH`, 10 `MEDIUM`, 3 `LOW`, and 5 `INFORMATIONAL`. This pack addresses the outstanding design work without claiming implementation evidence.

| Finding | Severity | Design response in this pack | Status |
|---|---|---|---|
| `R-01` | HIGH | Trusted in-process boundary, untrusted-code prohibition, OS supervision: §§2.3, 5.1, 7.6 | Specified; security review pending |
| `R-02` | HIGH | Mandatory unwind, export containment, Release harness, fatal-fault limits: §§4.2–4.4, 7.5 | Specified; evidence pending |
| `R-03` | HIGH | Full-path loader, resolver, manifest/hash/signature, preflight, stale-module checks: §5 | Specified; security review pending |
| `R-04` | HIGH | Pointer rules, numeric limits, backpressure, fuzz/exhaustion tests: §§3.8, 3.11, 3.14 | Specified; evidence pending |
| `R-05` | HIGH | Exact handle encoding, ownership graph, destroy ordering, `SafeHandle`: §§3.7, 3.13 | Specified; evidence pending |
| `R-06` | HIGH | Frozen header/layout/export/scalar handshake and conformance: §§3.1–3.6, 3.14 | Specified; review pending |
| `R-07` | HIGH | Bounded scheduler, cancellation, 3 s grace, 4.5 s hook, shutdown order: §§3.9–3.11, 6 | Specified; lifecycle decision pending |
| `R-08` | HIGH | Additive Rust/interop CI, 12-project/six-TRX updates, copy/package gates: §8 | Specified; implementation not authorized |
| `R-09` | HIGH | Static CRT, PE import/export checks, dependency packaging, clean VM: §4 | Specified; binary evidence pending |
| `R-10` | HIGH | Structural field allowlist, bounded queue, no payload/stderr/dumps, canary tests: §7 | Specified; D2-10 unresolved |
| `R-11` | HIGH | Separate BLUEPRINT reconciliation decision; file unchanged: §§2.3, 10 | Unresolved; Owner authorization required |
| `R-12` | MEDIUM | Correct `LibraryImport` convention guidance and declarations: §3.13 | Corrected in design |
| `R-13` | MEDIUM | Rust 2024, 1.100.1, `#[unsafe(no_mangle)]`, reviewed exports: §§3.1, 4.1–4.2 | Specified |
| `R-14` | MEDIUM | Result transfer, status-only errors, single-consumer copy, expiry/destroy order: §§3.5.1, 3.7–3.8 | Specified |
| `R-15` | MEDIUM | Process-global panic-hook ownership and test isolation: §7.5 | Specified |
| `R-16` | MEDIUM | Debug/Release matrix, runtime checks, overflow policy: §§4.2–4.4 | Specified |
| `R-17` | MEDIUM | `EvaluateHost` remains C#; benefit-based candidate analysis: §9 | Preserved |
| `R-18` | MEDIUM | Infrastructure remains C#; adapter composed through Core: §§8.2, 9.3 | Preserved |
| `R-19` | MEDIUM | Lockfile, pinned audit/licence tools, SBOM/provenance, clean-build comparison: §8.7 | Specified; tooling approval pending |
| `R-20` | MEDIUM | Managed handlers are not native containment; OS supervision/fail-closed restart: §7.6 | Specified; evidence pending |
| `R-21` | MEDIUM | Numeric benchmark method/budgets and stop rule: §§9.4, 10 | Proposed; Owner approval pending |
| `R-22` | LOW | Canonical `aeron_core_ffi.dll`: §§3.1, 4.7 | Specified |
| `R-23` | LOW | Scalar packed version functions: §§3.2, 3.6 | Specified |
| `R-24` | LOW | Diagnostic drain export, bounds, and ownership: §§3.2, 3.4, 7.3 | Specified |
| `R-25` | INFORMATIONAL | Managed desktop/Windows/M2 plus Rust Core division: §§2.3, 8.2 | Preserved |
| `R-26` | INFORMATIONAL | `Aeron.Security` isolation from interop/Rust: §§2.3, 8.2–8.3 | Preserved |
| `R-27` | INFORMATIONAL | No implementation exists or is authorized: §§1.2, 12–14 | Preserved |
| `R-28` | INFORMATIONAL | Existing DPAPI `LibraryImport` remains the managed precedent: §3.14 and repository evidence | Preserved |
| `R-29` | INFORMATIONAL | Remote-only inference, no credentials to Rust, OmniRoute restrictions: §2.3 | Preserved |

---

## 3. Frozen proposed ABI

### 3.1 ABI authority and compatibility

`CONFIRMED` direction: the hybrid ADR requires a versioned C header, matching C# layouts, exact export inventory, scalar handshakes, and cross-language conformance tests.

`PROPOSED` freeze: the C header in §3.2 and the matching Rust/C# declarations in §§3.12–3.13 are the authoritative Phase 1 contract for review. A future implementation must place equivalent definitions in a versioned header, Rust FFI crate, and managed interop project, but this pack does not create those files.

| Property | Proposed value |
|---|---|
| Target | `x86_64-pc-windows-msvc` |
| Crate type | `cdylib` |
| Canonical DLL | `aeron_core_ffi.dll` |
| C ABI | Windows x64 Microsoft x64 convention |
| ABI version | `1.0.0` = `0x00010000` |
| API version | `1.0.0` = `0x00010000` |
| Limits version | `1.0.0` = `0x00010000` |
| Managed adapter support | ABI/API major `1`, minor `0`, patch `0..255`; limits exactly `1.0.0` |
| Layout changes | Require ABI major change |
| Additive symbols | Require reviewed minor/API change and adapter support declaration |
| Limits changes | Require ABI major change or a separately negotiated additive limits capability; no silent change |
| Export policy | Exact 16-symbol build allowlist; runtime required-symbol preflight; exact PE export-table enforcement in CI and signed-artifact verification |

No Rust-specific type crosses the boundary. Booleans are `uint32_t` flags. Enums are fixed-width `uint32_t` discriminants. Strings are length-delimited UTF-8. All crossing structures use `repr(C)` and fixed-width integers.

### 3.2 Proposed C header

```c
#ifndef AERON_CORE_FFI_H
#define AERON_CORE_FFI_H

#include <stdint.h>
#include <stddef.h>

#if defined(_WIN32)
#  define AERON_EXPORT __declspec(dllexport)
#else
#  define AERON_EXPORT
#endif

#ifdef __cplusplus
extern "C" {
#endif

typedef uint64_t AeronHandle;
typedef uint32_t AeronVersion;
typedef uint32_t AeronStatusCode;

#define AERON_VERSION_PACK(major, minor, patch) \
    (((uint32_t)(major) << 16) | ((uint32_t)(minor) << 8) | (uint32_t)(patch))

#define AERON_ABI_VERSION     AERON_VERSION_PACK(1, 0, 0)
#define AERON_API_VERSION     AERON_VERSION_PACK(1, 0, 0)
#define AERON_LIMITS_VERSION  AERON_VERSION_PACK(1, 0, 0)

/* Status codes. Unknown nonzero values deny and map to Internal in managed code. */
#define AERON_STATUS_OK                 0u
#define AERON_STATUS_INVALID_ARGUMENT   1u
#define AERON_STATUS_INVALID_HANDLE     2u
#define AERON_STATUS_VERSION_MISMATCH   3u
#define AERON_STATUS_UNAUTHORIZED       4u
#define AERON_STATUS_POLICY_DENIED      5u
#define AERON_STATUS_APPROVAL_REQUIRED  6u
#define AERON_STATUS_CANCELLED          7u
#define AERON_STATUS_TIMEOUT            8u
#define AERON_STATUS_UNAVAILABLE        9u
#define AERON_STATUS_BUFFER_TOO_SMALL   10u
#define AERON_STATUS_INVALID_UTF8       11u
#define AERON_STATUS_PANIC_CONTAINED    12u
#define AERON_STATUS_INTERNAL           13u
#define AERON_STATUS_RESOURCE_EXHAUSTED 14u
#define AERON_STATUS_ENGINE_POISONED    15u
#define AERON_STATUS_INVALID_STATE      16u

/* Operation states. Terminal states are immutable. */
#define AERON_OPERATION_QUEUED    0u
#define AERON_OPERATION_RUNNING   1u
#define AERON_OPERATION_SUCCEEDED 2u
#define AERON_OPERATION_FAILED    3u
#define AERON_OPERATION_CANCELLED 4u
#define AERON_OPERATION_TIMED_OUT 5u
#define AERON_OPERATION_STATE_INVALID 0xFFFFFFFFu

/* Shutdown states. Ready means workers joined and operations terminal. */
#define AERON_SHUTDOWN_NOT_REQUESTED 0u
#define AERON_SHUTDOWN_DRAINING      1u
#define AERON_SHUTDOWN_READY         2u
#define AERON_SHUTDOWN_FAILED        3u
#define AERON_SHUTDOWN_STATE_INVALID 0xFFFFFFFFu

/* Phase 1 operation dispatch. DocumentChunker is intentionally not defined here. */
#define AERON_OPERATION_KIND_INVALID         0u
#define AERON_OPERATION_KIND_FOUNDATION_ECHO 1u
#define AERON_OPERATION_SCHEMA_VERSION_1     1u

#define AERON_OPERATION_ALLOW_EMPTY_INPUT 1u

#define AERON_MAX_INPUT_BYTES        1048576ULL
#define AERON_MAX_OUTPUT_BYTES       67108864ULL
#define AERON_MAX_DIAGNOSTIC_RECORDS 4096u
#define AERON_MAX_DIAGNOSTIC_DRAIN   64u
#define AERON_MAX_OPERATION_DEADLINE_MS 30000ULL

typedef struct AeronSlice {
    const uint8_t* data;
    uint64_t len;
} AeronSlice;

typedef struct AeronStatus {
    uint32_t code;
    uint64_t error_handle; /* Reserved in Phase 1 direct calls; always 0. */
} AeronStatus;

typedef struct AeronEngineConfig {
    uint32_t struct_size;                 /* Must equal 48. */
    uint32_t reserved_flags;              /* Must be 0. */
    uint32_t worker_count;                /* 1..8. */
    uint32_t queued_operation_capacity;   /* 1..256. */
    uint64_t default_operation_deadline_ms; /* 1..30000. */
    uint64_t max_input_bytes;             /* 1..1048576. */
    uint64_t max_output_bytes;            /* 1..67108864. */
    uint64_t diagnostic_record_capacity;  /* 1..4096. */
} AeronEngineConfig;

typedef struct AeronControlContext {
    uint64_t preemption_epoch;
    uint8_t policy_version_sha256[32];
    uint32_t emergency_stop_active; /* 0 or 1. */
    uint32_t audit_healthy;         /* 0 or 1. */
} AeronControlContext;

typedef struct AeronOperationStart {
    uint32_t struct_size;          /* Must equal 96. */
    uint32_t operation_schema_version; /* Must equal AERON_OPERATION_SCHEMA_VERSION_1 for Phase 1. */
    uint32_t operation_kind;       /* Must equal AERON_OPERATION_KIND_FOUNDATION_ECHO for Phase 1. */
    uint32_t flags;                /* Only AERON_OPERATION_ALLOW_EMPTY_INPUT is defined. */
    uint64_t correlation_id;       /* Nonzero opaque id; never a secret. */
    uint64_t deadline_ms;          /* 0 selects engine default; otherwise 1..30000. */
    AeronControlContext control;
    AeronSlice input;
} AeronOperationStart;

typedef struct AeronDiagnosticRecord {
    uint64_t sequence;
    uint64_t timestamp_unix_ms;
    uint64_t correlation_id;
    uint32_t event_code;
    uint32_t severity;
    uint64_t value;
    uint32_t dropped_count;
    uint32_t reserved;
    uint8_t reserved_bytes[464]; /* Must be zero. */
} AeronDiagnosticRecord;

AERON_EXPORT uint32_t aeron_ffi_abi_version(void);
AERON_EXPORT uint32_t aeron_ffi_api_version(void);
AERON_EXPORT uint32_t aeron_ffi_limits_version(void);

AERON_EXPORT AeronStatus aeron_engine_create(
    const AeronEngineConfig* config,
    uint64_t* engine_handle);

AERON_EXPORT AeronStatus aeron_engine_destroy(AeronHandle engine);

AERON_EXPORT AeronStatus aeron_engine_shutdown(AeronHandle engine);

AERON_EXPORT AeronStatus aeron_engine_shutdown_poll(
    AeronHandle engine,
    uint32_t* shutdown_state,
    uint32_t* failure_code);

AERON_EXPORT AeronStatus aeron_operation_start(
    AeronHandle engine,
    const AeronOperationStart* request,
    uint64_t* operation_handle);

AERON_EXPORT AeronStatus aeron_operation_poll(
    AeronHandle operation,
    uint32_t* state,
    uint32_t* terminal_status);

AERON_EXPORT AeronStatus aeron_operation_cancel(AeronHandle operation);

AERON_EXPORT AeronStatus aeron_operation_get_result(
    AeronHandle operation,
    uint64_t* result_handle);

AERON_EXPORT AeronStatus aeron_operation_destroy(AeronHandle operation);

AERON_EXPORT AeronStatus aeron_result_get_size(
    AeronHandle result,
    uint64_t* size_bytes,
    uint64_t* revision);

AERON_EXPORT AeronStatus aeron_result_copy(
    AeronHandle result,
    uint64_t expected_revision,
    uint8_t* destination,
    uint64_t capacity,
    uint64_t* copied_bytes);

AERON_EXPORT AeronStatus aeron_result_destroy(AeronHandle result);

AERON_EXPORT AeronStatus aeron_diagnostics_drain(
    AeronHandle engine,
    AeronDiagnosticRecord* records,
    uint32_t capacity,
    uint32_t* record_count,
    uint64_t* dropped_total);

#ifdef __cplusplus
}
#endif

#endif /* AERON_CORE_FFI_H */
```

### 3.3 Required layouts on Windows x64

| Type | Size | Alignment | Offsets |
|---|---:|---:|---|
| `AeronHandle` | 8 | 8 | Scalar |
| `AeronVersion` | 4 | 4 | Scalar |
| `AeronSlice` | 16 | 8 | `data=0`, `len=8` |
| `AeronStatus` | 16 | 8 | `code=0`, 4 bytes padding, `error_handle=8` |
| `AeronEngineConfig` | 48 | 8 | `0,4,8,12,16,24,32,40` |
| `AeronControlContext` | 48 | 8 | `epoch=0`, digest `8..39`, stop `40`, audit `44` |
| `AeronOperationStart` | 96 | 8 | `0,4,8,12,16,24,72,88` |
| `AeronDiagnosticRecord` | 512 | 8 | `0,8,16,24,28,32,40,44,48`; reserved bytes `48..511` |

C, Rust, and C# must assert `sizeof`, `align_of`, every offset, and zeroed padding/reserved bytes. The 4-byte padding in `AeronStatus` is not a field and must not be marshalled as data.

### 3.4 Canonical export inventory

Every non-version export returns `AeronStatus`. The three version exports return only a scalar and must not allocate or panic.

| # | Export | Exact signature summary | Success output | Failure/ownership rule |
|---:|---|---|---|---|
| 1 | `aeron_ffi_abi_version` | `uint32_t(void)` | Packed ABI version | No status, allocation, or panic |
| 2 | `aeron_ffi_api_version` | `uint32_t(void)` | Packed API version | No status, allocation, or panic |
| 3 | `aeron_ffi_limits_version` | `uint32_t(void)` | Packed limits version | No status, allocation, or panic |
| 4 | `aeron_engine_create` | `AeronStatus(const AeronEngineConfig*, uint64_t*)` | One engine handle | Handle is `0` on failure; `AeronStatus.error_handle` is always `0` |
| 5 | `aeron_engine_destroy` | `AeronStatus(AeronHandle)` | None | First valid destroy after `Ready` and no children returns `OK`; duplicate/stale returns `InvalidHandle` |
| 6 | `aeron_engine_shutdown` | `AeronStatus(AeronHandle)` | None | Idempotent initiation; nonblocking |
| 7 | `aeron_engine_shutdown_poll` | `AeronStatus(AeronHandle, uint32_t*, uint32_t*)` | Shutdown state and failure code | Nonblocking; `OK` means query succeeded, not that shutdown succeeded |
| 8 | `aeron_operation_start` | `AeronStatus(AeronHandle, const AeronOperationStart*, uint64_t*)` | One operation handle | Only foundation echo/schema 1 is accepted; handle is `0` on failure |
| 9 | `aeron_operation_poll` | `AeronStatus(AeronHandle, uint32_t*, uint32_t*)` | State and terminal status | Nonblocking; unknown native state fails closed |
| 10 | `aeron_operation_cancel` | `AeronStatus(AeronHandle)` | None | Idempotent while queued/running or already cancelled; other terminal states return `InvalidState` |
| 11 | `aeron_operation_get_result` | `AeronStatus(AeronHandle, uint64_t*)` | One result handle | Valid once after `Succeeded`; handle is `0` on failure |
| 12 | `aeron_operation_destroy` | `AeronStatus(AeronHandle)` | None | Requires terminal state; success also requires result retrieval |
| 13 | `aeron_result_get_size` | `AeronStatus(AeronHandle, uint64_t*, uint64_t*)` | Size and revision | Repeatable until a successful copy consumes the result |
| 14 | `aeron_result_copy` | `AeronStatus(AeronHandle, uint64_t, uint8_t*, uint64_t, uint64_t*)` | Copied byte count | `BufferTooSmall` does not consume; successful copy consumes exactly once |
| 15 | `aeron_result_destroy` | `AeronStatus(AeronHandle)` | None | First destroy releases; duplicate/stale returns `InvalidHandle` |
| 16 | `aeron_diagnostics_drain` | `AeronStatus(AeronHandle, AeronDiagnosticRecord*, uint32_t, uint32_t*, uint64_t*)` | Record count and cumulative dropped count | At most 64 records; nonblocking; no ownership transfer |

The runtime loader performs required-symbol preflight for these 16 names. CI compares the compiled PE export table against this exact list; missing, unexpected, decorated, or aliased exports fail the build. Release verification binds the approved binary to its signed manifest/hash. Phase 1 does not claim runtime detection of unexpected exports; see §3.6.1.

### 3.5 Status and error-code contract

| Code | Symbol | Meaning | Managed behavior |
|---:|---|---|---|
| 0 | `OK` | Call succeeded | Validate outputs according to the export contract |
| 1 | `InvalidArgument` | Invalid pointer rule, size, flag, or configuration | Reject; do not retry unchanged |
| 2 | `InvalidHandle` | Null, wrong-kind, stale, destroyed, or generation-mismatched handle | Recreate through the owning adapter |
| 3 | `VersionMismatch` | ABI/API/limits mismatch | Refuse initialization; deny native-dependent work |
| 4 | `Unauthorized` | Authority context is missing or invalid | Deny; preserve fail-closed M2 state |
| 5 | `PolicyDenied` | Policy or emergency-stop denial | Deny; no effect |
| 6 | `ApprovalRequired` | Host approval flow required | Return to C# approval flow; no effect |
| 7 | `Cancelled` | Cooperative cancellation acknowledged | Terminal only after native acknowledgement |
| 8 | `Timeout` | Operation deadline expired | Terminal only when the native operation publishes `TimedOut`; do not infer cancellation or completion |
| 9 | `Unavailable` | Required native/security service unavailable | Fail closed for security-dependent work |
| 10 | `BufferTooSmall` | Caller output capacity is below required size | Re-query and retry with bounded capacity |
| 11 | `InvalidUtf8` | Length-delimited text is not valid UTF-8 | Reject; never lossy-convert |
| 12 | `PanicContained` | Ordinary Rust panic contained | Poison affected operation/engine; no automatic retry |
| 13 | `Internal` | Unknown or internal failure | Deny/fail closed; managed-generated redacted message |
| 14 | `ResourceExhausted` | Bounded table, queue, worker, or memory limit reached | Backpressure; no tight retry |
| 15 | `EnginePoisoned` | Engine is unusable after panic/fatal invariant failure | Recreate through managed composition |
| 16 | `InvalidState` | Transition or retrieval is invalid in the current state | Reject; do not reinterpret |

Unknown nonzero codes map to `Internal` and deny. There is no process-global last error.

#### 3.5.1 Phase 1 status-only error policy

Phase 1 deliberately defers native error objects and all error-message exports:

- **Every Phase 1 call returns `AeronStatus.error_handle == 0`.**
- Direct failures are status-only and use fixed, managed-generated redacted messages.
- A started operation that reaches `Failed`, `Cancelled`, or `TimedOut` stores only its fixed terminal status.
- `aeron_operation_get_result` is valid only after `Succeeded`.
- `aeron_operation_destroy` is valid after any terminal state; after `Succeeded`, the result must first be retrieved.
- `PanicContained`, `EnginePoisoned`, `ResourceExhausted`, and all other failures are status-only.
- `InvalidArgument`, `InvalidHandle`, `VersionMismatch`, `BufferTooSmall`, and `OK` are call-status values and are not terminal operation statuses.
- No native free-text or error-handle ownership exists in Phase 1.

This reduces the initial surface by five exports and removes an entire handle kind. Any future native error-object design requires a reviewed ABI/API change and new ownership rules.

### 3.6 Version handshake and preflight

The scalar packing is:

```text
version = (major << 16) | (minor << 8) | patch
1.0.0  = 0x00010000 = 65536
```

The loader must:

1. Verify the file, manifest, architecture, signature policy, and dependent DLLs.
2. Load the verified full path.
3. Register the per-assembly resolver.
4. Preflight all 16 required exports with `NativeLibrary.TryGetExport`.
5. Call the three no-fail scalar handshakes.
6. Require ABI/API major `1`, minor `0`, patch `0..255`; require limits exactly `1.0.0`.
7. Record the observed versions and refuse engine creation on any mismatch.

No engine or operation call may occur before all steps succeed.

After the required-symbol and scalar checks succeed, the loader must re-enumerate the loaded Rust module and each non-system dependency by canonical path and hash, compare them with the verified manifest set, and require identity before engine creation. This is limited to the Rust DLL and its transitive dependency closure; unrelated process modules are not rejected.

#### 3.6.1 Runtime export-verification decision

| Approach | Advantages | Limits | Phase 1 recommendation |
|---|---|---|---|
| Managed runtime PE export-directory parser | Can reject unexpected exports before engine creation | Adds a security-sensitive PE parser, architecture/export-directory test burden, and another source of native-format defects | Not selected for Phase 1 |
| Runtime required-symbol preflight plus CI exact PE-table enforcement and signed-artifact hash verification | Small loader surface; `TryGetExport` proves every required symbol; CI proves the exact build inventory; release signature/hash binds the approved binary | Cannot detect unexpected exports at runtime even after a verified load; an attacker who can replace the artifact without breaking signature/hash trust could add them undetected | **Recommended** |

The recommended claim is precise: runtime preflight proves required-symbol presence in the loaded module; CI and release provenance prove the exact export set of the approved build artifact. It is not a runtime unexpected-export detector, including when unexpected exports were added after build. If the Owner requires that stronger runtime claim, the PE-parser alternative must be separately designed, reviewed, fuzzed, and approved.

### 3.7 Handle encoding, ownership, and destruction

`AeronHandle` is a numeric ID, never a raw pointer:

```text
bits 63..60 : kind (1 engine, 2 operation, 3 result; 4 and all others reserved/invalid)
bits 59..28 : nonzero 32-bit generation
bits 27..0  : nonzero 28-bit slot index
```

`0`, kind `0`, generation `0`, and index `0` are invalid. Each kind has a separate generation-checked table. Slot reuse increments the generation. At generation exhaustion, the affected table permanently refuses new allocations and is destroyed during bounded shutdown; generation never wraps to a live value.

| Handle | Native and managed owner | Lifetime rule | Destroy rule |
|---|---|---|---|
| Engine | C# engine `SafeHandle`; active children retain managed and native engine references | Until explicit shutdown and child release | Reject while any operation/result child is active; destroy last |
| Operation | C# operation `SafeHandle`; retains engine | Until terminal; success also requires result retrieval | Destroy after terminal/retrieval; a deadline timeout does not release it |
| Result | Caller-owned C# result `SafeHandle`; retains engine | Until copied/consumed or explicitly destroyed | One successful copy consumes; destroy exactly once |

Managed `SafeHandle.ReleaseHandle` must not throw. Deterministic disposal precedes process exit. Finalization is a backstop only. The DLL remains loaded until process exit in the initial design.

### 3.8 Pointer, buffer, and string rules

- Input memory is caller-owned and pinned for the full call. `data == null` is valid only when `len == 0` and the export explicitly permits empty input.
- `AeronSlice` and all output pointers must meet Windows x64 alignment requirements.
- Rust checks null rules, `len <= 1 MiB`, checked pointer-plus-length arithmetic, address-space conversion, UTF-8 validity where applicable, and all table/queue capacities before dereference or allocation.
- Native checks cannot prove that an arbitrary foreign pointer is readable. The managed adapter's guarantee of a valid readable/writable range is an explicit safety precondition.
- Rust never retains input pointers.
- Every scalar/struct output pointer must be non-null. The only pointer exceptions are the documented zero-length buffer rules and `aeron_diagnostics_drain`, where `records` may be null only when `capacity == 0`.
- `aeron_diagnostics_drain` rejects `capacity > 64` with `InvalidArgument`; `capacity == 0` returns `OK`, zero records, and the current dropped count.
- `aeron_operation_start` requires `struct_size == 96`, `operation_kind == AERON_OPERATION_KIND_FOUNDATION_ECHO`, and `operation_schema_version == AERON_OPERATION_SCHEMA_VERSION_1`. An unknown kind returns `InvalidArgument`; a known kind with an unsupported schema returns `VersionMismatch`. No operation handle is created on either failure.
- For a nonterminal operation, `aeron_operation_poll` writes `terminal_status = OK`; for a terminal operation it writes the fixed terminal status.
- Unknown operation flags, nonzero `reserved_flags`, invalid `struct_size`, invalid worker/queue/deadline limits, and control flags other than `0` or `1` return `InvalidArgument`.
- Output remains in a result handle. C# queries size/revision, rents a bounded buffer, copies, and destroys the handle.
- A result is immutable after terminal success. A revision mismatch returns `InvalidState`; a short buffer returns `BufferTooSmall` and does not consume.
- Zero-length output permits `destination == null` only when `capacity == 0`.
- Variable UTF-8 is length-delimited where an operation schema requires text; embedded NUL is data, not a terminator. Invalid UTF-8 returns `InvalidUtf8`. The Phase 1 echo schema is binary-safe and does not interpret text.
- **Payload policy:** approved, bounded, non-secret bytes may cross only as an operation payload. Phase 1 echo payloads must be synthetic test data. Secret-classified material, credentials, tokens, key material, raw private paths, provider payloads, and real user documents are prohibited.
- **Diagnostic policy:** payload bytes never enter diagnostics, errors, logs, panic output, or crash metadata. Diagnostics use only the fixed structural fields in §7.

#### 3.8.1 Deterministic failure-output contract

Pointer validation and output initialization are normative:

1. Validate every required input and output pointer before writing any output. If a required pointer is null or misaligned, return `InvalidArgument` and write nothing.
2. After pointer validation succeeds, initialize every writable output to its safe default on entry.
3. Perform the operation and overwrite defaults only on the specified success path.
4. A failed call never returns a nonzero handle, a plausible byte count, or a terminal state inferred from uninitialized memory.

| Export | Writable outputs | Defaults after pointer validation | Success/failure rule |
|---|---|---|---|
| `aeron_engine_create` | `engine_handle` | `0` | `OK` returns one nonzero engine handle; every failure leaves `0` |
| `aeron_engine_shutdown_poll` | `shutdown_state`, `failure_code` | `AERON_SHUTDOWN_STATE_INVALID`, `0` | `OK` writes the actual state and failure code; non-`OK` writes `InvalidHandle` or `EnginePoisoned` as the failure code |
| `aeron_operation_start` | `operation_handle` | `0` | `OK` returns one nonzero operation handle; every failure leaves `0` |
| `aeron_operation_poll` | `state`, `terminal_status` | `AERON_OPERATION_STATE_INVALID`, `AERON_STATUS_INTERNAL` | `OK` writes actual state/status; non-`OK` writes the returned status into `terminal_status` |
| `aeron_operation_get_result` | `result_handle` | `0` | `OK` returns one nonzero result handle; every failure leaves `0` |
| `aeron_result_get_size` | `size_bytes`, `revision` | `0`, `0` | `OK` writes actual size/revision; failure leaves both `0` |
| `aeron_result_copy` | `copied_bytes` | `0` | Failure leaves destination unchanged and count `0`; success writes exact copied count |
| `aeron_diagnostics_drain` | `record_count`, `dropped_total` | `0`, `0` | `OK` writes actual counts; failure removes/copies no records and leaves both `0` |

Exports without output pointers have no output-initialization rule. Version functions return fixed scalars. Zero-length result copy and zero-capacity diagnostic drain follow their explicit pointer exceptions in §3.8.

### 3.9 Operation state machine

```mermaid
stateDiagram-v2
    [*] --> Queued: start accepted
    Queued --> Running: worker begins
    Queued --> Succeeded
    Queued --> Failed
    Queued --> Cancelled: cancel acknowledged
    Queued --> TimedOut: deadline
    Running --> Succeeded
    Running --> Failed
    Running --> Cancelled: cancel acknowledged
    Running --> TimedOut: deadline
    Succeeded --> [*]
    Failed --> [*]
    Cancelled --> [*]
    TimedOut --> [*]
```

Rules:

- `Succeeded`, `Failed`, `Cancelled`, and `TimedOut` are terminal and immutable.
- A managed polling timeout is **not** a native operation state transition. Only the native monotonic deadline can publish `TimedOut`.
- Cancellation is idempotent. After a cancellation request is accepted, cancellation acknowledgement wins over a not-yet-published normal completion. A success already published remains terminal.
- Native deadlines use a monotonic clock. `deadline_ms == 0` selects the engine default; the maximum request is 30,000 ms.
- Cancellation acknowledgement is at most 2 seconds for Phase 1 workloads.
- No late completion may change a published terminal state.
- Phase 1 defines only `AERON_OPERATION_KIND_FOUNDATION_ECHO` with schema `1`; it returns the exact bounded input bytes and performs no text, file, network, authentication, memory, or tool action.
- Unknown operation kinds return `InvalidArgument`. A recognized kind with an unsupported schema returns `VersionMismatch`. Neither creates an operation handle.
- Adding an operation kind requires a reviewed API minor change and an explicit managed-adapter allowlist update. Changing an existing schema incompatibly requires an ABI/API major change. DocumentChunker is not a Phase 1 kind.

### 3.10 Shutdown return-contract resolution

**Inconsistency found:** the ADR describes `aeron_engine_shutdown_poll` as returning a scalar shutdown state, while also requiring every non-version export to return a stable status. Its shutdown order also listed child destruction before worker join even though terminal readiness required worker join first.

**Proposed resolution:** the function returns `AeronStatus` and writes the shutdown state through an output parameter:

```c
AeronStatus aeron_engine_shutdown_poll(
    AeronHandle engine,
    uint32_t* shutdown_state,
    uint32_t* failure_code);
```

| Return status | Shutdown state | Failure code | Meaning |
|---|---|---:|---|
| `OK` | `NotRequested` | `0` | Query succeeded; shutdown not initiated |
| `OK` | `Draining` | `0` | Shutdown in progress; keep polling |
| `OK` | `Ready` | `0` | Operations terminal and workers joined; child handles may be destroyed |
| `OK` | `Failed` | Fixed status | Query succeeded, but shutdown failed; do not destroy engine or unload DLL |
| `InvalidHandle` | `ShutdownStateInvalid` | `InvalidHandle` | Bad engine handle; deterministic failure outputs |
| `EnginePoisoned` | `ShutdownStateInvalid` | `EnginePoisoned` | Engine unusable; deterministic failure outputs |

`Ready` is terminal success for the **native worker phase**, not permission to destroy the engine while children remain. The required order is:

1. Stop accepting operations.
2. Cancel active operations.
3. Reach terminal operation states and join workers within the single 3 s native grace period.
4. Observe `ShutdownReady`.
5. Drain bounded diagnostics.
6. Destroy operation handles, then result handles.
7. Destroy the engine.
8. Keep the DLL loaded until process exit.

If step 3 cannot complete, state becomes `Failed`; managed code must not forcibly free handles, destroy the engine, unload the DLL, or claim clean shutdown.

### 3.11 Thread safety and concurrency

- Engine methods are concurrent and have no thread affinity.
- Operation methods are thread-safe and linearizable.
- Result objects are single-consumer. Concurrent copy/destroy is linearizable: one operation wins; the other receives `InvalidState` or `InvalidHandle`.
- Diagnostic drain is thread-safe; concurrent drains partition records without duplication. The managed bridge should serialize drains.
- No `static mut`, unchecked global mutation, or lock across an FFI return, await point, host call, cancellation wait, or diagnostic callback.
- When nesting is unavoidable, lock order is: process registry → engine → handle table → operation → diagnostic queue. Reverse acquisition is forbidden.
- Handle-table locks are released before blocking or acquiring operation locks.
- Workers check cancellation at bounded checkpoints and never hold a lock while calling host code or waiting for another operation.
- Phase 1 bounds: 8 workers per engine, 256 queued operations per engine, 1,024 live operations per engine, 4,096 per process, 4 engines per process, and 1,024 result handles per engine. No native error-handle table exists in Phase 1.
- The managed bridge uses one bounded 1 ms scheduler, at most 64 nonblocking polls per tick, 1,024 waiting operations, and a 1,024-entry completion queue. It never blocks the WPF Dispatcher or consumes one thread-pool thread per operation.

### 3.12 Matching proposed Rust declarations

The following is design text only. It is not a production source file. The Rust FFI crate must use these fixed-width `repr(C)` types, the Rust 2024 `#[unsafe(no_mangle)]` export syntax, and compile-time layout assertions. Every export requires a reviewed safety comment and panic-containment wrapper except the three scalar version functions.

```rust
use std::mem::{align_of, offset_of, size_of};

pub type AeronHandle = u64;
pub type AeronVersion = u32;
pub type AeronStatusCode = u32;

pub const AERON_ABI_VERSION: u32 = 0x0001_0000;
pub const AERON_API_VERSION: u32 = 0x0001_0000;
pub const AERON_LIMITS_VERSION: u32 = 0x0001_0000;

pub const AERON_STATUS_OK: u32 = 0;
pub const AERON_STATUS_INVALID_ARGUMENT: u32 = 1;
pub const AERON_STATUS_INVALID_HANDLE: u32 = 2;
pub const AERON_STATUS_VERSION_MISMATCH: u32 = 3;
pub const AERON_STATUS_UNAUTHORIZED: u32 = 4;
pub const AERON_STATUS_POLICY_DENIED: u32 = 5;
pub const AERON_STATUS_APPROVAL_REQUIRED: u32 = 6;
pub const AERON_STATUS_CANCELLED: u32 = 7;
pub const AERON_STATUS_TIMEOUT: u32 = 8;
pub const AERON_STATUS_UNAVAILABLE: u32 = 9;
pub const AERON_STATUS_BUFFER_TOO_SMALL: u32 = 10;
pub const AERON_STATUS_INVALID_UTF8: u32 = 11;
pub const AERON_STATUS_PANIC_CONTAINED: u32 = 12;
pub const AERON_STATUS_INTERNAL: u32 = 13;
pub const AERON_STATUS_RESOURCE_EXHAUSTED: u32 = 14;
pub const AERON_STATUS_ENGINE_POISONED: u32 = 15;
pub const AERON_STATUS_INVALID_STATE: u32 = 16;

pub const AERON_OPERATION_QUEUED: u32 = 0;
pub const AERON_OPERATION_RUNNING: u32 = 1;
pub const AERON_OPERATION_SUCCEEDED: u32 = 2;
pub const AERON_OPERATION_FAILED: u32 = 3;
pub const AERON_OPERATION_CANCELLED: u32 = 4;
pub const AERON_OPERATION_TIMED_OUT: u32 = 5;
pub const AERON_OPERATION_STATE_INVALID: u32 = u32::MAX;

pub const AERON_SHUTDOWN_NOT_REQUESTED: u32 = 0;
pub const AERON_SHUTDOWN_DRAINING: u32 = 1;
pub const AERON_SHUTDOWN_READY: u32 = 2;
pub const AERON_SHUTDOWN_FAILED: u32 = 3;
pub const AERON_SHUTDOWN_STATE_INVALID: u32 = u32::MAX;

pub const AERON_OPERATION_KIND_INVALID: u32 = 0;
pub const AERON_OPERATION_KIND_FOUNDATION_ECHO: u32 = 1;
pub const AERON_OPERATION_SCHEMA_VERSION_1: u32 = 1;
pub const AERON_OPERATION_ALLOW_EMPTY_INPUT: u32 = 1;

pub const AERON_MAX_INPUT_BYTES: u64 = 1_048_576;
pub const AERON_MAX_OUTPUT_BYTES: u64 = 67_108_864;
pub const AERON_MAX_DIAGNOSTIC_RECORDS: u32 = 4_096;
pub const AERON_MAX_DIAGNOSTIC_DRAIN: u32 = 64;
pub const AERON_MAX_OPERATION_DEADLINE_MS: u64 = 30_000;

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct AeronSlice {
    pub data: *const u8,
    pub len: u64,
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct AeronStatus {
    pub code: u32,
    pub error_handle: u64, // Reserved in Phase 1; always 0.
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct AeronEngineConfig {
    pub struct_size: u32,
    pub reserved_flags: u32,
    pub worker_count: u32,
    pub queued_operation_capacity: u32,
    pub default_operation_deadline_ms: u64,
    pub max_input_bytes: u64,
    pub max_output_bytes: u64,
    pub diagnostic_record_capacity: u64,
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct AeronControlContext {
    pub preemption_epoch: u64,
    pub policy_version_sha256: [u8; 32],
    pub emergency_stop_active: u32,
    pub audit_healthy: u32,
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct AeronOperationStart {
    pub struct_size: u32,
    pub operation_schema_version: u32,
    pub operation_kind: u32,
    pub flags: u32,
    pub correlation_id: u64,
    pub deadline_ms: u64,
    pub control: AeronControlContext,
    pub input: AeronSlice,
}

#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct AeronDiagnosticRecord {
    pub sequence: u64,
    pub timestamp_unix_ms: u64,
    pub correlation_id: u64,
    pub event_code: u32,
    pub severity: u32,
    pub value: u64,
    pub dropped_count: u32,
    pub reserved: u32,
    pub reserved_bytes: [u8; 464],
}

const _: [(); 16] = [(); size_of::<AeronSlice>()];
const _: [(); 8] = [(); align_of::<AeronSlice>()];
const _: [(); 16] = [(); size_of::<AeronStatus>()];
const _: [(); 8] = [(); align_of::<AeronStatus>()];
const _: [(); 0] = [(); offset_of!(AeronStatus, error_handle) - 8];
const _: [(); 48] = [(); size_of::<AeronEngineConfig>()];
const _: [(); 8] = [(); align_of::<AeronEngineConfig>()];
const _: [(); 48] = [(); size_of::<AeronControlContext>()];
const _: [(); 8] = [(); align_of::<AeronControlContext>()];
const _: [(); 96] = [(); size_of::<AeronOperationStart>()];
const _: [(); 8] = [(); align_of::<AeronOperationStart>()];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, operation_schema_version) - 4];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, operation_kind) - 8];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, flags) - 12];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, correlation_id) - 16];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, deadline_ms) - 24];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, control) - 72];
const _: [(); 0] = [(); offset_of!(AeronOperationStart, input) - 88];
const _: [(); 512] = [(); size_of::<AeronDiagnosticRecord>()];
const _: [(); 8] = [(); align_of::<AeronDiagnosticRecord>()];

// SAFETY: exported symbol name is part of the reviewed C ABI.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_ffi_abi_version() -> u32 { AERON_ABI_VERSION }

// SAFETY: exported symbol name is part of the reviewed C ABI.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_ffi_api_version() -> u32 { AERON_API_VERSION }

// SAFETY: exported symbol name is part of the reviewed C ABI.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_ffi_limits_version() -> u32 { AERON_LIMITS_VERSION }

// SAFETY: validates config and output pointers before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_engine_create(
    config: *const AeronEngineConfig,
    engine_handle: *mut u64,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates the numeric handle before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_engine_destroy(engine: AeronHandle) -> AeronStatus { unimplemented!() }

// SAFETY: validates the numeric handle before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_engine_shutdown(engine: AeronHandle) -> AeronStatus { unimplemented!() }

// SAFETY: validates the handle and output pointers before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_engine_shutdown_poll(
    engine: AeronHandle,
    shutdown_state: *mut u32,
    failure_code: *mut u32,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates engine, request, input range, and output pointer before access.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_operation_start(
    engine: AeronHandle,
    request: *const AeronOperationStart,
    operation_handle: *mut u64,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates the handle and output pointers before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_operation_poll(
    operation: AeronHandle,
    state: *mut u32,
    terminal_status: *mut u32,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates the numeric handle before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_operation_cancel(operation: AeronHandle) -> AeronStatus { unimplemented!() }

// SAFETY: validates the handle and output pointer before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_operation_get_result(
    operation: AeronHandle,
    result_handle: *mut u64,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates the numeric handle before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_operation_destroy(operation: AeronHandle) -> AeronStatus { unimplemented!() }

// SAFETY: validates the handle and output pointers before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_result_get_size(
    result: AeronHandle,
    size_bytes: *mut u64,
    revision: *mut u64,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates the handle, revision, destination range, and output pointer before access.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_result_copy(
    result: AeronHandle,
    expected_revision: u64,
    destination: *mut u8,
    capacity: u64,
    copied_bytes: *mut u64,
) -> AeronStatus { unimplemented!() }

// SAFETY: validates the numeric handle before access; contained by the FFI boundary.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_result_destroy(result: AeronHandle) -> AeronStatus { unimplemented!() }

// SAFETY: validates the handle, record range, and output pointers before access.
#[unsafe(no_mangle)]
pub extern "C" fn aeron_diagnostics_drain(
    engine: AeronHandle,
    records: *mut AeronDiagnosticRecord,
    capacity: u32,
    record_count: *mut u32,
    dropped_total: *mut u64,
) -> AeronStatus { unimplemented!() }
```

### 3.13 Matching proposed C# `LibraryImport` declarations

The following is design text only. It is not a production source file.

```csharp
using System.Runtime.InteropServices;

namespace Aeron.Core.Interop;

internal static unsafe partial class AeronNative
{
    private const string LibraryName = "aeron_core_ffi.dll";

    [LibraryImport(LibraryName, EntryPoint = "aeron_ffi_abi_version")]
    internal static partial uint aeron_ffi_abi_version();

    [LibraryImport(LibraryName, EntryPoint = "aeron_ffi_api_version")]
    internal static partial uint aeron_ffi_api_version();

    [LibraryImport(LibraryName, EntryPoint = "aeron_ffi_limits_version")]
    internal static partial uint aeron_ffi_limits_version();

    [LibraryImport(LibraryName, EntryPoint = "aeron_engine_create")]
    internal static partial AeronStatus aeron_engine_create(
        AeronEngineConfig* config,
        ulong* engineHandle);

    [LibraryImport(LibraryName, EntryPoint = "aeron_engine_destroy")]
    internal static partial AeronStatus aeron_engine_destroy(ulong engine);

    [LibraryImport(LibraryName, EntryPoint = "aeron_engine_shutdown")]
    internal static partial AeronStatus aeron_engine_shutdown(ulong engine);

    [LibraryImport(LibraryName, EntryPoint = "aeron_engine_shutdown_poll")]
    internal static partial AeronStatus aeron_engine_shutdown_poll(
        ulong engine,
        uint* shutdownState,
        uint* failureCode);

    [LibraryImport(LibraryName, EntryPoint = "aeron_operation_start")]
    internal static partial AeronStatus aeron_operation_start(
        ulong engine,
        AeronOperationStart* request,
        ulong* operationHandle);

    [LibraryImport(LibraryName, EntryPoint = "aeron_operation_poll")]
    internal static partial AeronStatus aeron_operation_poll(
        ulong operation,
        uint* state,
        uint* terminalStatus);

    [LibraryImport(LibraryName, EntryPoint = "aeron_operation_cancel")]
    internal static partial AeronStatus aeron_operation_cancel(ulong operation);

    [LibraryImport(LibraryName, EntryPoint = "aeron_operation_get_result")]
    internal static partial AeronStatus aeron_operation_get_result(
        ulong operation,
        ulong* resultHandle);

    [LibraryImport(LibraryName, EntryPoint = "aeron_operation_destroy")]
    internal static partial AeronStatus aeron_operation_destroy(ulong operation);

    [LibraryImport(LibraryName, EntryPoint = "aeron_result_get_size")]
    internal static partial AeronStatus aeron_result_get_size(
        ulong result,
        ulong* sizeBytes,
        ulong* revision);

    [LibraryImport(LibraryName, EntryPoint = "aeron_result_copy")]
    internal static partial AeronStatus aeron_result_copy(
        ulong result,
        ulong expectedRevision,
        byte* destination,
        ulong capacity,
        ulong* copiedBytes);

    [LibraryImport(LibraryName, EntryPoint = "aeron_result_destroy")]
    internal static partial AeronStatus aeron_result_destroy(ulong result);

    [LibraryImport(LibraryName, EntryPoint = "aeron_diagnostics_drain")]
    internal static partial AeronStatus aeron_diagnostics_drain(
        ulong engine,
        AeronDiagnosticRecord* records,
        uint capacity,
        uint* recordCount,
        ulong* droppedTotal);
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct AeronSlice
{
    public byte* Data;
    public ulong Length;
}

[StructLayout(LayoutKind.Sequential)]
internal struct AeronStatus
{
    public uint Code;
    public ulong ErrorHandle;
}

[StructLayout(LayoutKind.Sequential)]
internal struct AeronEngineConfig
{
    public uint StructSize;
    public uint ReservedFlags;
    public uint WorkerCount;
    public uint QueuedOperationCapacity;
    public ulong DefaultOperationDeadlineMs;
    public ulong MaxInputBytes;
    public ulong MaxOutputBytes;
    public ulong DiagnosticRecordCapacity;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct AeronControlContext
{
    public ulong PreemptionEpoch;
    public fixed byte PolicyVersionSha256[32];
    public uint EmergencyStopActive;
    public uint AuditHealthy;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct AeronOperationStart
{
    public uint StructSize;
    public uint OperationSchemaVersion;
    public uint OperationKind;
    public uint Flags;
    public ulong CorrelationId;
    public ulong DeadlineMs;
    public AeronControlContext Control;
    public AeronSlice Input;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct AeronDiagnosticRecord
{
    public ulong Sequence;
    public ulong TimestampUnixMs;
    public ulong CorrelationId;
    public uint EventCode;
    public uint Severity;
    public ulong Value;
    public uint DroppedCount;
    public uint Reserved;
    public fixed byte ReservedBytes[464];
}
```

`LibraryImportAttribute` has no `CallingConvention` property. These declarations intentionally use the platform-default Windows x64 convention. If an explicit convention is ever required, use `UnmanagedCallConvAttribute`; do not add a nonexistent `CallingConvention` property.

### 3.14 Managed wrapper and `SafeHandle` lifetime strategy

Phase 1 selects the **audited `DangerousAddRef`/`DangerousRelease` wrapper pattern** because the proposed P/Invoke declarations use raw numeric handles.

- `Aeron.Core.Interop` references `Aeron.Contracts` only.
- `AllowUnsafeBlocks=true` is set for this new Rust-boundary project. Existing documented Windows integration interop in Infrastructure (`DpapiDataProtector` / `LibraryImport`) and Desktop (`Win32SystemTrayService` / `DllImport`) is unchanged.
- Every native handle is wrapped in a `SafeHandle` derivative.
- Raw `AeronNative` methods are private to the adapter and are never called directly by consumers.
- Before reading a numeric handle, the wrapper calls `DangerousAddRef` and checks success.
- The native call executes inside `try`; `DangerousRelease` executes in `finally`.
- If a call needs multiple handles, references are acquired in a documented deterministic order and released in reverse order.
- A raw numeric handle is never cached beyond the protected call scope.
- `SafeHandle.ReleaseHandle` runs only after outstanding references are drained; it calls the appropriate native destroy function and must not throw.
- No handwritten pointer arithmetic exists outside the adapter.
- No direct Rust-native reference exists in `Aeron.Desktop`, `Aeron.Infrastructure`, or `Aeron.Security`.
- The adapter maps statuses to existing managed `Result`/exception conventions without exposing raw native errors.
- The adapter validates all managed-side limits before pinning or marshalling.

This prevents disposal from releasing a native object while an adapter call is in flight. Source-generated `SafeHandle` marshalling remains a future alternative, not the Phase 1 strategy.

### 3.15 ABI acceptance criteria

After separate authorization, all of the following must pass on Windows 11 x64 with the actual Release DLL:

1. C/Rust/C# tests prove every size, alignment, offset, padding, scalar version, signature, and enum value, including the 96-byte `AeronOperationStart`.
2. The PE export table exactly matches the 16-symbol inventory.
3. Missing required exports are refused before engine creation; CI rejects unexpected exports and release verification binds the approved signed hash.
4. ABI/API/limits mismatches, unknown operation kinds, and unsupported operation schemas are refused before an operation handle is created.
5. Handle tests cover wrong kind, stale generation, duplicate destroy, concurrent destroy, generation exhaustion, and zero live handles after 100,000 create/destroy cycles.
6. Buffer tests cover null/zero length, embedded NUL, invalid UTF-8 where applicable, oversized input/output, short-buffer retry, revision mismatch, and single-consumer behavior.
7. Every status code, deterministic failure output, and unknown-code denial is tested.
8. Result retrieval, retrieval-before-destroy, status-only terminal failure, and engine-child destroy ordering are tested.
9. Fuzzing uses valid allocated buffers and proves bounded statuses, no unbounded allocation, and no undefined behavior.
10. `SafeHandle` stress tests prove no native call uses a released handle and no finalizer/in-flight race exists.
11. No process-global last error or native error-object surface exists.

---

## 4. Windows build and packaging design

### 4.1 Exact proposed toolchain

| Component | Proposed pin | Rationale |
|---|---|---|
| Rust | **1.100.1 stable** | Current stable point release found on 2026-12-07; fixes the 1.100.0 iterator-inference regression |
| Edition | **Rust 2024** | Required by the hybrid ADR; enables `#[unsafe(no_mangle)]` export syntax |
| Target | **x86_64-pc-windows-msvc** | Tier 1 with host tools; matches Windows x64 baseline |
| Host tools | **x64** | Avoids x86-hosted linker/tool ambiguity |
| Visual Studio | **2022 17.14 Build Tools** | Final VS2022 release line; MSVC v143 servicing through 2032-01-13 |
| MSVC | **v143 14.44.35211** | Exact supported toolset associated with VS2022 17.14 final |
| Windows SDK | **10.0.26100.0** | Windows 11 SDK component aligned with the 26200 baseline; record installed servicing revision separately |
| Linker | MSVC `link.exe` from the pinned toolset | No MinGW fallback |
| CRT | **Static MSVC CRT** via `+crt-static` | Avoids an unspecified system VC runtime dependency |
| Panic strategy | **unwind** in dev/test/Release | Required for `catch_unwind` containment |

Evidence status as of 2026-12-07:

- **Verified:** Rust 1.100.1 was released; `x86_64-pc-windows-msvc` is Tier 1 with host tools; Rust maps `extern "C"` to the Microsoft x64 convention on that target.
- **Verified:** Microsoft documents MSVC v143 14.44.35211 with Visual Studio 2022 17.14 final and support through 2032-01-13.
- **Proposed:** the exact Rust/MSVC/SDK pin, x64 host tools, static CRT, and VS2022-over-VS2026 servicing choice.
- **Unknown / evidence pending:** the exact runner image, Build Tools installation recipe, installed SDK servicing revision, actual PE imports, and clean-machine load behavior.

The exact runner image or Build Tools installation recipe remains an Owner/supply-chain decision. CI must not rely on an unasserted `windows-latest` toolset for release evidence. No toolchain or binary compatibility is claimed without build evidence.

### 4.2 Proposed toolchain files when implementation is authorized

```toml
# rust-toolchain.toml — design only
[toolchain]
channel = "1.100.1"
profile = "minimal"
components = ["rustfmt", "clippy"]
targets = ["x86_64-pc-windows-msvc"]
```

```toml
# Workspace profile fragment — design only
[profile.dev]
panic = "unwind"
debug-assertions = true
overflow-checks = true

[profile.test]
panic = "unwind"
debug-assertions = true
overflow-checks = true

[profile.release]
panic = "unwind"
opt-level = 3
debug-assertions = false
overflow-checks = true
lto = "thin"
codegen-units = 1
strip = "debuginfo"

[profile.bench]
panic = "unwind"
opt-level = 3
debug-assertions = false
overflow-checks = true
```

Release overflow checks are defense in depth; correctness never depends on them. All FFI-boundary arithmetic is explicitly checked in both profiles.

### 4.3 CRT and linker policy

- Build with `RUSTFLAGS` containing `-C target-feature=+crt-static` for the product target.
- Keep `panic = "unwind"` in the workspace profiles and reject `CARGO_PROFILE_*_PANIC=abort` or `-C panic=abort` in release CI.
- No C++ object, allocator, runtime-owned buffer, or C++ exception may cross the crate boundary.
- Any native static library must be built with the same or older supported MSVC toolset; `/GL` and `/LTCG` inputs require exactly matching build tools.
- Reject unapproved dynamic CRT imports such as `VCRUNTIME*.dll` and `MSVCP*.dll`.
- Record all direct PE imports. System imports must be on a reviewed Windows system allowlist and resolve from the approved Windows system location.
- Any move to dynamic CRT requires a new reviewed packaging decision and updated manifest/SBOM.

### 4.4 Debug/Release matrix

| Configuration | Required use | Required checks |
|---|---|---|
| Rust Debug + managed Debug | Local development and interop debugging | Runtime validation, assertions, all contract tests |
| Rust test + managed test | CI unit/integration tests | Panic hook isolation, layout/state tests |
| Rust Release + managed Release | Shipped candidate and release evidence | Actual Release panic harness, no debug-only safety dependence |
| Release WPF publish | Desktop package | Exact native artifact/dependency set and hashes |
| Clean Windows 11 x64 VM | Install/load smoke | No Visual Studio, Rust, or SDK installed; only approved runtime prerequisites |

Debug native artifacts must never enter release packaging.

### 4.5 DLL dependency policy

The initial Phase 1 target is **one first-party DLL with no non-system dependent DLLs**.

If a dependency is later approved:

1. It must be first-party or explicitly reviewed, licensed, hashed, signed, and inventoried.
2. It must be app-local and flat next to `Aeron.Desktop.exe` and `Aeron.Core.Interop.dll`; no native subdirectory is proposed because Windows dependent-DLL search does not guarantee that layout.
3. It must be preloaded by verified full path in dependency order before the main DLL.
4. Delay-loaded dependencies are prohibited unless separately designed and tested.
5. The loaded-module list must show the expected path and hash for every non-system dependency.
6. Any unexpected app-local module fails closed.

Full-path loading of the top-level DLL alone is insufficient: Windows searches dependent DLLs by module name and may reuse an already-loaded same-named module. The main DLL and any approved dependent must therefore be loaded only by a previously verified full path and then rechecked by path/hash; matching file bytes does not by itself prove the image Windows mapped.

### 4.6 PE import and export verification

Future CI must run `dumpbin /dependents`, `dumpbin /exports`, and import inspection or approved equivalents, then assert:

- machine architecture is `AMD64`;
- canonical DLL name is exact;
- export table exactly matches §3.4;
- no forbidden dynamic CRT or unapproved non-system import exists;
- every approved dependency appears in the manifest and SBOM;
- no Debug native artifact is packaged;
- file size and SHA-256 match the trusted manifest.

### 4.7 Native packaging layout

```text
artifacts/publish/win-x64/
  Aeron.Desktop.exe
  Aeron.Desktop.dll
  Aeron.Core.dll
  Aeron.Core.Interop.dll
  Aeron.Contracts.dll
  Aeron.Security.dll
  Aeron.Infrastructure.dll
  aeron_core_ffi.dll
  aeron-native-manifest.json
  <approved dependent DLLs, if any>
  <SBOM and provenance evidence>
```

The publish step must copy the exact Release DLL and approved dependencies, not rely on accidental probing. Test output directories must receive the same matched set through an explicit test-only copy step.

### 4.8 Clean-Windows validation

A clean Windows 11 25H2 x64 VM must:

- have no Rust, Visual Studio, Windows SDK, or developer command prompt;
- install only the approved application and runtime prerequisites;
- launch from a working directory different from the application directory;
- resolve only the approved app-local native set;
- pass handshake, create/start/poll/cancel/shutdown, diagnostics, and disposal smoke tests;
- show no unexpected module path or hash;
- produce no secret, private path, or panic payload in logs or crash metadata.

### 4.9 Owner-approval dependencies

The following remain unresolved: exact CI runner/image pin, code-signing publisher and certificate custody, manifest/catalog trust mechanism, approved system-DLL allowlist, supply-chain exception process, release provenance policy, and clean-VM evidence acceptance.

---

## 5. Native loading security

### 5.1 Threat model

The loader protects against accidental or malicious substitution, wrong architecture, stale loaded modules, missing dependencies, version mismatch, and path probing. It assumes the Windows user cannot modify the installed application directory. It does **not** protect against an administrator who can replace the entire installation and its trust anchor, nor does it make native code a sandbox.

### 5.2 Controlled application-directory sequence

```mermaid
sequenceDiagram
    participant C as C# composition
    participant L as AeronNativeLoader
    participant F as App-local files
    participant W as Windows loader
    participant N as aeron_core_ffi.dll

    C->>L: Initialize(baseDirectory, trustMode)
    L->>L: Validate canonical base path and ACL assumptions
    L->>F: Read trusted manifest/catalog
    L->>F: Verify signatures, architecture, sizes, SHA-256
    L->>F: Preload approved dependencies by full path
    L->>W: Load verified main DLL by full path
    W-->>L: Native module handle
    L->>L: Register per-assembly DllImportResolver
    L->>N: TryGetExport all 16 required symbols
    L->>N: Call ABI/API/limits handshakes
    L->>L: Verify loaded module paths/hashes and dependency closure
    L-->>C: Initialized adapter or fail-closed diagnostic
    C->>N: Create engine only after success
```

Required order:

1. Construct `Path.Combine(AppContext.BaseDirectory, "aeron_core_ffi.dll")`; reject path traversal, reparse-point surprises, and non-canonical paths.
2. Read the trusted manifest through the approved trust anchor.
3. Verify ACL assumptions: standard users cannot modify the app directory; administrative replacement requires reinstall/update and a new approved manifest.
4. Verify every file's architecture, size, SHA-256, and release signature policy.
5. Open each file with read sharing that denies write/delete replacement, hash the same open handle, and keep the handle open through load and loaded-module verification.
6. Preload approved non-system dependencies by full path in topological order.
7. Detect any already-loaded module whose name matches the main DLL or a transitive dependency. If present, require the exact expected path/hash; otherwise fail closed.
8. Load the main DLL by verified full path.
9. Register `NativeLibrary.SetDllImportResolver` for the interop assembly before any `LibraryImport` call. The resolver returns the already loaded handle only for the canonical name and never probes or loads.
10. Preflight every required export with `NativeLibrary.TryGetExport`.
11. Call the three scalar handshakes.
12. Enumerate the Rust dependency closure and verify each non-system module's canonical path/hash against the manifest. Do not reject unrelated legitimate process modules.
13. Only then permit engine creation.

No fallback to current directory, user temp, registry, PATH, or implicit probing is permitted after any failure.

### 5.3 Trusted manifest format

`PROPOSED` canonical format: UTF-8 JSON, no duplicate keys, sorted file entries, lowercase SHA-256 hex, relative paths only, no absolute paths, secrets, user text, or provider data.

```json
{
  "schema_version": 1,
  "artifact_set_id": "aeron-core-native-1.0.0",
  "architecture": "AMD64",
  "abi_version": 65536,
  "api_version": 65536,
  "limits_version": 65536,
  "files": [
    {
      "role": "main",
      "relative_path": "aeron_core_ffi.dll",
      "size_bytes": 0,
      "sha256": "<64 lowercase hex characters>",
      "publisher_subject": "<approved publisher subject>"
    }
  ]
}
```

The example's zero size and placeholder hash are schema illustrations, not artifact claims.

Trust-anchor proposal:

- **Release:** the manifest or a catalog containing its hash is signed/trusted through an Owner-approved mechanism; the managed interop assembly, main DLL, and every dependent DLL are Authenticode-verified against the approved publisher.
- **Development/test:** an explicit test-only trust mode may use a local manifest and synthetic artifacts, but it must be compile-time/configuration isolated, visibly reported, and impossible to enable in a production build.
- **No production bypass:** hash equality alone is not a trust decision.

The exact signing publisher, certificate custody, catalog format, and update/rotation process remain Owner decisions.

### 5.4 Hash, signature, and ACL policy

- SHA-256 is required for every native file and the manifest/catalog.
- Signatures are required for release candidates and must match the approved publisher.
- Local development may use test-only trust; production must never silently fall back to it.
- App-directory ACLs must deny standard-user write/delete.
- Data under `%LOCALAPPDATA%` remains current-user protected, but the application install directory is a separate trust assumption.
- Any mismatch, missing signature, untrusted publisher, stale file, or unexpected module in the Rust dependency closure fails closed with a fixed redacted diagnostic. Unrelated process modules are outside this check.

### 5.5 Dependent-DLL policy

Windows can satisfy a dependent import from the loaded-module list even when the top-level DLL was loaded by full path. Therefore:

- parse and approve the dependency closure before loading;
- preload non-system dependencies by verified full path in dependency order;
- prohibit delay-load dependencies in Phase 1;
- after load, compare each non-system module in the Rust transitive dependency closure by canonical path and file hash to the manifest;
- reject a same-named module already loaded from another path when that name is the main DLL or a transitive dependency;
- reject an app-local module in that closure if it is absent from the manifest;
- do not reject unrelated legitimate application modules such as the existing SQLite native library;
- allow system DLLs/API sets only from the approved Windows system location and record them in provenance.

### 5.6 Required negative tests

| Test | Expected result |
|---|---|
| Missing main DLL | Fail closed before engine creation |
| Corrupt main DLL | Hash/signature/load failure; no fallback |
| Wrong-architecture DLL | Reject before load |
| Hash mismatch | Reject |
| Untrusted release signature/publisher | Reject |
| Export missing | Reject during preflight |
| Unexpected export | Reject in CI exact PE-table comparison; runtime Phase 1 preflight checks required symbols only |
| ABI/API/limits mismatch | Reject before engine creation |
| Stale same-named module already loaded | Reject unless exact path/hash match |
| Substituted main DLL after verification | Denied by handle sharing/ACL and post-load identity check |
| Substituted dependent DLL | Reject before or immediately after load |
| Missing dependency | Reject; no PATH/current-directory fallback |
| Unexpected app-local module in Rust dependency closure | Reject |
| Unrelated legitimate application native module | Ignore by the Rust loader; remain subject to their own existing controls |
| Current directory contains malicious DLL | Ignored |
| Test-only trust mode in production build | Build/startup rejection |
| Resolver called before initialization | Fixed fail-closed error; no implicit load |
| Repeated initialization/disposal | Idempotent; no duplicate resolver registration or handle leak |

---

## 6. Lifecycle and concurrency

### 6.1 Investigation of the existing five-second hook behavior

`AppLifecycleCoordinator` defines `ShutdownHookTimeout = TimeSpan.FromSeconds(5)` at line 26 and creates a five-second `CancellationTokenSource` for each hook at line 513. However, line 516 directly awaits the hook:

```csharp
using var timeoutCts = new CancellationTokenSource(ShutdownHookTimeout);
await hooks[i](timeoutCts.Token).ConfigureAwait(false);
```

**Finding:** the five-second value is cooperative, not enforced. A hook that ignores its token can block teardown beyond five seconds. The native design must not claim that the coordinator guarantees a hard bound.

### 6.2 Preserved lifecycle semantics

The existing coordinator:

- cancels the root shutdown token immediately on stop/startup rollback;
- runs shutdown hooks in LIFO order;
- catches and logs hook exceptions;
- transitions to `Stopped` after hooks if no earlier failure prevents it;
- disposes the lifecycle, then the security kernel, then flushes/disposes the logger in `AeronFoundationHost.DisposeAsync`.

The native hook must self-bound. Because the current clean-stopped behavior is insufficient after unresolved native shutdown, §6.7 proposes an explicit lifecycle/host change for Owner review; it is not implemented or approved by this pack.

### 6.3 Bridge M2 root cancellation and authority changes

`Aeron.Core.Interop` remains independent of `Aeron.Security`. `Aeron.Core` composition reads the M2 state and passes only a non-secret control snapshot to the bridge:

| Signal | C# source | Native/bridge action |
|---|---|---|
| Root shutdown cancellation | `IAppLifecycle.ShutdownToken` | Stop new submissions immediately; request cancellation for all active operations |
| Preemption epoch | `PreemptionState.PreemptionEpoch` | Cancel pending/active native work when the epoch changes |
| Emergency stop | `PreemptionState.IsEmergencyStopActive` | Deny new work and request cancellation; do not clear M2 latch |
| Policy-version change | SHA-256 of `IdentityAuthority.PolicyVersion.Value` | Cancel work captured under the old digest |
| Audit failure | `SecurityKernel.IsOperational` / `Audit.IsHealthy` | Deny new work, cancel active work, fail closed |
| Native cancellation acknowledgement | Operation poll state | Complete managed task only after terminal native acknowledgement or explicit deadline failure |

The raw policy string, Owner evidence, session identifiers, credentials, and audit contents never cross FFI. The 32-byte policy digest and epoch are non-secret control data.

At operation start, native code independently rejects `emergency_stop_active == 1` with `PolicyDenied` and `audit_healthy == 0` with `Unavailable`. It stores the epoch and policy digest with the operation. Because the native DLL has no authority feed, C# remains responsible for observing later epoch/digest/audit/emergency-stop changes and calling `aeron_operation_cancel`; native code must not infer that unchanged input means unchanged authority.

The managed monitor must observe authoritative changes and propagate cancellation within a proposed p95 budget of 50 ms. This budget is subject to Owner approval and benchmark evidence.

### 6.4 Cancellation compliance

Native cancellation is cooperative:

- no forced thread termination;
- workers check cancellation at bounded checkpoints;
- cancellation is idempotent;
- queued operations can be cancelled without starting;
- running operations acknowledge within 2 seconds for Phase 1 workloads;
- cancellation acknowledgement wins over a not-yet-published normal completion;
- terminal success remains terminal;
- a caller cancellation token cannot erase an already-running operation;
- the managed task reaches a terminal state only after native terminal acknowledgement or an explicit deadline-driven failure;
- a native deadline timeout does not release the operation handle until the terminal state is observed and the operation is safely destroyed.

The bridge never uses `Task.Run` per operation and never blocks the WPF Dispatcher. Phase 1 has no native blocking-wait export; tests use a bounded managed polling helper around `aeron_operation_poll`.

### 6.5 Shutdown hook budget

The native hook has a total **4.5 s** monotonic budget, leaving 0.5 s inside the coordinator's cooperative 5 s token:

| Phase | Budget | Required behavior |
|---|---:|---|
| Stop submissions and request cancellation | 50 ms | Atomic stop-accept; cancel active operations |
| Native grace | 3,000 ms | Poll terminal states and join workers; one shared deadline |
| Diagnostics drain | 250 ms | Drain up to the bounded queue; count dropped remainder |
| Ordered child/engine destruction | 1,000 ms | Operations → results → engine, only when safe |
| Margin and redacted failure reporting | 200 ms | Return before 4.5 s; no payload logging |
| **Total** | **4,500 ms** | Hard internal deadline |

The 3-second native grace includes worker join. It is not followed by an unbounded join. If terminal acknowledgement or safe release is not proven, the hook reports a fixed lifecycle failure, leaves handles and the DLL owned for process exit, and does not claim clean shutdown.

### 6.6 Shutdown sequence

```mermaid
sequenceDiagram
    participant L as AppLifecycleCoordinator
    participant B as Managed bridge
    participant N as Native engine
    participant D as Diagnostic sink

    L->>L: Cancel root shutdown token
    B->>B: Stop accepting submissions
    B->>N: Cancel active operations
    B->>N: aeron_engine_shutdown(engine)
    loop until Ready/Failed or 3 s grace expires
        B->>N: aeron_engine_shutdown_poll
    end
    alt Ready
        B->>D: Drain bounded diagnostics
        B->>N: Destroy terminal operation handles
        B->>N: Destroy result handles
        B->>N: Destroy engine
        B-->>L: Complete within 4.5 s
    else Failed or budget exhausted
        B->>D: Fixed redacted lifecycle failure
        B-->>L: Report failure before 4.5 s
        Note over B,N: Do not free running handles, destroy engine, or unload DLL
    end
```

Diagnostics are drained before logger disposal. The DLL is never dynamically unloaded in the initial design.

### 6.7 Proposed native-shutdown failure semantics — `RUST-OD-11` awaiting Owner decision

The current coordinator catches hook exceptions and can still transition to `Stopped`; `AeronFoundationHost.DisposeAsync` then disposes security and logger. The following proposal resolves the design gap but remains **`PROPOSED — AWAITING OWNER DECISION`**:

1. The native shutdown hook returns a typed failure signal when terminal acknowledgement, worker join, or safe child/engine release is not proven within the 4.5 s budget.
2. `AppLifecycleCoordinator` records the failure, transitions `Stopping → Faulted`, and does not journal or log a clean `Stopped` state.
3. Remaining shutdown hooks are skipped unless explicitly marked safe after native-shutdown failure. The default is skip.
4. `AeronFoundationHost.DisposeAsync` detects the native-shutdown failure, flushes redacted diagnostics, and does **not** dispose the security kernel or logger; they remain alive until process exit.
5. The unresolved engine, operation/result handles, pinned buffers, and DLL remain owned. No forced destroy or dynamic unload is attempted.
6. Native-dependent operations remain denied if the process does not exit immediately.
7. Process exit is the final release boundary for resources that cannot be safely released earlier.

This requires separately authorized changes to `AppLifecycleCoordinator`, `AeronFoundationHost`, lifecycle tests, and shutdown-hook contracts. It does not authorize those changes in Mission 11.

**Required acceptance tests:**

- inject a native workload that does not acknowledge cancellation within 3 seconds;
- prove the hook returns before 4.5 seconds;
- prove the lifecycle becomes `Faulted`, not `Stopped`;
- prove no clean-stopped journal entry or log message is emitted;
- prove engine/child handles and the DLL remain loaded;
- prove security and logger are not disposed before process exit;
- prove redacted failure diagnostics are flushed;
- prove repeated disposal is idempotent;
- prove the normal `Ready` path still destroys children and engine in order.

### 6.8 Lifecycle acceptance criteria

- Root cancellation propagates to queued and running operations.
- Preemption epoch, emergency stop, policy digest, and audit failure each cancel/deny as specified.
- Cancellation at queued/running/result-retrieval/shutdown boundaries is deterministic.
- Native acknowledgement is ≤2 s for Phase 1 workloads.
- Worker join completes within the 3 s native grace.
- The hook returns within 4.5 s and never blocks the Dispatcher.
- Diagnostics drain before logger disposal on the clean path.
- On unresolved native shutdown, the host enters `Faulted`, emits no clean-stopped claim, and retains security/logger until process exit.
- No logger/security dependency is used after authorized teardown.
- Unresolved work is denied; no handle or DLL is forcibly freed.
- The actual lifecycle behavior, including the current cooperative timeout limitation and the proposed failure path, is covered by tests and documentation.

---

## 7. Diagnostics and crash handling

### 7.1 Structural field allowlist

Native diagnostics may contain only:

| Field | Rule |
|---|---|
| `sequence` | Monotonic per engine |
| `timestamp_unix_ms` | UTC milliseconds; no private path or user data |
| `correlation_id` | Bounded opaque nonzero ID for operation events; `0` for engine events |
| `event_code` | Fixed allowlisted `uint32_t` |
| `severity` | Fixed enum `0..4` |
| `value` | Event-specific bounded integer: status, size, duration, count, or queue depth |
| `dropped_count` | Cumulative overflow count |
| `reserved` / `reserved_bytes` | Zero |

There is no native free-text field and Phase 1 has no native error-message object. Managed code maps fixed status codes to fixed redacted messages. No payload bytes, user text, paths, URLs, provider responses, panic payloads, Rust type names, credentials, tokens, or key material may enter native diagnostics or crash metadata.

### 7.2 Diagnostic event codes

| Code | Event | Severity range | Permitted `value` |
|---:|---|---|---|
| 1 | Engine created | Info | Worker count |
| 2 | Engine destruction requested | Info | Active child count |
| 3 | Shutdown started | Info | Active operation count |
| 4 | Shutdown ready | Info | Terminal operation count |
| 5 | Shutdown failed | Error | Fixed failure status |
| 6 | Operation queued | Debug | Queue depth |
| 7 | Operation running | Debug | Worker index |
| 8 | Operation succeeded | Info | Result size |
| 9 | Operation failed | Error | Terminal status |
| 10 | Operation cancelled | Warning | Terminal status |
| 11 | Operation timed out | Warning | Elapsed ms |
| 12 | Cancellation requested | Warning | Reason category |
| 13 | Cancellation acknowledged | Info | Elapsed ms |
| 14 | Result retrieved | Debug | Result size |
| 15 | Reserved — not emitted in Phase 1 | — | — |
| 16 | Handle rejected | Warning | Handle kind |
| 17 | Limit exceeded | Warning | Limit identifier |
| 18 | Diagnostic queue overflow | Warning | Dropped count |
| 19 | Panic contained | Critical | Fixed status |
| 20 | Engine poisoned | Critical | Fixed status |

Unknown event codes or severities are rejected by the managed drain adapter.

### 7.3 Bounded queues and drain behavior

- 4,096 records per engine; 512 bytes per record.
- At most 2 MiB of diagnostic record storage per engine and 8 MiB for four engines.
- Drop-oldest on overflow; increment a fixed overflow counter and emit event 18 when possible.
- `aeron_diagnostics_drain` copies at most 64 records or caller capacity per call.
- Drain never blocks, allocates unbounded memory, transfers ownership, or invokes callbacks.
- C# drains periodically, on terminal events, and during shutdown, then forwards fixed records through the existing redacting logger.
- If records remain at the shutdown drain deadline, they are dropped and counted without payloads.

### 7.4 Secret-redaction boundaries

1. **Structural native boundary:** secret-classified material is prohibited before FFI. Approved synthetic payload bytes may cross only as operation input/output and never as diagnostics.
2. **Fixed status boundary:** Phase 1 has no native error text. C# maps status codes to fixed managed messages.
3. **Managed redaction:** C# remains the authoritative log sink and applies `RedactionFilter` to all forwarded records.
4. **Audit boundary:** native diagnostics are not audit authority; M2 audit remains C# and fixed-code only.
5. **Crash boundary:** crash metadata contains only fixed event/status/version/hash identifiers, never memory dumps by default.
6. **Retention boundary:** diagnostic mode, dump collection, retention, and access require Owner approval.

Pattern redaction is not a substitute for structural exclusion. Opaque DPAPI/AES-GCM bytes cannot be reliably recognized by pattern filters.

#### 7.4.1 Scoped D2-10 native-diagnostics policy — `RUST-OD-14` awaiting Owner decision

The Phase 1 subset proposed for Owner approval is:

- native diagnostics contain only the fixed structural fields in §7.1;
- no native free-text or error-message channel exists;
- no vault bytes, DPAPI/AES-GCM material, credentials, tokens, key material, payload bytes, user documents, private paths, provider responses, or panic payloads may enter native diagnostics or crash metadata;
- C# `RedactionFilter` remains a secondary control, not the primary boundary;
- canary tests cover native queues/drains, managed logs, stderr, panic output, crash metadata, and retained buffers;
- the broader D2-10 questions about vault/state-file ACL hardening and optional key fingerprints remain unresolved and are not decided here.

This scoped policy is **`PROPOSED — AWAITING OWNER DECISION`**. It does not amend `M2-DECISION-REGISTER.md`.

### 7.5 Panic containment

- Every exported entry point is wrapped in a panic-containment boundary except the three allocation-free, panic-free version functions.
- `panic = "unwind"` is mandatory in development, test, and Release.
- A single process-wide initializer owns the Rust panic hook under a lock.
- The production hook emits at most fixed event code 19; it does not print payload/source, allocate, acquire FFI locks, call C#, or reenter diagnostics.
- Test hooks are scoped and restored under the same lock; parallel tests cannot race global hook replacement.
- Ordinary panics return `PanicContained` or `Internal`, poison the affected operation/engine, and leave the process alive.
- Abort, double panic, stack overflow, access violation, and fatal runtime failure may still terminate the process.

### 7.6 Fatal-crash behavior and no-secret evidence

- Managed `AppDomain.UnhandledException` handlers are not native crash containment.
- Concrete process supervision/restart is a **Gate-C requirement**. A WPF application is not assumed to supervise its own fatal process crash.
- Until a supervisor is approved and evidenced, the limited claim is redacted crash reporting plus fail-closed behavior on the next launch.
- Crash dumps and native stderr are disabled by default.
- Any dump collection requires an Owner-approved retention/access policy and a new security review.
- On abnormal exit, restart is fail-closed: native-dependent features stay disabled until loader trust/version preflight succeeds; pending work is not presumed complete; M2 re-establishes session/audit state through existing authority.
- No panic payload, raw private path, secret, or provider response may appear in crash evidence.

### 7.7 Diagnostics acceptance criteria

- Canary-secret tests scan approved synthetic FFI payloads, diagnostic queues/drains, managed logs, native stderr, panic output, crash metadata, and retained buffers.
- Queue overflow is bounded and counted.
- Every event uses only allowlisted fields.
- The actual Release DLL contains ordinary panics without payload leakage.
- Fatal faults follow the approved Gate-C supervision design or the limited next-launch fail-closed behavior; no self-supervision is claimed.
- The scoped D2-10 native-diagnostics policy remains proposed until the Owner records `RUST-OD-14`; broader D2-10 state/vault policy remains unresolved.

---

## 8. CI and architecture-test plan

### 8.1 Current gates that must be preserved

| Gate | Current assertion | Future rule |
|---|---|---|
| Total `.csproj` count | Exactly 10 | Exactly 12 after adding interop source + test projects |
| Solution membership | `Aeron.sln` contains the current 10 projects | Add both new projects to `Aeron.sln` so build/test/publish discovery is explicit |
| Source project set | Exactly five named projects | Exactly six; add `Aeron.Core.Interop` only |
| Project references | Exact acyclic graph | Extend exact graph; do not weaken assertions |
| Headless projects | Contracts, Security, Infrastructure, Core are `net10.0`/no WPF | Add Interop to the same headless checks |
| Security isolation | Security references Contracts only; no `LibraryImport`/`DllImport` | Unchanged |
| TRX assemblies | Exactly five | Exactly six; explicitly require `Aeron.Core.Interop.Tests` |
| Security test floor | `Aeron.Security.Tests` executed ≥60 | Unchanged |
| Total passing floor | ≥110 | Unchanged; raise only by separate reviewed decision |
| Existing hygiene/security/render/T9 gates | Mandatory | Unchanged and additive |

### 8.2 Exact future project graph

```text
Aeron.Desktop
  -> Aeron.Contracts
  -> Aeron.Core
  -> Aeron.Security

Aeron.Core
  -> Aeron.Contracts
  -> Aeron.Infrastructure
  -> Aeron.Security
  -> Aeron.Core.Interop

Aeron.Core.Interop
  -> Aeron.Contracts

Aeron.Infrastructure
  -> Aeron.Contracts
  -> Aeron.Security

Aeron.Security
  -> Aeron.Contracts

Aeron.Contracts
  -> none
```

`Aeron.Desktop` must not reference `Aeron.Core.Interop` directly. `Aeron.Security` must not reference it. `Aeron.Infrastructure` must not reference it.

### 8.3 Exact architecture-test changes when authorized

In `tests/Aeron.Architecture.Tests/ArchitectureTests.cs`:

1. Change `Assert.Equal(10, allProjects.Length)` at line 77 to `Assert.Equal(12, allProjects.Length)`.
2. Add `"Aeron.Core.Interop"` to `ExpectedMilestone1SourceProjects` at lines 43–51, preserving ordinal sorting.
3. Add exact reference assertions:
   - `Aeron.Core.Interop` → `Aeron.Contracts` only;
   - `Aeron.Core` → `Aeron.Contracts`, `Aeron.Core.Interop`, `Aeron.Infrastructure`, `Aeron.Security`;
   - all existing reference assertions remain.
4. Add `src/Aeron.Core.Interop/Aeron.Core.Interop.csproj` to `headlessProjects`; require `net10.0` and no `UseWPF`.
5. Add a source-policy assertion that **new Rust-boundary** interop is confined to `Aeron.Core.Interop`. Preserve existing documented Windows integration interop in `Aeron.Infrastructure` (including DPAPI `LibraryImport`) and `Aeron.Desktop` (Win32 `DllImport`). `Aeron.Security` remains free of `LibraryImport`, `DllImport`, native references, and any reference to `Aeron.Core.Interop`.
6. Add Rust-specific architecture checks for Cargo manifests: no forbidden agent/LLM packages, no floating git dependencies, committed lockfile, canonical `[lib]` name, and no direct network/file/tool effect path in early phases.
7. Preserve all existing governance, documentation, WPF, package, model-weight, and source-policy assertions.

No test may be disabled, skipped broadly, or replaced with a weaker count.

### 8.4 Exact CI workflow changes when authorized

In `.github/workflows/ci-windows.yml`:

1. Keep the existing .NET setup, hygiene, XAML, C# structure, T9, restore, build, test, publish, render, and layout steps.
2. Add `Aeron.Core.Interop` and `Aeron.Core.Interop.Tests` to `Aeron.sln` before managed build/test discovery.
3. Install Rust **1.100.1** and target `x86_64-pc-windows-msvc`; assert `rustc 1.100.1`, Cargo version, MSVC 14.44.35211, and SDK 10.0.26100.0.
4. Initialize the x64 MSVC environment from the pinned Build Tools installation.
5. Add `cargo fmt --check`.
6. Add `cargo clippy --workspace --all-targets -- -D warnings`.
7. Add `cargo test --workspace` and `cargo test --workspace --release`.
8. Add `cargo build --workspace --release --target x86_64-pc-windows-msvc` with static CRT flags.
9. Add C/Rust/C# ABI conformance and PE export/import checks against the exact 16-symbol inventory.
10. Run `dotnet restore Aeron.sln` and `dotnet build Aeron.sln -c Release --no-restore -warnaserror` before copying native artifacts.
11. Copy the exact Release DLL/dependency set into the interop test output **before** `dotnet test Aeron.sln -c Release --no-build`.
12. Run `Aeron.Core.Interop.Tests` against that actual Release DLL.
13. Copy the same matched native set into `artifacts/publish/win-x64` before `dotnet publish src/Aeron.Desktop/Aeron.Desktop.csproj -c Release -r win-x64 --self-contained false -warnaserror -o artifacts/publish/win-x64`; publish must not silently replace the reviewed native set.
14. Change the TRX gate from exactly five to the six named assemblies in §8.5; validate the explicit set, not only the count.
15. Preserve the ≥60 security executed floor and ≥110 total passing floor.
16. Add native manifest/hash, SBOM, audit/licence, provenance, and clean-Windows smoke artifacts.
17. Upload Rust test evidence separately; Rust results do not masquerade as managed TRX assemblies.

The three D2-10 workflows remain separate non-production spike/reproducibility workflows and are not repurposed as Rust release evidence.

### 8.5 TRX discovery

The future gate must require these six managed assemblies explicitly:

```text
Aeron.Architecture.Tests
Aeron.Core.Tests
Aeron.Core.Interop.Tests
Aeron.Desktop.Tests
Aeron.Infrastructure.Tests
Aeron.Security.Tests
```

It must reject duplicates, missing assemblies, zero executed interop tests, failed tests, and skipped security coverage below the existing floor.

### 8.6 Rust jobs

| Job | Required evidence |
|---|---|
| `rust-validate` | fmt, Clippy, dev tests, Release tests, no abort override |
| `native-build` | Pinned toolchain, static CRT, Release `cdylib`, PE imports/exports |
| `abi-conformance` | C/Rust/C# layouts, versions, exact export inventory |
| `managed-interop` | Actual DLL contract tests, SafeHandle/lifetime tests, bounded scheduler tests |
| `package` | DLL/dependency copy, manifest hashes, SBOM, provenance |
| `clean-windows-smoke` | Clean Windows 11 x64 load/run with no developer tools |

### 8.7 SBOM, auditing, and provenance

- Commit `Cargo.lock`; prefer the standard library and minimal dependencies.
- No floating git dependencies; pin commit SHA if unavoidable.
- Pin exact `cargo audit`, `cargo deny`, and SBOM-tool versions in the authorized implementation; this pack does not invent versions or approvals.
- Fail on unaccepted vulnerable or incompatible-license dependencies.
- Record reviewed exceptions with expiry and Owner/supply-chain approval.
- Generate an SBOM including transitive crates and native dependencies.
- Record source SHA, Rust/Cargo/MSVC/SDK versions, target, flags, lockfile hash, every DLL SHA-256, manifest/catalog hash, runner image identity, and build command.
- Compare two clean isolated builds for byte-identical DLL hashes; investigate nondeterminism rather than claiming reproducibility in advance.
- Consider verified `cargo vendor` for release reproducibility.

### 8.8 CI acceptance criteria

- All old and new jobs pass together.
- `Aeron.sln`, project/reference, and six-named-TRX changes are explicit and reviewed.
- Native build/copy completes before managed interop tests and publish.
- Test/publish outputs contain the exact approved 16-export native set and hashes.
- No Debug native artifact is packaged.
- The Release panic harness runs against the shipped DLL.
- Clean-Windows load succeeds without developer tools.
- SBOM, audit/licence results, and provenance are attached to the release candidate.

---

## 9. First migration selection

### 9.1 Mandatory non-selection

`OsBaselineEvaluator.EvaluateHost` in `src/Aeron.Infrastructure/SystemServices.cs` **remains in C#**. It is a rare Windows-integration eligibility check, not a demonstrated CPU, allocation, concurrency, or lifecycle hotspot. Moving it would add native load, ABI, packaging, and crash surface without proven benefit. It may be used only in a separately authorized default-off parity exercise.

### 9.2 Candidate inspection

| Candidate | Benefit hypothesis | Complexity | Dependencies | FFI overhead | Decision |
|---|---|---|---|---|---|
| `CoreEventBus` | Could provide native routing/concurrency primitives | High: .NET delegates, subscription identity, exception isolation, ordering, disposal | Managed callbacks or complex callback ABI | High per event; callback boundary risk | **Do not select** |
| `IntentClassifier` | Pure keyword classification | Low | None beyond std; existing attribution must be preserved | High relative to tiny per-query work; no batch API | **Do not select** |
| `Scoring` | Potential vector/scalar throughput | Medium: NaN/infinity, dimensions, floating-point parity | None beyond std; existing attribution | High per candidate unless a batch ABI is designed | **Defer** |
| `RelevanceGate` | Deterministic policy-support rules | Low | None | High relative to branch logic; policy-sensitive | **Do not select** |
| `MemoryExtractionPolicy` | Deterministic eligibility rules | Low | None | High relative to tiny check | **Do not select** |
| `DocumentChunker` | Potential sustained ingestion throughput and allocation reduction | Medium-high: exact UTF-16 length, whitespace, newline, long-paragraph, and unresolved surrogate semantics | Rust std only; no third-party crate required | One operation per document with several short FFI transitions; bounded input/output copy | **Defer; synthetic-only default-off parity candidate after separate authorization** |

### 9.3 Deferred candidate: `DocumentChunker`

**Status:** deferred to a later gate. Any future parity/benchmark harness must be synthetic-only, default-off, and separately authorized. It is not a Phase 1 operation kind, not production migration approval, and does not enable memory or real-document processing.

**Responsibility proposed for Rust:**

- deterministic chunk splitting only;
- blank-line paragraph grouping;
- paragraph packing with two newlines;
- overlong paragraph splitting at equivalent whitespace where possible;
- UTF-16 code-unit length semantics matching the current C# reference behavior;
- surrogate-pair behavior **not yet selected**: the current C# implementation can split a pair at a `char` boundary, while ordinary UTF-8 cannot represent the resulting lone surrogate;
- bounded output and deterministic ordering.

No exact-parity claim is made. A future proposal must either preserve current C# behavior with an explicitly approved representation or separately authorize a C# reference fix that prevents surrogate splitting, then define parity against that corrected reference.

**Layering rule:** although the reference implementation currently lives in `Aeron.Infrastructure.Memory`, any future Rust-backed contract adapter must be composed through `Aeron.Core` / `Aeron.Core.Interop`. `Aeron.Infrastructure` remains C# and must not acquire a direct Rust dependency.

**Responsibilities retained in C#:**

- document ID/file-name validation;
- format detection;
- binary and UTF-8 validation;
- BOM handling;
- RTF stripping;
- newline normalization and final trim;
- SHA-256 and metadata construction;
- chunk ID construction;
- storage, lifecycle, cancellation policy, and security classification.

**Benefit hypothesis:** one native operation can process a document up to 1 MiB and return bounded chunks, amortizing FFI overhead across the document rather than per chunk. The operation still uses start/poll/result/copy/destroy transitions. Rust may reduce sustained allocation/throughput cost, but no improvement is claimed before measurement.

**Complexity:** C# uses UTF-16 `char` lengths and substring boundaries; Rust strings are UTF-8. Exact parity requires explicit UTF-16 code-unit counting, whitespace equivalence, newline handling, and surrogate-pair boundary tests. This is materially harder than a simple ASCII splitter.

**Dependencies:** Rust standard library only. No crate is proposed. Existing file attribution remains applicable; any port must preserve `THIRD_PARTY_NOTICES.md` obligations.

**FFI overhead:** one start/poll/result sequence per document, one pinned input up to 1 MiB, and one result copy up to 64 MiB. It must not become one FFI call per chunk.

**Production blockers:**

- D2-11 and OD-1–OD-8 remain unresolved;
- memory remains disabled by default and real-document processing is prohibited;
- no production consumer is approved;
- surrogate/reference semantics and a byte-for-byte parity corpus must be approved;
- benchmark budgets must be approved;
- rollback to the C# implementation must be proven;
- Owner acceptance is required before production enablement.

### 9.4 Differential and benchmark plan

- Capture the C# implementation as the reference before migration.
- Generate corpora covering ASCII, multi-byte Unicode, combining marks, surrogate pairs, CRLF/LF, blank lines, tabs, long words, long paragraphs, maximum chunk sizes, and randomized text.
- Compare exact chunk text, order, and UTF-16 length; do not use tolerance.
- Test invalid/oversized inputs and cancellation at document boundaries.
- Benchmark Release builds with 1,000 warm-up iterations, at least 10,000 measured iterations, five repeated runs, fixed hardware/build configuration, and p50/p95/p99 plus allocation and peak memory.
- Proposed promotion threshold: at least 20% p95 latency or throughput improvement at equal-or-better p99, unless the Owner approves a different numeric benefit in advance.
- Any unexplained p99 regression, memory growth, parity failure, or missed deadline blocks promotion and requires rollback.

### 9.5 Proposed Phase 1 budget set — `RUST-OD-10` awaiting Owner approval

The following reconciles hybrid ADR §12.3 with the separate authority-propagation proposal. All values remain **`PROPOSED — AWAITING OWNER APPROVAL`**; none is silently selected.

| Metric | Proposed threshold | Source/meaning |
|---|---:|---|
| Small-call FFI overhead | p50 ≤ 1 ms; p95 ≤ 2 ms; p99 ≤ 5 ms | Hybrid ADR §12.3; excludes native workload |
| Native terminal → managed continuation | p95 ≤ 20 ms | Hybrid ADR §12.3 async-notification budget |
| Authoritative M2 change → native cancellation request | p95 ≤ 50 ms | Separate authority-monitor proposal; not the same interval as the 20 ms bridge notification |
| Cancellation acknowledgement | ≤ 2 s | Phase 1 workload bound |
| Native shutdown grace, including worker join | ≤ 3 s | Shared native deadline |
| Managed native shutdown hook | ≤ 4.5 s | Internal monotonic budget |
| Performance-driven benefit | ≥20% p95 latency or throughput improvement at equal-or-better p99 | Hybrid ADR §12.3 |
| Allocation-driven benefit | ≥20% fewer combined managed+native allocated bytes per operation | Hybrid ADR §12.3 |
| Memory/startup regression | Steady-state and peak working set ≤5% above baseline; native initialization ≤50 ms | Hybrid ADR §12.3 |
| Stop rule | Any unexplained p99 regression, memory growth, missed deadline, or parity failure blocks promotion | Hybrid ADR §12.3 |

The 20 ms and 50 ms budgets measure sequential but distinct segments. No combined numeric threshold is invented; reports must show each distribution and the end-to-end authority-change-to-managed-cancellation distribution. The Owner may approve, replace, or reject this set before Phase 1 design approval.

---

## 10. Owner decision register

No row below is approved. No named engineering or security owner is assigned because no evidence of an appointment exists. Gate labels mean: **A** before Phase 1 design approval, **B** before Phase 1 implementation, **C** before production release of the affected capability, **D** later milestone. The companion brief contains exact questions, options, trade-offs, and evidence requirements.

| ID | Decision required | Status | Earliest gate | Evidence/record needed |
|---|---|---|---|---|
| `RUST-OD-01` | Phase 1 scope and separate implementation authorization | `UNRESOLVED` | A/B | Dated Owner scope approval at A; separate explicit implementation authorization at B |
| `RUST-OD-02` | Minimum `BLUEPRINT.md` reconciliation | `UNRESOLVED` | B | Reviewed proposal at A; separately authorized/application diff before B |
| `RUST-OD-03` | Corrected 16-export ABI, operation dispatch, and shutdown order | `UNRESOLVED` | A | Architecture/security review record accepting corrected §3 |
| `RUST-OD-04` | Rust/MSVC/SDK pin and CI runner/image | `UNRESOLVED` | A/B | Pin selection at A; exact runner/toolchain verification at B |
| `RUST-OD-05` | Static CRT and system/dependent-DLL allowlist | `UNRESOLVED` | A/B/C | Policy approval at A; PE/dependency evidence at B/C |
| `RUST-OD-06` | Signing publisher, manifest/catalog trust, key custody, rotation | `UNRESOLVED` | A/C | Trust policy at A; operational signing/provenance evidence at C |
| `RUST-OD-07` | Supply-chain exceptions, audit/licence tooling, SBOM/provenance | `UNRESOLVED` | A/B/C | Policy at A; exact tool pins at B; artifacts at C |
| `RUST-OD-08` | Engineering reviewer appointment | `UNRESOLVED` | A | Named reviewer and design-review record |
| `RUST-OD-09` | Independent security reviewer appointment | `UNRESOLVED` | A/C | Named reviewer/design review at A; final evidence sign-off at C |
| `RUST-OD-10` | Numeric performance/allocation/memory budgets | `UNRESOLVED` | A | Owner-approved §9.5 budget set, hardware, method, and stop rule |
| `RUST-OD-11` | Lifecycle failure semantics after unresolved native shutdown | `UNRESOLVED` | A | Owner approval of §6.7 plus required implementation/test plan |
| `RUST-OD-12` | Acceptance and release requirements | `UNRESOLVED` | A/C | Phase 1 evidence matrix at A; release gate at C |
| `RUST-OD-13` | First migration parity exercise scope | `UNRESOLVED — DEFERRED` | D | Separate synthetic-only `DocumentChunker` authorization after parity semantics are resolved |
| `RUST-OD-14` | D2-10 native-diagnostics subset | `UNRESOLVED` | A/C | Owner approval of §7.4.1 at A; broader D2-10 state/vault policy at C |
| `RUST-OD-15` | D2-11 memory/persistence policy | `UNRESOLVED — DEFERRED` | D/C | Resolution in authoritative M2 register before real-document or production memory use |

Existing D2 decisions remain controlled by `docs/specifications/M2/M2-DECISION-REGISTER.md`; this pack does not amend or resolve them.

---

## 11. Risks and mitigations

| Risk | Impact | Mitigation | Residual |
|---|---|---|---|
| FFI memory/lifetime defect | Process crash, data corruption, secret exposure | Numeric handles, `SafeHandle`, checked bounds, minimal unsafe surface, stress/fuzz tests | Native defect can still affect the whole process |
| ABI drift | Load failure or undefined behavior | Frozen header/layout/export/version tests; matched pair | Requires disciplined review |
| Panic or fatal native crash | Desktop termination | Ordinary panic containment; redacted hook; Gate-C supervision decision; fail-closed next launch | Abort/stack overflow/access violation remain process-fatal; WPF self-supervision is not claimed |
| DLL substitution/search hijack | Untrusted code execution | Full-path load, manifest/hash/signature, dependency preload, loaded-module checks, ACLs | Administrator replacing install/trust anchor is out of scope |
| CRT/dependency mismatch | Clean-machine load failure | Static CRT, PE import checks, app-local dependencies, clean-VM smoke | Future dependencies expand review burden |
| Lifecycle timeout ambiguity | Work continues after stop; false clean shutdown | 4.5 s self-bound, 3 s grace, fail-closed unresolved path, authorized lifecycle fix | Current coordinator does not enforce 5 s |
| Cancellation ambiguity | Owner stop does not halt native work promptly | Cooperative checkpoints, 2 s acknowledgement, immutable terminal states, control monitor | External effects already started cannot be rolled back |
| Secret leakage | C-12 violation | Structural no-free-text diagnostics, fixed errors, no dumps/stderr by default, canary tests | Opaque bytes require structural exclusion, not pattern redaction |
| Supply-chain compromise | Vulnerability/licence breach | Pinned toolchain/lockfile, audits, licence review, SBOM, provenance | Exceptions require Owner acceptance |
| Architecture/CI gate conflict | Rejected or unverified integration | Explicit 12-project/six-TRX updates; preserve all old gates | Updates require authorized implementation PR |
| Unproven performance benefit | Cost without value | C# baseline, approved budgets, stop/rollback rule | Rust is not assumed faster |
| Memory candidate misuse | Unapproved production memory/persistence | Default-off parity only; D2-11 remains unresolved | No production enablement |

---

## 12. Acceptance criteria

### 12.1 Design-completion checklist

| Area | Design artifact | Status |
|---|---|---|
| ABI inventory/signatures/layouts | §3 | `GATE-A CORRECTED — OWNER REVIEW REQUIRED` |
| Operation dispatch/schema compatibility | §§3.2, 3.8–3.9 | `GATE-A CORRECTED — ECHO ONLY` |
| Status-only error policy | §3.5 | `GATE-A CORRECTED — 16-EXPORT SURFACE` |
| Version handshake/export drift | §3.6 | `GATE-A CORRECTED — REQUIRED SYMBOLS RUNTIME / EXACT TABLE CI` |
| Handle/buffer/lifetime/failure outputs | §§3.7–3.8.1 | `GATE-A CORRECTED — REVIEW REQUIRED` |
| Rust and C# declarations / `SafeHandle` strategy | §§3.12–3.14 | `GATE-A CORRECTED — REVIEW REQUIRED` |
| Windows toolchain/CRT/profiles | §4 | `PROPOSED — OWNER DECISION AND EVIDENCE REQUIRED` |
| Packaging/PE/clean Windows | §4.5–§4.8 | `PROPOSED — EVIDENCE PENDING` |
| Native loading security | §5 | `GATE-A CORRECTED — SECURITY REVIEW REQUIRED` |
| Lifecycle/cancellation/shutdown | §6 | `GATE-A CORRECTED — RUST-OD-11 AWAITING OWNER` |
| Diagnostics/crash handling | §7 | `GATE-A CORRECTED — RUST-OD-14 AWAITING OWNER; SUPERVISION GATE C` |
| CI/architecture tests | §8 | `GATE-A CORRECTED — IMPLEMENTATION NOT AUTHORIZED` |
| Performance budgets | §9.5 | `PROPOSED — RUST-OD-10 AWAITING OWNER` |
| First migration selection | §9 | `DEFERRED — DOCUMENTCHUNKER NOT PHASE 1` |
| Owner register | §10 | `UNRESOLVED` |
| BLUEPRINT reconciliation | §10 `RUST-OD-02` | `UNRESOLVED — FILE UNCHANGED` |

#### 12.1.1 Mission 11 audit-finding disposition

| Finding | Disposition in this revision |
|---|---|
| F-01 | Resolved in design: operation kind/schema, echo-only Phase 1 allowlist, 96-byte layout, C/Rust/C# declarations |
| F-02 | Resolved in design: payload/diagnostic separation; synthetic-only Phase 1 payloads; real documents remain disabled |
| F-03 | Resolved in design: audited `DangerousAddRef`/`DangerousRelease` strategy selected |
| F-04 | Resolved as a proposal: exact `Faulted`/retention semantics and tests prepared; `RUST-OD-11` awaits Owner |
| F-05 | Resolved as a proposal: scoped D2-10 native-diagnostics policy prepared; `RUST-OD-14` awaits Owner |
| F-06 | Resolved in design: pointer-ordering and per-export deterministic output table added |
| F-07 | Resolved in design: required-symbol runtime preflight plus CI/signed exact-table approach recommended |
| F-08 | Resolved in design: module verification narrowed to Rust dependency closure |
| F-09 | Resolved in design: new Rust-boundary policy preserves Infrastructure/Desktop interop and Security isolation |
| F-10 | Deferred correctly: DocumentChunker surrogate parity issue documented; no exact-parity claim |
| F-11 | Deferred correctly: concrete crash supervision remains Gate C; no WPF self-supervision claim |
| F-12 | Resolved as a proposal: reconciled budget set and explicit solution/native-copy/six-TRX plan; `RUST-OD-10` awaits Owner |

### 12.2 Implementation-readiness checklist

All items remain unchecked until separately authorized evidence exists.

- [ ] Owner approves Phase 1 scope and explicitly authorizes implementation separately.
- [ ] Owner approves the corrected 16-export ABI, operation dispatch, and shutdown order.
- [ ] `BLUEPRINT.md` reconciliation is separately approved and applied.
- [ ] Engineering reviewer is named and signs off.
- [ ] Independent security reviewer is named and signs off.
- [ ] Signing/trust policy and publisher are approved.
- [ ] Supply-chain tools, exceptions, SBOM, and provenance are approved.
- [ ] Performance budgets and baseline method are approved.
- [ ] Lifecycle failure semantics are approved and implemented.
- [ ] Scoped D2-10 native-diagnostics policy is approved.
- [ ] Rust/MSVC/SDK pin is verified on the approved runner image.
- [ ] Static CRT and PE import/export evidence pass.
- [ ] Loader negative tests pass, with module checks scoped to the Rust dependency closure.
- [ ] ABI/layout/handle/buffer/status/failure-output tests pass.
- [ ] `SafeHandle` in-flight lifetime tests pass.
- [ ] Cancellation/shutdown budgets pass on the actual Release DLL.
- [ ] Diagnostics canary and panic tests pass; fatal-crash claims remain within approved Gate-C scope.
- [ ] `Aeron.sln`, architecture tests, native copy ordering, and six named TRX assemblies are explicitly updated.
- [ ] Clean Windows 11 x64 smoke passes without developer tools.
- [ ] No critical/high security finding remains unresolved.
- [ ] Owner accepts Phase 1 evidence.

### 12.3 Phase 1 implementation acceptance evidence

After authorization, Phase 1 is accepted only when:

1. Every ABI/layout/export/version test passes on Windows 11 x64 with the Release DLL, including the 96-byte operation request and exact 16-symbol PE table.
2. Loader rejects missing, corrupt, wrong-architecture, hash-mismatched, untrusted, required-export-incomplete, stale/wrong-loaded, and substituted-dependency cases; unrelated legitimate modules are not rejected.
3. Every §3 limit has an exhaustion test; 100,000-cycle handle stress leaves zero live handles and adapter registrations.
4. The actual Release DLL contains ordinary panics without payload leakage; fatal faults follow only the approved Gate-C supervision design or limited next-launch fail-closed behavior.
5. All statuses, unknown-code denial, deterministic failure outputs, buffer retry, single-consumer result transfer, duplicate destroy, and destroy ordering match the header.
6. Concurrent create/start/poll/cancel/get/destroy stress shows no race, deadlock, torn state, released-handle use, or finalizer/in-flight race.
7. Cancellation acknowledgement is ≤2 s, native grace ≤3 s, and the managed hook ≤4.5 s for Phase 1 workloads; the unresolved path enters `Faulted` and retains resources/security/logger until process exit.
8. Canary-secret tests find no secret/private path/panic payload in diagnostics, managed logs, stderr, crash metadata, or retained buffers.
9. The managed scheduler never blocks the Dispatcher or uses one blocked thread per operation.
10. `Aeron.sln`, native build/copy ordering, all existing gates, and the six named managed TRX assemblies pass; Rust evidence remains separate.
11. Test/publish native sets match the 16-export manifest exactly; PE imports, clean-VM load, lockfile, audit/licence, SBOM, provenance, and clean-build comparison are attached.
12. Security and Owner acceptance are recorded; no production feature, real-document processing, memory, persistence, authentication, or tool capability is enabled.

---

## 13. Unresolved engineering questions

These are not silently decided by this pack:

1. What exact signed catalog/manifest mechanism and publisher will AERON use?
2. What pinned Windows runner image or Build Tools installation guarantees MSVC 14.44.35211 and SDK 10.0.26100.0?
3. Which system DLL/API-set imports will be allowlisted for the initial Rust DLL?
4. Which exact audit/licence/SBOM tool versions will be approved?
5. Will the Owner approve the proposed `RUST-OD-11` lifecycle-failure semantics in §6.7?
6. Will the Owner approve the scoped D2-10 native-diagnostics policy in §7.4.1, and when will broader D2-10 state/vault policy be resolved?
7. Will the Owner approve the proposed §9.5 budget set, including the distinct 20 ms and 50 ms intervals?
8. What evidence will the independent security reviewer require for dependent-DLL identity and the Gate-C crash-supervision design?
9. What is the approved release provenance and clean-build reproducibility threshold?
10. When, if ever, will D2-11 permit real-document processing or a production memory consumer, and what surrogate/reference semantics will govern any future DocumentChunker parity work?

---

## 14. Final report

### 14.1 Completed artifact

- Revised `docs/architecture/AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md` for Mission 11 Gate-A corrections.
- Created `docs/architecture/AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md` for Owner review.
- Specified the corrected 16-export ABI, operation dispatch/schema, C/Rust/C# declarations, deterministic failure outputs, `SafeHandle` strategy, Windows toolchain/packaging, loader security, lifecycle failure proposal, scoped diagnostics policy, CI/solution/native-copy plan, deferred DocumentChunker analysis, Owner register, risks, and acceptance criteria.

### 14.2 Unresolved engineering requirements

- Owner approval of Gate-A decisions `RUST-OD-01` through `RUST-OD-12` and `RUST-OD-14`.
- Separate explicit authorization before any Rust workspace, managed interop project, source, test, workflow, or runtime change.
- Verified toolchain, CRT, PE, loader, ABI, lifecycle, diagnostics, CI, packaging, SBOM, and provenance evidence.
- Approved and implemented lifecycle-failure semantics; concrete crash supervision remains Gate C.
- Named engineering/security reviewers and completed design/adversarial review.
- Approved `BLUEPRINT.md` reconciliation before implementation.

### 14.3 Owner decisions

All `RUST-OD-01` through `RUST-OD-15` in §10 remain unresolved. D2-10, D2-11, and the other authoritative M2 decisions remain unresolved.

### 14.4 Security and lifecycle risks

The principal residual risks are in-process native fault impact, DLL/dependency substitution, lifecycle timeout ambiguity, cancellation ambiguity, structural secret leakage, supply-chain compromise, and unproven migration benefit. Mitigations and acceptance evidence are specified in §§5–9 and §11.

### 14.5 Validation results

The following Mission 11 documentation and preservation checks passed after correction:

- all required design-pack and Owner-brief sections are present;
- 32 code-fence markers in the design pack are balanced;
- 26 contiguous design-pack tables and 3 contiguous Owner-brief tables have consistent column counts;
- no trailing whitespace is present in either artifact;
- 21 local Markdown links outside fenced code resolve across both artifacts;
- the traceability table contains the same 29 finding IDs and severities, in the same order, as review §5;
- the C header, Rust declarations, and C# declarations contain the same 16 unique exports;
- the five removed/deferred error/wait exports are absent from all three declarations;
- all 17 status codes (`0`–`16`) are present in both C and Rust declarations;
- all 15 `RUST-OD` entries are present and unresolved; the brief supplies decision proposals for 01–12 and 14 and explicitly defers 13 and 15;
- the hybrid ADR, independent review, BLUEPRINT, and Owner-pack SHA-256 values remain unchanged;
- of the 311 files in the fresh pre-Mission-11 baseline, none are missing and only this design pack changed; only the Owner brief was added;
- the unrelated pre-existing working-tree changes remain outside Mission 11;
- no `.rs`, `Cargo.toml`, `Cargo.lock`, or `rust-toolchain.toml` file exists;
- `python3 tools/check-csharp-balance.py src tests` passes for 148 C# files;
- `python3 tools/verify-xaml-resources.py` passes for 16 XAML files and 426 references;
- `git diff --check` passes;
- no-index whitespace validation of both Mission 11 artifacts reports no whitespace errors.

Compiled validation was not possible in this environment because `dotnet`, `pwsh`, `rustc`, `cargo`, MSVC `cl`, and `dumpbin` are unavailable. No build, ABI, loader, lifecycle, or runtime claim is based on compiled evidence. Text-level declaration and offset checks are not compiled ABI conformance.

### 14.6 Exact changed files

- `docs/architecture/AERON_RUST_PHASE1_DESIGN_COMPLETION_PACK.md`
- `docs/architecture/AERON_RUST_PHASE1_GATE_A_OWNER_DECISION_BRIEF.md`

No runtime source, project, test, workflow, ADR, BLUEPRINT, or authoritative decision register was modified by Mission 11. This statement concerns Mission 11 only; the working tree also contains unrelated pre-existing changes and both Mission 11 documents are currently untracked.

### 14.7 Readiness verdict

**GATE-A CORRECTIONS DOCUMENTED; OWNER DECISIONS AND RE-REVIEW REQUIRED; PHASE 1 IMPLEMENTATION NOT AUTHORIZED.**

The next permitted step is Owner/engineering/security review of the corrected pack and companion decision brief. Implementation may begin only after the Gate-A decisions are recorded, the corrected design is re-reviewed and approved, and a separate explicit implementation authorization is issued.

---

## 15. References

### 15.1 Repository records

- Hybrid ADR: [`ADR-RUST-CORE-HYBRID.md`](ADR-RUST-CORE-HYBRID.md)
- Independent review: [`ADR-RUST-CORE-TECHNICAL-REVIEW.md`](ADR-RUST-CORE-TECHNICAL-REVIEW.md)
- Blueprint: [`BLUEPRINT.md`](BLUEPRINT.md)
- Constraints: [`CONSTRAINTS.md`](../governance/CONSTRAINTS.md)
- M2 decisions: [`M2-DECISION-REGISTER.md`](../specifications/M2/M2-DECISION-REGISTER.md)
- Lifecycle: [`AppLifecycleCoordinator.cs`](../../src/Aeron.Core/AppLifecycleCoordinator.cs)
- Architecture tests: [`ArchitectureTests.cs`](../../tests/Aeron.Architecture.Tests/ArchitectureTests.cs)
- Windows CI: [`ci-windows.yml`](../../.github/workflows/ci-windows.yml)

### 15.2 Primary external references accessed 2026-12-07

- Rust 1.100.1 release: <https://blog.rust-lang.org/2026/11/27/Rust-1.100.1/>
- Rust Windows MSVC target support: <https://doc.rust-lang.org/rustc/platform-support/windows-msvc.html>
- Rust Cargo profiles: <https://doc.rust-lang.org/cargo/reference/profiles.html>
- Rust linkage and `cdylib`: <https://doc.rust-lang.org/reference/linkage.html>
- Microsoft Visual C++ lifecycle: <https://learn.microsoft.com/en-us/lifecycle/faq/visual-c-faq>
- Microsoft C++ binary compatibility: <https://learn.microsoft.com/en-us/cpp/porting/binary-compat-2015-2017?view=msvc-170>
- Microsoft C++ command-line build tools: <https://learn.microsoft.com/en-us/cpp/build/building-on-the-command-line?view=msvc-170>
- Visual Studio 2022 17.10 release notes / Windows SDK 10.0.26100.0: <https://learn.microsoft.com/en-us/visualstudio/releases/2022/release-notes-v17-10>
- .NET `LibraryImport` source generation: <https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke-source-generation>
- Windows DLL search order: <https://learn.microsoft.com/en-us/windows/win32/dlls/dynamic-link-library-search-order>
