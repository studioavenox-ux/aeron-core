# D2-10 Spike Report (S0): Self-Built SQLCipher and SQLite3MC on Windows x64

> **Status: EXECUTED IN CI. NOT PASSED under the plan's own rule.**
> One planned test was not met (S-09, temp-file bytes not inspected), and one additional test failed on both candidates (S-05c, `Password=` keyword). This is non-production evidence only. It does **not** approve D2-10, D2-11, or persistence. All decisions remain PROPOSED.
> Companion to `D2-10-DATA-PROTECTION-PROPOSAL.md` (Revision 2, PROPOSED).

- **Branch:** `arena/64f6701f-aeron-core`
- **Baseline:** `134324b` (production). Spike commits sit on top, in `spikes/` and `.github/workflows/d2-10-spike-windows.yml` only.
- **Production impact:** none. `Aeron.sln`, `src/`, `tests/`, `Directory.Packages.props`, `ci-windows.yml`, and `global.json` are unchanged by the spike. No `.csproj` was added, so the architecture test's 10-project count still holds.

## 1. Evidence

| Item | Value |
|---|---|
| Spike code commit | `ffc95fa7bf373bc6a52dbd8e9a9908de22c201d6` (latest CI with full results) |
| CI run with full results | **46274363108**, workflow "D2-10 S0 Encryption Spike (non-production)", `windows-latest`, both matrix jobs |
| Earlier runs (diagnosis only) | 46270628049 (toolchain probe failed), 46270704996 (build step), 46271349211, 46272343892, 46272881215 (AOT analyzer build error, no results), 46273739840 (partial: S-05c and first 10 results visible) |
| Overall CI conclusion for run 46274363108 | **failure** on both jobs, at "Run S0 spike tests", caused by the S-05c test (and S-09 partial) |
| Native build | Both candidates built from pinned upstream source on the CI runner. No prebuilt binary was downloaded. |
| Per-test results | Shown in §4. Read from the step annotations (`summary` messages) of run 46274363108. The artifact and job-log blob hosts are not reachable from the sandbox, so the artifacts were not inspected directly. |

## 2. Pinned sources and licences

| Component | Pin | Licence (from upstream LICENSE files; hashes recorded in each build manifest) | Notes |
|---|---|---|---|
| SQLCipher Community | `v4.20.0`, `355d4db92d3404e71faa8088d071a71d767807f4` | BSD-style, ZETETIC LLC 2025 (`LICENSE.md`, `SQLITE_LICENSE.md`) | **Community source, not a Zetetic-supported binary.** No Zetetic commercial package used. |
| OpenSSL | `openssl-3.5.9`, `45e844fa2a14ec92d146bd8f5778ac130b6625fb` | Apache-2.0 (`LICENSE.txt`) | Built static, `no-asm`, `no-shared`. Crypto provider for SQLCipher. |
| SQLite3 Multiple Ciphers | `v2.7.1`, `1bc3b686f5306cd110d364b253a30c3b0bf80b32` | MIT, Ulrich Telle 2019–2026 (`LICENSE`) | Crypto built in. No external crypto library. |

Licence scan of both source trees found no GPL text (earlier hits were false positives).

## 3. Design as built, and deviations from the planned design

