# D2-10 Spike Report (S0): Self-Built SQLCipher and SQLite3MC on Windows x64

> **Status: NOT PASSED.** The original S0 run omitted S-09 file-level scans; S0.2 added them. The latest spike run (46346515367) passed SQLite3MC's 49/49 tests but SQLCipher failed five strict acceptance tests; the overall candidate comparison is therefore not passed. See §10 for the evidence and failure analysis. This is non-production evidence only. It does **not** approve D2-10, D2-11, or persistence. All decisions remain PROPOSED.
> Companion to `D2-10-DATA-PROTECTION-PROPOSAL.md` (Revision 2, PROPOSED).

- **Relocation (S0.3):** the spike sources moved to `prototypes/d2-10-sqlite3mc/` unchanged in
  commit `fc6a28f` on `arena/c1cac97e-aeron-core`. Paths quoted below are historical (they are still
  exact for the commits this report describes).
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
| D2-11 | **Open, `UNRESOLVED`.** Register entry opened 2026-12-05 under R0; no Owner decision, no option selected, persistence still disabled. |
| Persistence | **Disabled.** Production unchanged. |
| PR #8 | **Unmerged.** |

Items for Owner decision, none approved here:

- Whether to accept the `PRAGMA key` wrapper constraint (§5.1) for any future design.
- Whether to continue the spike to close S-09 (temp-file scan), a power-loss test, and a reproducible-build check. Each is an extension that needs Owner approval.
- Whether SQLCipher or SQLite3MC is the preferred candidate for OD-2. Both pass the same 21 checks. Neither has been chosen.
- Who owns native patching and advisory monitoring (OD-3).

---

*Executed in CI, not passed. Status: open. No claim of success. D2-10 is UNRESOLVED.*

---

# S0.2 addendum (Directive E): evidence from CI only

This section extends the S0 report above. **The S0 sections (1 to 7) are unchanged.** S0 results are still the record of run 46274363108. S0.2 adds test cases and corrects nothing in S0. Every result below comes from GitHub Actions annotations. Job logs and artifacts were not readable from the sandbox, and no Windows, dotnet or pwsh was available locally.

## 8. S0.2 evidence

| Item | Value |
|---|---|
| Spike head (latest verified) | `af502d081b3e11e11bff27e156e73831c64447e5` |
| Spike run (both candidates) | **46287766779** (push). Production CI on the same head: push 46287766734, pull_request 46287771440, both **success** |
| Earlier S0.2 runs | 46279545020 (`d640c00`, build failed, CS8604); 46281158347 (`80061e0`, first full run); 46282867608, 46284532534, 46286155134 (diagnostic iterations) |
| Earlier production run on PR #8 head | pull_request 46275298044 on `9ff884f`: **success** |
| Runner | `windows-latest` (GitHub-hosted) |
| SQLite (both) | 3.54.1 |
| SQLCipher | v4.20.0 (community, OpenSSL provider), `e_sqlite3.dll` SHA-256 `bbd7ce555d53a67ce97ba291352cb4df8d6abe18104608f4bac2ae9715b9bbb7` |
| SQLite3MC | v2.7.1 (default CHACHA20), `e_sqlite3.dll` SHA-256 `99866cd0a5378081b55856a3eef33a3a94b4c1d37328d480df887120a44dec4f` |
| Test count | 45 cases per candidate (S-09 counts as PASS with a partial note, as in S0) |
| Test harness changes in S0.2 | Added S-09a to S-09f, W-01 to W-09, R-01 to R-08, and a hash-sharing fix (R-07 harness). Original S-05c is **unchanged** and still fails on both candidates. |

### 8.1 Results per candidate (run 46287766779)

**SQLite3MC: 44 pass, 1 fail, 0 inconclusive, 1 partial**

- FAIL: **S-05c** (`Password=` keyword). Native `e_sqlite3` reports no encryption support. Unchanged from S0.
- Partial: **S-09** (pragma only). The file-level evidence is S-09a to S-09f below.
- PASS, temp-file confidentiality: S-09a (1 sorter spill file, 4,678,028 B, token absent), S-09b (no temp files with `temp_store=MEMORY`), S-09c (journal and DB mid-transaction, token absent), S-09d (WAL and SHM during uncheckpointed writes, token absent), S-09e (backup directory after the operation, token absent), S-09f (2 concurrent sort spill files, token absent).
- PASS, power-loss and recovery (process kill, see 8.4): R-01 to R-06, R-07, R-08.
- PASS, wrapper: W-01 to W-09 (see 8.2).
- PASS, keyed storage: S-02 to S-08, B-01 to B-04, D-01, S-03 FTS5 MATCH, S-04a/b cross-read with stock SQLite.

