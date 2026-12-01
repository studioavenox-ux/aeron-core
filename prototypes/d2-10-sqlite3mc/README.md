# S0.3 prototype: SQLite3MC integration with AERON's real memory architecture

> **NON-PRODUCTION.** Synthetic data only. Nothing here approves D2-10, D2-11, OD-1..OD-8, or any
> production change. Production memory persistence stays disabled.

This folder holds the S0.3 integrated prototype. It answers one question with evidence:

> Can AERON's **actual** Phase 1 memory implementation run on encrypted SQLite3MC, in the **same process**
> as the existing **unkeyed** foundation storage?

## What is real here

| Real | How |
|---|---|
| `SqliteMemoryStore` logic | `src/Prototype.TestKit/Forked/EncryptedSqliteMemoryStore.cs` is a 29-line fork of the Phase 1 file. Diff it: only the class name, the constructor (keyed opener instead of a connection string) and the single connection-creation call differ. |
| Schema, FTS5, CRUD, retrieval | Linked, byte-for-byte, from the pinned commit at build time (`AERON_PRODUCTION_ROOT`). |
| `AppPaths`, `SqliteConnectionFactory`, `SqliteMigrationRunner` | Linked, unmodified, and used live in X-01. |
| Native SQLite3MC | Built on the runner from the pinned commit by `native/Build-SQLite3MC.ps1`. No binary is downloaded. |

## What is prototype-only

| File | Purpose |
|---|---|
| `Sqlite3McNative.cs` | Registers one absolute SQLite3MC DLL under the `e_sqlite3mc` provider identity and freezes it (S0.2 mechanism). |
| `SqliteKeyGuard.cs` | Guarded `PRAGMA key` open: key first, pooling off, atomic create, key-free refusals. |
| `PrototypeWorkspace.cs` | Temp roots, and live wiring of the real store + real foundation factory. |
| `FileScan.cs` | Byte-level plaintext scanning and header checks. |
| `PrototypeReport.cs` | TRX → Markdown/CSV/annotation evidence. |

## Why there is no `.csproj` in this repository

`tests/Aeron.Architecture.Tests` asserts the repository contains **exactly 10** `.csproj` files outside
`bin/`, `obj/`, `artifacts/` and `TestResults/`. Adding a project anywhere would fail that invariant.
`spikes/d2-10-sqlcipher` hit the same rule and used a single-file `.cs` app for it.

S0.3 needs two projects (harness + xUnit), so both are committed as **`.proto` files**. The
`d2-10-s0.3-windows.yml` workflow copies them, unmodified, into `<repo>/bin/s0-3/prototype/` — a path the
architecture test already treats as build output — and builds there. Two consequences:

- No commit ever adds a `.csproj`, so the invariant holds on this branch and for anyone who merges it.
- The prototypes are not in `Aeron.sln`, not in the CPM graph, and every package they use is
  `PrivateAssets="all"`, so no production dependency changes.

`.gitignore` excludes `bin/` already; nothing generated is committed.

## Layout

```
d2-10-sqlite3mc/
  pins.json                  pinned SQLite3MC / SQLCipher / OpenSSL commits (unchanged from S0.2)
  native/                    Build-SQLite3MC.ps1, Build-SQLCipher.ps1, Common.ps1 (unchanged, moved)
  dotnet/                    S0.2 single-file spike (unchanged, moved; still the candidate comparison)
  src/Prototype.TestKit/     harness (.proto project)
  src/Prototype.Tests/       I-01..I-14 + X-01 (.proto project)
```

## Running it

Windows only, because the native build requires MSVC:

```powershell
pwsh -NoProfile -File .github/workflows/../prototypes/d2-10-sqlite3mc/native/Build-SQLite3MC.ps1 `
    -OutDir "$env:RUNNER_TEMP/s0-3-native" -WorkDir "$env:RUNNER_TEMP/d2-10-build"
```

Then invoke the workflow `D2-10 S0.3 SQLite3MC integration (non-production)` with `workflow_dispatch`.
It fetches the pinned production sources, materialises the `.proto` projects, builds, runs the suite and
publishes evidence. Nothing about it is part of `AERON Windows CI`.