| Plan item | As built | Deviation |
|---|---|---|
| Location `spikes/d2-10-sqlcipher/` | Same, with `pins.json`, `native/`, `dotnet/`. | None. |
| Not in `Aeron.sln` | Not in the solution. | None. |
| `Spike.Tests` project targeting `net10.0-windows` | **File-based single `.cs` app** (`dotnet run Spike.cs`). | A `.csproj` would change `ArchitectureTests` (project count 10) and enter the production CPM graph. |
| Packages: `SQLitePCLRaw.core`, `provider.e_sqlite3`, `config.e_sqlite3`, `Microsoft.Data.Sqlite` | `Microsoft.Data.Sqlite.Core` 10.0.15, `SQLitePCLRaw.core` 2.1.13, `SQLitePCLRaw.provider.e_sqlite3` 2.1.13. | **No `config.e_sqlite3`.** The library is loaded by explicit path through a `DllImport` resolver, and the module list is checked for exactly one `e_sqlite3`. Whether a config package is needed in production is **unresolved**. The claim "`SQLitePCLRaw.config.e_sqlite3` has no 2.x release" is **unverified**; the registration index was only partly read. |
| Crypto provider | OpenSSL 3.5.9 static (SQLCipher); built-in (SQLite3MC). | Provider choice for SQLCipher is OpenSSL, the example listed upstream. OpenSSL licence and bundling are recorded above. Windows CNG is not an upstream backend. |
| S-02: `sqlite3_compileoption_used("SQLITE_HAS_CODEC")` | Not checked. The test checked `PRAGMA cipher_version` (SQLCipher) and `PRAGMA cipher` (SQLite3MC) instead. | **Deviation.** Both pragmas returned non-empty values. |
| S-04: cross-check against stock SQLite | Done with CPython's bundled SQLite, a separate process. | Stock build is CPython's, not an upstream `e_sqlite3`. |
| Data | Synthetic only (`SPIKE-SYNTHETIC-TOKEN-7F3A`, `STOCK-TOKEN-A1`). Random per-run test keys, never stored. | None. |
| Connection pooling | Disabled in the harness. A pooled, keyed connection could otherwise answer a wrong-key or unkeyed check. | Added during the spike. |

## 4. Test results (CI run 46274363108)

Pass rule (plan §5): all planned tests pass in one CI run on a named commit. **Not met.**

| ID | Test | SQLCipher 4.20.0 | SQLite3MC 2.7.1 | Note |
|---|---|---|---|---|
| P-01 | Native DLL SHA-256 equals manifest | PASS | PASS | Same-run check only. See §6. |
| S-01 | Native build completes on `windows-latest` x64 | PASS | PASS | Both builds and export checks passed. |
| S-02 | Candidate is the only `e_sqlite3` loaded; identity reported | PASS | PASS | SQLite 3.54.1 on both. Compile-option check not done (§3). |
| S-02b | Identity pragma non-empty | PASS | PASS | `cipher_version=4.20.0 community` / `cipher=chacha20`. |
| S-03 | FTS5 create, insert, MATCH | PASS | PASS | |
| S-00 | Byte-scanner positive control | PASS | PASS | Plaintext token is found in a stock file. Validates the scanner. |
| S-04a | Unkeyed: reads stock-SQLite WAL database | PASS | PASS | 3 rows. |
| S-04b | Unkeyed: stock SQLite reads candidate WAL database | PASS | PASS | Integrity `ok`. |
| S-05a | Keyed database: token absent from file bytes | PASS | PASS | |
| S-05b | Keyed WAL: token absent from `-wal` bytes before checkpoint | PASS | PASS | |
| **S-05c** | **`Password=` keyword in `Microsoft.Data.Sqlite`** | **FAIL** | **FAIL** | `InvalidOperationException`: the native library does not advertise encryption support to `Microsoft.Data.Sqlite`. **Additional test, not in the plan.** See §5. |
| S-06 | Wrong key rejected (SQLITE_NOTADB 26) | PASS | PASS | |
| S-07 | Unkeyed open of encrypted file rejected (26) | PASS | PASS | |
| S-08 | `PRAGMA rekey`: old key rejected, new key reads | PASS | PASS | |
| S-09 | Temp store MEMORY; temp-file bytes not scanned | **PARTIAL** | **PARTIAL** | Pragma set. Temp files were **not** scanned during a sort, as the plan required. **Planned test not met.** |
| S-10 | `synchronous=FULL` reads back as 2 | PASS | PASS | Read-back only. **No power-loss test was run.** |
| S-11 | No licence gate; no SQLITE_AUTH (23) | PASS | PASS | |
| S-12 | Licence files recorded with SHA-256 | PASS | PASS | SQLCipher: `LICENSE.md`, `SQLITE_LICENSE.md`, OpenSSL `LICENSE.txt`. SQLite3MC: `LICENSE`. |
| B-01 | Online backup of keyed DB to keyed destination | PASS | PASS | Extra test. |
| B-02 | Backup bytes: token absent | PASS | PASS | Extra test. |
| B-03 | Restore: integrity ok, FTS5 MATCH | PASS | PASS | Extra test. |
| B-04 | Backup with wrong key rejected | PASS | PASS | Extra test. |
| D-01 | No second native SQLite loaded | PASS | PASS | Only `Microsoft.Data.Sqlite`, `SQLitePCLRaw.core`, `SQLitePCLRaw.provider.e_sqlite3` loaded. |
| | **Totals** | **21 / 22 pass** | **21 / 22 pass** | Single failure on each: S-05c. S-09 is partial. |