**SQLCipher: 40 pass, 5 fail, 0 inconclusive, 1 partial**

- FAIL: **S-05c** (same as SQLite3MC, unchanged).
- FAIL: **S-09a**. Sorter spill file `etilqs_*` (4,668,908 B) contains the synthetic plaintext token. Failed in all five CI runs that tested it: 46281158347, 46282867608, 46284532534, 46286155134 and 46287766779.
- FAIL: **S-09f**. Two concurrent sorts; both spill files (about 3.1 MB each) contain the token.
- FAIL: **R-01**. The check reports "wrong-key attempt modified the database file". See 8.4 for the cause.
- FAIL: **R-07**. First byte change is at `dispose`, after the wrong-key read has failed. See 8.4.
- PASS: S-09b, S-09c, S-09d, S-09e, W-01 to W-09, R-02 to R-06, R-08, and the same keyed and backup tests as SQLite3MC.

Both candidates: reproducibility identical in every CI run that tested it (8.5).

### 8.2 S-05c evaluated through the controlled opening wrapper

The original S-05c test is **kept and still FAILS on both candidates.** It asks whether the `Password=` keyword works through `Microsoft.Data.Sqlite`. That keyword is **unsupported** with this native build, and the failure is correct behaviour for a build without the keyword. It is distinct from successful native encryption.

To evaluate the encryption path without that keyword, the spike added a guarded opening wrapper (`OpenGuarded`) and tests W-01 to W-09:

| Test | Criterion | SQLite3MC | SQLCipher |
|---|---|---|---|
| W-01 | Create, write, reopen with the same key, read back | PASS | PASS (run 46281158347; not re-listed in run 46287766779 annotations) |
| W-02 | Wrong key refused; exception has no key material, no SQL, no inner exception | PASS | PASS |
| W-03 | Missing database refused when `createNew=false`; no file created | PASS | PASS |
| W-04 | `createNew` over an existing file refused; bytes unchanged | PASS | PASS |
| W-05 | New file has no plaintext SQLite header and no plaintext marker | PASS | PASS |
| W-06 | Raw unkeyed connection cannot read the file | PASS | PASS |
| W-07 | Alternating right and wrong keys over 5 cycles never grants access or poisons later opens | PASS | PASS |
| W-08 | Empty key refused before any file is touched | PASS | PASS |
| W-09 | Managed console output has no key material during a wrong-key attempt | PASS | PASS |

Limits of W-09: it checks **managed** console output only. Native stderr is not captured. SQLCipher writes codec diagnostics such as `hmac check failed` to native stderr (S0 finding 2). That leak is **not** tested by W-09 and remains open for both candidates.

The wrapper is a spike harness, not production code. Production key management (derivation, storage, DPAPI or similar) is **not** designed or tested (see §6 of S0 and the OD list).

### 8.3 S-09: temp-file confidentiality

Acceptance criteria as applied: for every scanned file, the synthetic token must not appear in plaintext, and a positive control (stock SQLite, S-00) must show the scanner finds plaintext.

| Surface | Scanned | SQLite3MC | SQLCipher |
|---|---|---|---|
| Temp files, `temp_store=MEMORY` (S-09b) | Files observed mid-query | 0 files (PASS) | 0 files (PASS) |
| Temp sorter spill, one sort (S-09a) | Files observed mid-query | 1 file, token absent (PASS) | 1 file, **token present** (FAIL) |
| Temp sorter spill, two concurrent sorts (S-09f) | Files observed during overlap | 2 files, token absent (PASS) | 2 files, **token present** (FAIL) |
| Rollback journal and DB mid-transaction (S-09c) | `.db-journal`, `.db` | token absent (PASS) | token absent (PASS) |
| WAL, SHM and DB, uncheckpointed (S-09d) | `.db-wal`, `.db-shm`, `.db` | token absent (PASS) | token absent (PASS) |
| Online backup destination (S-09e) | Files after operation only | token absent (PASS) | token absent (PASS) |

S-00 (positive control, stock SQLite) finds the token, so the scanner works. The `token=YES` results for SQLCipher are real plaintext in temp files, not a scanner fault.

