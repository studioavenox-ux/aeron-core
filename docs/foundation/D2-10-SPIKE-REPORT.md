# D2-10 Spike Report: Self-Built SQLCipher on Windows x64

> **Status: NOT RUN. NO SPIKE EVIDENCE EXISTS.**
> No spike code has been written, built, or executed. No Windows CI run has tested anything in this document. Nothing here is a claim of success. Every "expected" result below is a hypothesis to be tested.
> Companion to `D2-10-DATA-PROTECTION-PROPOSAL.md` (Revision 2, PROPOSED).

- **Branch:** `arena/64f6701f-aeron-core`
- **Baseline:** `134324b`
- **Production impact:** none. The spike must not be referenced by `Aeron.sln`, `src/`, or `tests/`, and must not change `Directory.Packages.props`.

---

## 1. Purpose

Answer three questions with evidence from a Windows x64 CI runner:

1. Can SQLCipher (BSD-3-Clause) be built from source for Windows x64 with `SQLITE_HAS_CODEC`, and can a crypto provider be chosen whose licence is acceptable?
2. Does the built library load through `SQLitePCLRaw.provider.e_sqlite3` with `SQLitePCLRaw.config.e_sqlite3`, with FTS5 available and a raw key that works?
3. Is an **unkeyed** database opened by the same library compatible with the existing SQLite behaviour that AERON depends on?

It does **not** decide D2-10 or D2-11, and it does not authorise persistence.

## 2. Non-goals

- No production wiring. No `MemoryStorageMode.Persistent`.
- No change to `Microsoft.Data.Sqlite` or `SourceGear.sqlite3` in production packages.
- No use of Zetetic commercial packages or any `cipher_license`.
- No cloud or network destination.
- No key derivation or key storage design (that is S1, after the Owner decides).

## 3. Spike design

| Item | Plan |
|---|---|
| Location | `spikes/d2-10-sqlcipher/` (outside `src/` and `tests/`). |
| Solution membership | **Not** in `Aeron.sln`. Built by a separate script or a separate CI job, so the production build graph is unchanged. |
| Native build | Shell or PowerShell script that fetches a **pinned** SQLCipher source tag, verifies its checksum, and builds `e_sqlite3.dll` for x64 with MSVC. Flags: `SQLITE_HAS_CODEC`, `SQLITE_TEMP_STORE=2`, `SQLITE_EXTRA_INIT=sqlcipher_extra_init`, `SQLITE_EXTRA_SHUTDOWN=sqlcipher_extra_shutdown`, `SQLITE_THREADSAFE=1`, `SQLITE_ENABLE_FTS5`. |
| Crypto provider | **Open.** Upstream lists OpenSSL, LibTomCrypt, CommonCrypto and NSS. Windows CNG is not listed. The spike must record which provider is used, its licence, and whether it can be bundled. Candidates to assess: OpenSSL (licence to verify), LibTomCrypt (public domain, to verify). |
| .NET side | Test project `spikes/d2-10-sqlcipher/Spike.Tests` targeting `net10.0-windows`. References `SQLitePCLRaw.core`, `SQLitePCLRaw.provider.e_sqlite3`, `SQLitePCLRaw.config.e_sqlite3`, and `Microsoft.Data.Sqlite` in the same version family as AERON's pin, if the pairing is verified. `SourceGear.sqlite3` must **not** be referenced. |
| Library placement | Copy the built `e_sqlite3.dll` next to the test output only. |
| Data | Synthetic only (for example `SPIKE-TOKEN-7F3A`). |
| CI | Separate workflow, `workflow_dispatch` plus push to the branch, `windows-latest`, same SDK pin (`global.json`, 10.0.x). Production workflow `ci-windows.yml` unchanged. |

## 4. Test cases and acceptance criteria

Each test passes only if the Windows CI log shows it passing. A local result is not evidence.

| ID | Test | Acceptance |
|---|---|---|
| S-01 | Native build completes on `windows-latest` x64 | Build exits 0. `e_sqlite3.dll` produced. SHA-256 recorded in the log. |
| S-02 | Provider loads the library | `SQLite3Provider_e_sqlite3` initialises. `sqlite3_libversion()` returns a version and `sqlite3_compileoption_used("SQLITE_HAS_CODEC")` is true. |
| S-03 | FTS5 available | `CREATE VIRTUAL TABLE ... USING fts5` succeeds, MATCH returns the expected row. |
| S-04 | Unkeyed database opens as plain SQLite | Create, insert and read without `PRAGMA key`. Result matches a control run on stock `e_sqlite3`. |
| S-05 | Raw key encrypts | Keyed database created. File bytes scanned for `SPIKE-TOKEN`. Assert absent. |
| S-06 | Wrong key fails | Open with wrong key. Assert an error, no data returned. Record error code. |
| S-07 | Missing key fails on encrypted file | Open encrypted file without key. Assert SQLITE_NOTADB (26) or equivalent. |
| S-08 | Rekey works | `PRAGMA rekey` to a new key. Old key rejected, new key reads. |
| S-09 | WAL and temp do not leak plaintext | Insert in WAL mode, scan `-wal` and `-shm`. Assert no token. Temp: `PRAGMA temp_store=MEMORY` or verify temp encryption, then assert no token in temp files during a sort. |
| S-10 | Durability setting | `PRAGMA synchronous` reads back `FULL` when set to `FULL`. Record the value. |
| S-11 | No Zetetic licence check | Assert no `cipher_license` is required and no SQLITE_AUTH is returned. |
| S-12 | Licence record | The build log includes the SQLCipher licence file hash and the crypto provider's licence text. |

## 5. Pass, fail and inconclusive rules

- **Pass** for the spike means S-01 to S-12 all pass in one Windows CI run on a named commit, with the run ID recorded here.
- **Fail** means any S-01 to S-10 fails and the cause is not a test-harness error. Fallback is E2 (SQLite3MC, MIT), to be spiked separately.
- **Inconclusive** means CI could not run, the native build was not reproducible, or the crypto provider's licence could not be verified. This is not a pass.

## 6. Current status

| Item | Status |
|---|---|
| Spike directory | **Not created.** |
| Native build script | **Not written.** |
| Crypto provider chosen | **No.** Open. |
| CI run | **None.** |
| Test results | **None.** |
| Evidence | **None.** Do not cite this spike as successful. |

## 7. Why the spike has not started

The proposal's gate (S0) requires the Owner to approve OD-2 and OD-3 before any spike that touches native build supply chain. A spike that builds and loads a native cryptographic library is a supply-chain decision. The spike is therefore the next step **after** the Owner has reviewed Revision 2, and it is prepared here so the Owner can judge the scope.

## 8. Risks specific to the spike

- The SQLCipher Windows recipe is not in the upstream README. The build may take several CI iterations.
- The crypto provider may not be cleanly bundleable on Windows, and this may force the E2 fallback.
- The `SQLitePCLRaw.provider.e_sqlite3` loader expects `e_sqlite3`. A name clash with the default SQLite on the test machine could load the wrong library. The test must assert the loaded library's identity (S-02).
- `Microsoft.Data.Sqlite` 10.0.x and `SQLitePCLRaw` versions must be compatible. Not verified.

---

*NOT RUN. Status is open. No claim of success. D2-10 is UNRESOLVED.*