## 5. Findings

1. **`Password=` connection-string keyword does not work with either candidate in this build (S-05c).** `Microsoft.Data.Sqlite` refuses the keyword because the native library does not advertise encryption. The cause (compile-option reporting in the amalgamation) is **not verified**. The `PRAGMA key` path works on both (S-05a, S-05b, S-06 to S-08, B-01 to B-04). **Consequence:** any future production path must use an explicit `PRAGMA key` through a controlled wrapper, not the `Password=` keyword. That is a constraint for D2-11 design, not a blocker for the candidates. The test is not weakened, so it stays failing.
2. **SQLCipher logs codec errors to stderr on wrong-key and unkeyed opens.** CI tail for the SQLCipher job shows lines such as `ERROR CORE sqlcipher_page_cipher: hmac check failed for pgno=1`. No key material was observed in those lines. This is a **diagnostic-leak concern** for production logging. `RedactingLogger` does not capture native stderr, so it is not covered. Any production build must decide how native diagnostics are routed or suppressed.
3. **Builds are not byte-reproducible across runs with identical native inputs.** The SQLCipher DLL SHA-256 was `422fcce…` in run 46273739840 and `759e1fc…` in run 46274363108. The SQLite3MC DLL was `856b4fa…` and `bea1b01…`. The native source pins were the same in both runs. The spike commit differs, but it does not touch the native build. Reproducibility is **not established**, and a reproducible-build check would be needed before any supply-chain approval (OD-3).
4. **Native-name collision risk is mitigated by the explicit-path loader and the D-01 module check.** Production uses `Microsoft.Data.Sqlite` 10.0.15, which depends on `SQLitePCLRaw.bundle_e_sqlite3`, so it cannot be combined with a custom `e_sqlite3` package without a collision. The spike does not reference the bundle. Production wiring is an open decision.
5. **Keyed WAL and file bytes contain no synthetic token (S-05a, S-05b, B-02).** That is evidence for synthetic data only. It is not evidence about the production key-management design, which does not exist yet.

## 6. What this spike does not show

- No production key derivation, key storage, or DPAPI wrapping. The spike uses random per-run keys that are never stored.
- No power-loss or crash-consistency test. `synchronous=FULL` was only read back (S-10).
- No temp-file plaintext scan (S-09 partial).
- No performance, concurrency, or memory-hygiene evaluation.
- No check of Microsoft.Data.Sqlite compatibility beyond the listed tests.
- No verification of the `SQLitePCLRaw.config.e_sqlite3` 2.x question (§3).
- No reproducible-build proof (§5.3).
- No security review of the native code, the OpenSSL build flags, or the SQLite3MC defaults.
- Windows evidence exists only for CI run 46274363108 and the earlier diagnostic runs. It is not evidence about any other Windows configuration.

## 7. Status and next steps

| Item | Status |
|---|---|
| Spike executed in Windows CI | **Yes**, run 46274363108 |
| Plan pass rule (§5 of the original plan) | **Not met.** S-09 partial. S-05c failed as an added test. |
| D2-10 | **UNRESOLVED.** No Owner decision recorded. |
| D2-11 | **Not created.** |
| Persistence | **Disabled.** Production unchanged. |
| PR #8 | **Unmerged.** |

Items for Owner decision, none approved here:

- Whether to accept the `PRAGMA key` wrapper constraint (§5.1) for any future design.
- Whether to continue the spike to close S-09 (temp-file scan), a power-loss test, and a reproducible-build check. Each is an extension that needs Owner approval.
- Whether SQLCipher or SQLite3MC is the preferred candidate for OD-2. Both pass the same 21 checks. Neither has been chosen.
- Who owns native patching and advisory monitoring (OD-3).

---

*Executed in CI, not passed. Status: open. No claim of success. D2-10 is UNRESOLVED.*