**Gaps in S-09 (both candidates):**
- Backup temp state **during** a backup was not observed (S-09e checks only post-operation files).
- Temp files were observed at the moments the harness chose, not at every moment.
- SQLite3MC's temp-file encryption is inferred from the scan results. It is not verified from source in this spike.

**Position:** S-09 **does not pass for SQLCipher** in this configuration, because plaintext appears in sorter spill files even with the pragma read-back. SQLCipher's sorter spill is the failing surface. S-09 passes for SQLite3MC on the surfaces listed above, with the gaps stated. Neither result is relaxed.

### 8.4 Power-loss and recovery (process kill; not power loss)

All R-tests kill a separate Python child process (`crash_child.py`, `synchronous=FULL`, WAL) with `TerminateProcess`. The OS page cache is **not** discarded, so these tests cover application-level crash recovery, **not** power-loss durability. A real power-cut test needs a VM or hardware test, which was not run.

| Test | Scenario | SQLite3MC | SQLCipher |
|---|---|---|---|
| R-01 | Kill with an uncommitted batch open; recovery keeps exactly the committed rows; wrong key does not modify files | PASS | **FAIL** (see below) |
| R-02 | Kill during commit loop; rows are whole batches | PASS | PASS |
| R-03 | Backup after recovery is consistent | PASS | PASS |
| R-04 | Restore of backup opens with key, integrity ok, row count equal | PASS | PASS |
| R-05 | Second crash cycle on recovered DB resumes with exact counts | PASS | PASS |
| R-06 | Rollback leaves committed state unchanged | PASS | PASS |
| R-07 | Stage diagnosis for wrong-key session (raw connection) | PASS | **FAIL** (see below) |
| R-08 | Control: the same sequence with the **correct** key | PASS | PASS (records the same dispose change) |

**R-01 and R-07 for SQLCipher, root cause.** The R-07 stage trace fingerprints DB and WAL bytes at each step:

- After open (no key): unchanged.
- After wrong `PRAGMA key`: unchanged.
- After failed read (SQLite code 26): unchanged.
- After **dispose**: **changed** (DB 4,096 B to 20,480 B; first differing byte at offset 16).

The correct-key reopen then returns `integrity_check=ok` and 500 rows, so **no data is lost**. R-08 runs the same sequence with the **correct** key and produces the **same** change at dispose. The change is therefore caused by SQLCipher's checkpoint on connection close, **not by the wrong key**. The wrong-key attempt itself (open, `PRAGMA key`, failed read) does not write.

Status: R-01 still FAILS as written, because its check spans the whole session including dispose. That check is **not** relaxed. On the evidence, the wrong key does not itself cause a write. However, R-01's assertion that the wrong-key session does not modify files is contradicted for SQLCipher at close. It remains an open finding for SQLCipher until an Owner decides whether a checkpoint-on-close write is acceptable for a file that a wrong-key session has touched.

SQLite3MC shows no change at dispose in the same sequence. **The reason for that difference is not established.** It is recorded as an open question.

### 8.5 Reproducibility

Reproducibility means: rebuild each candidate from a clean CMake directory in the **same absolute work path** within one job, and compare the DLL bytes.

| Run | SQLite3MC | SQLCipher |
|---|---|---|
| 46279545020 (`d640c00`, build failed) | identical (`99866cd0…`) | **not identical** (`bbd7ce55…` vs `8c335f91…`); work path changed between builds |
| 46281158347 (`80061e0`) | identical (`99866cd0…`) | identical (`bbd7ce55…`) |
| 46284532534 (`9fad1f8`) | identical | identical |
| 46286155134 (`3583d70`) | identical | identical |
| 46287766779 (`af502d0`) | identical (`99866cd0…`) | identical (`bbd7ce55…`) |

Interpretation: the build is reproducible **within one runner image, one toolchain and one work path**. The DLL hashes were **stable across separate CI runs** (same runner image): SQLCipher `bbd7ce55…` in three runs, SQLite3MC `99866cd0…` in five. The earlier SQLCipher mismatch came from a different work path, not from nondeterminism at a fixed path.

**Residual supply-chain risk (not closed by this spike):**

- Toolchain pins are recorded (`Get-ToolchainInfo`) but are GitHub-hosted runner defaults, not locked. A runner-image update can change MSVC, Windows SDK or CMake.
- Source is pinned by tag and by commit SHA (`pins.json`). Tag signatures were not verified.
- OpenSSL 3.5.9 is built from source with a pinned build date. Its source hash is recorded, but the OpenSSL signature was not checked.
- Independent reproduction on a second machine or runner image was **not** performed.
- No binary provenance attestation, SBOM or signing of the built DLLs exists.

### 8.6 Native diagnostics and secret handling

- SQLCipher codec diagnostics reach native stderr (S0 finding 2). Not captured by any test. Open for both candidates.
- No test checks the key against native stderr. W-09 checks managed output only.
- Exceptions from the wrapper contain no key material (W-02).
- Keys are random per run and never stored, never placed on the command line (crash child reads `SPIKE_KEY` from the environment).

## 9. S0.2 status

| Item | Status |
|---|---|
| S-05c evaluated through the wrapper | **Done** on both. Original S-05c still FAILS. Unsupported keyword is distinct from successful native encryption. |
| S-09 temp-file confidentiality | **Not passed for SQLCipher** (S-09a, S-09f). **Passed for SQLite3MC** on the listed surfaces, with the gaps in §8.3. |
| Reproducibility | **Reproducible** within one runner image and fixed work path. Residual supply-chain risk listed in §8.5. |
| Power-loss and recovery (process kill) | **Complete for the process-kill scenarios.** Real power loss **not tested**. |
| Wrong-key write (R-01 / R-07) | **SQLCipher checkpoint-on-close** writes the file regardless of key (R-08). Wrong key itself does not write. Open. |
| Windows CI | **Available**: run 46287766779 (spike), run 46287766734 and 46287771440 (production, `af502d0`). |
| Production | **Unchanged.** Persistence disabled. No production code or dependency changes in this addendum. |
| D2-10 | **UNRESOLVED.** No Owner decision recorded. Both candidates remain PROPOSED. |
| PR #8 | **Unmerged.** |

*Executed in CI, not passed as production. Spike evidence only. No production approval for either candidate. D2-10 UNRESOLVED.*

## 10. S0.2 follow-up on the current assigned branch — evidence and failure analysis

This section continues the existing isolated S0.2 spike on `arena/073280ba-aeron-core`, based on `33bbd6a96a074dadf0ee7f96a45412a83745c4eb`; it does not restart S0.1 or recreate Phase 1. Initial behavioral results are from commit `2e3a908b856f1609858280227b98ec03fd18c986`. A candidate-provider follow-up at `56c24e167c90d79f34c565c6957e700187c3b12d` stopped before tests because its requested provider-package versions were unavailable (run 46344479734). The pins were corrected to the published 2.1.11 versions; the latest behavioral results are from commit `e7832c24acad33589774ecc3f83b08c2ceb71642` (run 46346515367). PR #8 remains Draft and open on its separate head `c8c9dc187c22425776374a49eba0a45c4b8a4b6b`. Production source, production dependencies, decision records, and the PR's README/notice changes were not modified.

### 10.1 Latest verified Windows evidence

| Item | Result |
|---|---|
| Initial S0.2 behavioral run | [Run 46341988154](https://github.com/studioavenox-ux/aeron-core/actions/runs/46341988154), head `2e3a908b856f1609858280227b98ec03fd18c986`: both candidate test gates failed. Its exact results are retained as historical evidence below. |
| Provider-identity package attempt | [Run 46344479734](https://github.com/studioavenox-ux/aeron-core/actions/runs/46344479734), head `56c24e167c90d79f34c565c6957e700187c3b12d`: candidate native builds/rebuilds and hash comparisons completed, but `dotnet run` could not restore provider packages at 2.1.13 (NU1102; nearest available version 2.1.11). Neither job executed spike tests; no behavioral result. |
| Latest S0.2 behavioral run | [Run 46346515367](https://github.com/studioavenox-ux/aeron-core/actions/runs/46346515367), head `e7832c24acad33589774ecc3f83b08c2ceb71642`: SQLite3MC passed all 49 tests; SQLCipher passed 44/49 and failed five strict tests. Its complete test summary is below. |
| AERON Windows CI | [Run 46348392849](https://github.com/studioavenox-ux/aeron-core/actions/runs/46348392849): **passed**, .NET SDK `10.0.404`, 142 tests passed, 0 failed. This is production-branch CI evidence, not encryption approval. |
| Path-aligned clean-Windows reproducibility | [Run 46348392792](https://github.com/studioavenox-ux/aeron-core/actions/runs/46348392792): all four independent clean-VM build jobs and both DLL/generated-input/compiler/SDK comparison jobs **passed** using the same absolute work-directory convention as the S0 workflow. This is build-comparison evidence only, not signed provenance or production readiness. |

The latest run 46346515367 result annotations report:

| Candidate | Count | Acceptance failures | Other verified S0.2 observations |
|---|---:|---|---|
| SQLite3MC 2.7.1 | 49/49 passed; 0 failed | None in this 49-test spike run | S-05c passed using `Password=` for create and reopen/read. W-10 refused pooled wrong-key access; W-11 captured 0 native-stderr characters. S-09a through S-09g and R-01 through R-09 passed. |
| SQLCipher 4.20.0 | 44/49 passed; 5 failed | W-10, S-09a, S-09f, R-01, R-07 | S-05c passed using `Password=` for create and reopen/read. W-11 found neither key in output; stdout was 0 characters and native stderr 492. S-09b through S-09e and S-09g, and R-02 through R-06 and R-08 through R-09 passed. |

Details preserved from run 46346515367:

- **S-05c passed for both** after using the candidate-specific provider identity: `Password= create + reopen + readback ok`. The criterion was not relaxed.
- **S-09 sorter spills:** SQLite3MC's one spill (4,678,028 bytes) and two concurrent-sort spills (2,839,968 and 3,114,982 bytes) were readable and contained no synthetic token. SQLCipher's one spill (4,668,908 bytes) and both concurrent-sort spills (3,108,902 and 2,539,520 bytes) contained the token. S-09b observed no temp files in memory mode; S-09c and S-09d found no token in journal/database and WAL/SHM/database files; S-09e found no token in post-backup files. These results do not excuse SQLCipher's file-backed-sort failures.
- **In-flight backup and crash recovery:** S-09g passed for both: SQLCipher recorded 16 complete in-flight scans and SQLite3MC 3, with no token in the scanned source/destination/journal files. R-09 passed for both: the child was killed after 17 copied pages; source remained intact and the destination restored with 16,384 rows. These are process-kill tests, not power-loss tests.
- **R-01/R-07:** SQLCipher R-01 still reported that the wrong-key attempt modified the database. R-07 narrows the first observed byte change to connection dispose: bytes were unchanged after open, wrong `PRAGMA key`, and failed read (SQLite 26), then changed at dispose. The correct-key R-08 control also changed bytes at dispose and reopened with 500 rows. This does not establish the precise mechanism or make R-01 pass; the no-modification criterion remains failed as written.
- **Native diagnostics:** W-11 found no key in captured output for either candidate. SQLCipher did emit 492 characters on native stderr; the probe checks key absence, not whether every diagnostic is appropriate for production logging.

### 10.2 Reproducibility comparison and limits

The S0 workflow's same-job SQLCipher build/rebuild matched at SHA-256 `bbd7ce555d53a67ce97ba291352cb4df8d6abe18104608f4bac2ae9715b9bbb7` in runs 46341988154 and 46346515367. Earlier clean-VM runs 46341988255, 46344479725, and 46346515340 used `$RUNNER_TEMP/d2-10-clean-build` and produced byte-identical pairs at `deb7cec0d366bb3b946d6bd53a33254b83c6456534816b9ef4a19f6ccc4e565b`, which differed from the S0 workflow. We aligned the reproducibility workflow to use S0's `$RUNNER_TEMP/d2-10-build` path. In the resulting [run 46348392792](https://github.com/studioavenox-ux/aeron-core/actions/runs/46348392792), the two independent SQLCipher VM builds matched at `bbd7ce555d53a67ce97ba291352cb4df8d6abe18104608f4bac2ae9715b9bbb7`, equal to the S0 hash. This supports work-directory path sensitivity as the explanation for the earlier difference, although the exact byte-level source was not isolated and the manifests/raw logs were not available for inspection here. SQLite3MC matched at `99866cd0a5378081b55856a3eef33a3a94b4c1d37328d480df887120a44dec4f` across the same workflows. The aligned independent clean-pair comparisons passed; this remains reproducibility evidence for these pinned inputs/toolchains, not signed provenance or a guarantee across arbitrary runner images or paths.

GitHub's check annotations and job summaries were readable. I attempted to download the Actions artifact ZIPs and job logs, but the signed `actions-results` blob-host requests returned EOF from this sandbox. The exact per-test and hash details above are taken from the complete check annotations; runner manifests and raw logs were not independently inspected here.

### 10.3 Failure investigation and spike-only follow-up

**S-05c — provider identity, not a change to the acceptance test.** Microsoft.Data.Sqlite.Core `10.0.15` checks `SQLitePCLRaw.raw.GetNativeLibraryName()` before processing `Password=`. Its [`SQLitePCLExtensions` source](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/Extensions/SQLitePCLExtensions.cs) marks `e_sqlite3` as not encryption-capable and `e_sqlcipher` / `e_sqlite3mc` as encryption-capable; [`SqliteConnectionInternal`](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteConnectionInternal.cs) throws before issuing `PRAGMA key` when the provider name is rejected. The spike had loaded both encrypted candidates through the generic `e_sqlite3` provider, so the old S-05c failure was a managed-provider identity mismatch, not evidence that the native key path itself failed. The spike now selects the candidate-specific `e_sqlcipher` or `e_sqlite3mc` provider while resolving its native import to the same self-built DLL; S-05c creates, closes, reopens, and reads using `Password=` both times. The criterion is unchanged. The initial provider package pins at 2.1.13 failed restore in run 46344479734; after correcting them to the published 2.1.11 packages, run 46346515367 recorded S-05c **PASS for both candidates** (`Password= create + reopen + readback ok`). This is test evidence only, not production approval.

**W-10 — pooling remains unsafe for SQLCipher in the tested path.** With `Pooling=True` and the key supplied after open via `PRAGMA key` (therefore absent from the connection string), SQLCipher returned the protected row to the wrong-key connection in runs 46341988154 and 46346515367. SQLite3MC refused it in both runs. Microsoft.Data.Sqlite's [`SqliteConnectionFactory`](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteConnectionFactory.cs) indexes pool groups by connection string, and [`SqliteConnectionPool`](https://github.com/dotnet/efcore/blob/v10.0.15/src/Microsoft.Data.Sqlite.Core/SqliteConnectionPool.cs) returns previously pooled native connections; the test repeats the same connection string while changing only its later `PRAGMA key`. `OpenGuarded` disables provider pooling. The harness refinement now records wrong-key access and checks correct-key recovery before failing; run 46346515367 validated that behavior. SQLCipher still fails W-10; the observed wrong-key read remains a strict failure, not a pass.

**S-09 — plaintext file-backed sorter spill remains a SQLCipher acceptance failure.** The harness explicitly forces `PRAGMA temp_store=FILE` for S-09a and S-09f; the observed `etilqs_*` files contained the token. The memory-mode observation is not a substitute for these criteria. The precise native implementation cause has not been proven, and no criterion was relaxed.

**R-01/R-07 — close-time write remains unresolved.** The stage trace and correct-key control show a write on dispose in both sequences. It is therefore not isolated to the wrong key, but R-01 still fails its strict no-file-change assertion. Do not reclassify it as a pass or assume a specific checkpoint mechanism without further evidence.

The follow-up remains confined to `spikes/d2-10-sqlcipher/` and the separate non-production workflows. The spike still uses `OpenGuarded` to reserve new files with `CreateNew`, open in `ReadWrite` mode with pooling disabled, apply `PRAGMA key` as the first SQL statement, verify a read before returning a connection, and emit sanitized failures. S-09 treats unreadable files as inconclusive, requires observed WAL/SHM/journal coverage, scans during backup, and fails closed on incomplete watcher coverage. R-09 interrupts SQLite's incremental backup API in a child process; child keys remain environment-only.

**Status:** the latest behavioral run passed SQLite3MC 49/49 and SQLCipher 44/49. The provider-identity issue is resolved in the spike test harness and S-05c passes for both, but SQLCipher still fails W-10, S-09a, S-09f, R-01, and R-07. Aligning clean-runner work paths made the independent SQLCipher hash match the S0 hash; this supports path sensitivity, but does not establish signed provenance or arbitrary-environment reproducibility. A 49/49 SQLite3MC spike result is not production approval or a candidate selection. D2-10 remains **UNRESOLVED**; D2-11 remains separate, is now an open register entry (`UNRESOLVED`, opened 2026-12-05 under R0), and has no Owner decision; OD-1 through OD-8 remain unapproved; persistent memory remains disabled. No candidate is approved or selected for production. PR #8 remains Draft and unmerged.
