# D2-10 Data Protection Proposal (Revision 2): Persistent SQLite Memory

> **Status: PROPOSED. NOT APPROVED. NOT DECIDED.**
> This revision corrects Revision 1 (`91259e1`). It does not approve D2-10, does not authorise persistent storage, does not add a dependency, and does not change the M2 Decision Register (`docs/specifications/M2/M2-DECISION-REGISTER.md`).
> Production memory remains `MemoryStorageMode.Disabled` (default) and in-process `EphemeralInMemory` only. Persistent storage of real user data stays **blocked** until the Owner records decisions and approves a separate implementation step.

- **Branch:** `arena/64f6701f-aeron-core`
- **Baseline:** `134324b` (Phase 1 memory integration; Windows CI success on push run `46229011865` and pull_request run `46229015619`)
- **Companion document:** `docs/foundation/D2-10-SPIKE-REPORT.md`. S0 spike executed in Windows CI (run 46274363108, commit `ffc95fa`). Result: 21 of 22 tests pass on each candidate. Not passed under the plan's own rule: S-09 partial, and an added test (S-05c, `Password=` keyword) fails on both. Non-production evidence only. Nothing in this proposal is approved.
- **Phase:** Proposal only. No source change, no dependency change, no Phase 2 work.

---

## 0. What changed from Revision 1

| # | Revision 1 said | Correction (evidence in section 11) |
|---|---|---|
| C1 | `SQLitePCLRaw.bundle_sqlcipher` is a free Apache-2.0 route to SQLCipher. | **Wrong as a current recommendation.** Version 1.1.14 is superseded. NuGet names `bundle_e_sqlcipher` as the successor, marked legacy and deprecated, at 2.1.11. |
| C2 | Microsoft's sample shows a usable SQLCipher path. | The sample relies on the deprecated bundle. It shows the API shape, not a current supply path. |
| C3 | E1 (SQLCipher) recommended, with a free native bundle. | **Revised.** No free, maintained, prebuilt SQLCipher bundle exists for .NET. The only free route is to build SQLCipher from its BSD-3-Clause source in AERON's own CI. That makes AERON responsible for the native build and its security updates. |
| C4 | `Microsoft.Data.Sqlite.Core` replaces `Microsoft.Data.Sqlite`. | Core 11.0.0 targets net10.0 and is managed-only. AERON pins 10.0.15, and the pairing has not been checked. Treated as an open compatibility item. |
| C5 | D2-10 covers memory at rest, and Phase 1 cites it for that. | **Wrong.** D2-10 covers secret-shaped material in state files and diagnostics. Memory at-rest encryption is a **new, separate** Owner decision (OD-1). |
| C6 | Recovery and backup were described as one policy. | Split into a data-classification policy (rebuildable, source, user-created, unrecoverable) and a separate backup scope with retention and restore testing. |
| C7 | Cloud backup listed as a possible option. | No cloud destination is proposed or configured. Any destination needs Owner approval. |

---

## 1. Register mapping (corrected)

| Register item | Scope as recorded | Relevance to this proposal |
|---|---|---|
| **D2-10** (`UNRESOLVED`) | Secret-shaped material in state files and diagnostics. Open questions: ACL hardening of DPAPI-protected vault material; whether vault bytes must be barred from logging. Alternatives A (structural logger ban), B (SHA-256 fingerprint), C (DPAPI blob prefix in redaction filter). Recommendation A+B. | **Does not cover memory or document at-rest encryption.** Left unchanged by this proposal. |
| **D2-05** (`UNRESOLVED`) | Vault envelope encryption and algorithm policy. Recommendation A: AES-256-GCM with DPAPI-protected data key. | Relevant as a precedent for key handling. Implementing an algorithm is not approving it. |
| **D2-06** (`UNRESOLVED`) | Vault key recovery and backup. Recommendation B: Owner-passphrase-wrapped data key in backup. Rejects DPAPI blobs as restorable after a device reset. | Relevant to recovery design (section 5). |
| **D2-11** (**open**, `UNRESOLVED`) | Memory and document at-rest encryption. | Recommended home for the decision in OD-1. The entry was opened on 2026-12-05 under Season 2 Mission 01 (R0) so the decision has a record. Opening it selected no option and resolved nothing; **OD-1 is still open and unapproved.** |

---

## 2. Requirements

| # | Requirement | Source |
|---|---|---|
| R1 | Native Windows desktop, .NET 10, SQLite in `Aeron.Infrastructure` | Directive D |
| R2 | ₹0 budget; no paid service, paid licence or paid library | Owner constraint |
| R3 | No homemade cryptography; use vetted libraries or built-in .NET primitives | Owner constraint |
| R4 | Do not weaken SecurityKernel, audit ledger or Owner authentication (D2-01) | Owner constraint |
| R5 | Fail closed: if the key or the store cannot be verified, memory does not start | Directive D |
| R6 | Keys never appear in logs, audit records or exceptions (D2-10 A+B) | Register D2-10 |
| R7 | No dependency on a deprecated or unmaintained native package | This revision |
| R8 | Any native cryptographic build must have a named owner, a build recipe in source control, and a reproducible CI build | This revision |
| R9 | Migration never silently converts or overwrites an existing database | Proposal |
| R10 | Production persistence stays disabled until the Owner decides D2-10 and D2-11 | Directive D |

---

## 3. Native SQLite and encryption options

### 3.1 Verified package facts

| Package or source | Status (verified in this revision) | Licence (verified) | Implication |
|---|---|---|---|
| `SQLitePCLRaw.bundle_e_sqlcipher` 2.1.11 | **Legacy and deprecated** on NuGet. Maintainer: no longer distributed free since SQLitePCLRaw 3.0. | Apache-2.0 (wrapper) | **Do not use.** |
| `SQLitePCLRaw.bundle_sqlcipher` 1.1.14 | **Superseded.** NuGet directs to `bundle_e_sqlcipher`. | Apache-2.0 (wrapper) | **Do not use.** |
| `SQLitePCLRaw.bundle_e_sqlite3mc` | **Deprecated** by the maintainer. | Apache-2.0 (wrapper) | **Do not use.** |
| SQLitePCLRaw maintainer statement (wiki, Jan 2026; README) | Since 3.0, no free encryption-enabled builds are published. Paid encryption builds are sold through SourceGear's build service, and SEE is proprietary. | — | Confirms no free prebuilt route. |
| `SQLitePCLRaw.provider.e_sqlite3` 3.0.5 | Available. Imports `e_sqlite3`. Maintainer's documented route for a custom crypto build: name the native library `e_sqlite3`, then use `SQLitePCLRaw.config.e_sqlite3`. | Apache-2.0 | **Candidate loader path for a self-built binary.** Must not be combined with `SourceGear.sqlite3`, which also supplies `e_sqlite3`. |
| `SQLitePCLRaw.config.e_sqlite3` 3.0.5 | Available. Supplies initialisation for any native library named `e_sqlite3`. Does not ship a native binary. | Apache-2.0 | Candidate. |
| `SQLitePCLRaw.provider.dynamic_cdecl` 3.0.5 | Available. Loads the native library by name at runtime. | Apache-2.0 | Fallback if the static provider cannot load the self-built library. |
| SQLCipher Community (`sqlcipher/sqlcipher`) | Maintained by Zetetic. Source only. Compile flags: `SQLITE_HAS_CODEC`, `SQLITE_TEMP_STORE=2` or `3`, `SQLITE_EXTRA_INIT`, `SQLITE_EXTRA_SHUTDOWN`, `SQLITE_THREADSAFE`. Crypto provider required: OpenSSL, LibTomCrypt, CommonCrypto or NSS. The Windows build recipe is **not** documented in the README. | **BSD-3-Clause**, Copyright ZETETIC LLC | Free to build. **Not an officially supported Zetetic binary.** |
| Zetetic commercial .NET packages | Commercial and Enterprise only. Licence-gated: missing `PRAGMA cipher_license` returns SQLITE_AUTH (23). Trial may not be used in production. | Proprietary | **Excluded by R2** unless the Owner approves a paid licence. |
| SQLite3 Multiple Ciphers (`utelle/SQLite3MultipleCiphers`) | Source available. Recipe for a Windows build is in the project. | **MIT**, Copyright 2019–2026 Ulrich Telle | Free to build. Not an officially supported vendor binary. Alternative to SQLCipher. |
| `Microsoft.Data.Sqlite` 10.0.15 (current AERON pin) | Uses `e_sqlite3` by default. No encryption. | MIT | Baseline. |
| `Microsoft.Data.Sqlite.Core` 11.0.0 | Managed-only. Targets net10.0. Depends on `SQLitePCLRaw.core` ≥ 3.0.5. | MIT | Version pairing with AERON's 10.0.15 pin not verified. |

**Key conclusion.** There is no free, maintained, prebuilt SQLCipher or SQLite3MC package for .NET that AERON can use under R2. The only free routes are:

1. **Self-build** SQLCipher (BSD-3) or SQLite3MC (MIT) in AERON's own pipeline, and load it through `e_sqlite3`.
2. **Buy** a Zetetic commercial licence or a SourceGear build (excluded unless the Owner approves spending).
3. **Use an unofficial third-party NuGet build** (rejected: no support, unknown provenance, cannot satisfy R8).

Route 1 is the only option that satisfies R2, and it moves responsibility for the native build, its patches and its crypto provider onto AERON.

### 3.2 Engine options

| Option | Summary | Advantages | Disadvantages / risks | Verdict |
|---|---|---|---|---|
| **E1. Self-built SQLCipher** (BSD-3) | Build from source in CI. Page-level AES-256 with HMAC. | Widely deployed encryption design. Free licence. Whole-file encryption. Unkeyed databases behave as plain SQLite (per upstream README; verify). | AERON owns the build. The Windows crypto provider is undecided (OpenSSL is the documented example; its licence and bundling must be checked). FTS5 must be enabled explicitly (`--enable-fts5` in upstream test notes). No vendor security advisories or SLA. | **Preferred candidate, pending spike.** |
| **E2. Self-built SQLite3 Multiple Ciphers** (MIT) | Build from source. Several cipher schemes. | MIT licence. Maintained by one developer with an active history. | Less standard in .NET. Chosen cipher and parameters must be fixed and documented. Same self-build burden as E1. | **Fallback candidate.** |
| **E3. Application-level field encryption** on stock SQLite | AES-GCM over document text. | No native change. | **FTS5 indexes plaintext tokens.** Encrypting only the text leaves the index readable. Encrypting the index destroys search. | **Not recommended.** |
| **E4. Whole-file wrapper** (decrypt on open) | Temp plaintext file. | Simple to explain. | Plaintext on disk while open. Crash leaves plaintext. WAL and temp leakage. | **Rejected.** |
| **E5. OS-level encryption only** (BitLocker, EFS) | Windows feature. | Free. No app code. | Not verifiable by AERON. Not present on all editions. EFS does not stop the same user. | **Complementary control only.** |
| **E6. Keep memory ephemeral** | Status quo. | No at-rest risk. | No persistent memory. | **Default until the Owner decides.** |
| SEE, Zetetic commercial, SourceGear build | Paid. | Vendor support available. | Excluded by R2. | **Excluded** unless the Owner approves a paid option, which would be a new decision. |

### 3.3 Support and licence assessment

| Route | Licence cost | Support | Security patch responsibility | Notes |
|---|---|---|---|---|
| Self-built SQLCipher (E1) | ₹0 (BSD-3, with attribution) | None from Zetetic; community only | **AERON** (rebuild on each SQLCipher and SQLite advisory) | Attribution required in notices. Must confirm the crypto provider's licence. |
| Self-built SQLite3MC (E2) | ₹0 (MIT) | None from the project | **AERON** | Attribution required. |
| Zetetic commercial | Per app and per platform. Commercial from about **$999/year** (vendor page, not verified against a current quote). | Email support, no SLA at Commercial tier. Enterprise adds SLA and FIPS builds. | Vendor | **Excluded by R2.** Recorded for the Owner's information only. |
| SourceGear build service | Paid. Price on request. | Paid tiers | Vendor | **Excluded by R2.** |

The Owner should understand that choosing a free route transfers the native-build maintenance burden to AERON. That cost is not zero, and it is not offset by any vendor support.

### 3.4 Process-wide native library

`Microsoft.Data.Sqlite` loads one native SQLite per process. Any switch from the default `e_sqlite3` affects the whole process, including `SqlitePersistence` (WAL, `synchronous=NORMAL`) and the existing foundation tests. Requirements:

- Unkeyed compatibility with `SqlitePersistence` must be shown by existing tests, not assumed.
- The foundation database stays plaintext unless OD-4 says otherwise.

---

## 4. Key generation, storage and access

These sections are unchanged in principle from Revision 1. They apply only if the Owner approves persistence.

| Option | Summary | Verdict |
|---|---|---|
| **K1. DEK wrapped by DPAPI CurrentUser** (existing `DpapiDataProtector`, separate entropy label, for example `AERON-MEMORY-DEK-V1`) | Free, in-box. Any process running as the same user can unprotect it. Lost on profile loss or new device. | **Recommended for daily unattended start.** |
| **K2a. 256-bit random recovery code, shown once** | Wraps the same DEK with AES-256-GCM. No KDF needed. | **Recommended** for recovery. |
| **K2b. Passphrase with PBKDF2-HMAC-SHA256** (built-in `Rfc2898DeriveBytes`) | Weaker against offline attack on a stolen backup. Iteration count set at implementation time. | Alternative, Owner choice. |
| **K3. TPM-sealed key with Windows Hello PIN** | Hardware-bound. Depends on D2-01, which is conditional. | Deferred. |
| **K4. Per-record keys** | Not needed at expected scale. | Not recommended now. |

**Random DEK, never derived from machine or user names.** Keys must never be logged. Residual risk: K1 does not protect against code already running as the same user. The Owner decision must state this.

---

## 5. Recovery policy (revised)

### 5.1 Data classes

| Class | Definition | Examples in AERON | Recoverable after key loss? | Recoverable after device loss? | Policy |
|---|---|---|---|---|---|
| **Rebuildable indexes** | Derived entirely from other data and regenerable. | FTS5 index tables and any cached chunk boundaries. | Yes, by re-ingestion. | Yes, if source documents survive. | Do not back up as the primary copy. Rebuild on restore. |
| **Source documents** | User-supplied files. Their authoritative copy is outside AERON. | PDFs, text, RTF files the user ingested. | Yes, if the user still has the originals. | Yes, if the originals survive. | **Owner to decide** whether AERON keeps its own copy of source text, and where (OD-7). |
| **User-created memories** | Records created by the user or by memory extraction, with no external source. | Extracted or stored memory entries. | **No**, unless backed up. | **No**, unless backed up. | Must be included in backup scope if persistence is enabled. |
| **Unrecoverable data** | Data that is lost if the key is lost and no recovery copy exists. | Anything encrypted under a DEK with no recovery code and no backup. | **No.** | **No.** | Owner must accept this in writing (OD-6). |

### 5.2 Key-loss consequences

| Scenario | Consequence | Owner must accept? |
|---|---|---|
| Normal restart, same user, same device | DPAPI unwraps DEK. | No. |
| Windows reinstall or profile reset, recovery code kept | Restore from backup. Rebuild indexes from source where available. | Yes, by design. |
| Windows reinstall, **no** recovery code | Encrypted database is unreadable. Source documents rebuild the index. **User-created memories are lost.** | **Yes (OD-6).** |
| Recovery code lost, device intact | Memory works. A later backup cannot be restored with the lost code. Rekey is required. | Yes, with the rekey procedure stated. |
| DEK compromised | Rekey to a new DEK, rewrap envelopes, re-issue recovery code, and treat old backups as compromised. | Procedure to be documented. |
| DPAPI blob corrupted | Fail closed. Do not create a new database over the file. Offer recovery only. | No. |

---

## 6. Backup scope (revised)

| Item | Proposed rule |
|---|---|
| **Local vs off-device** | Local only by default. Any off-device copy is a separate Owner decision (OD-7). |
| **Snapshot method** | SQLite online backup API, producing a consistent snapshot. Never copy a live WAL file. |
| **Contents** | Snapshot of the database (encrypted by the engine), plus the recovery-wrapped DEK envelope. Rebuildable index data may be excluded if the source is retained (OD-7). |
| **Never backed up** | DPAPI blob (non-portable), plaintext DEK, recovery code, plaintext export. |
| **Encrypted snapshots** | Encrypted by the database engine, not by an extra layer. Verify that the snapshot itself is encrypted (test in section 8). |
| **Recovery envelope** | Versioned envelope: key id, nonce, ciphertext, tag. Stored alongside the snapshot. Its loss makes the snapshot unreadable. |
| **Retention** | Owner to set the number of snapshots and the retention period (OD-7). Proposed default: keep the last 3 local snapshots, to be confirmed. |
| **Restore procedure** | Requires the recovery code. Restores to a clean profile, rewraps the DEK with the new device's DPAPI, runs `PRAGMA integrity_check`, then the FTS5 check, then marks memory `Running`. |
| **Restore testing** | A restore test runs in CI on the Windows runner with synthetic data, at every change to the backup code. An operational restore drill is recommended at least once per release, to be confirmed by the Owner. |
| **Interrupted backup or restore** | Original store untouched. Partial copy deleted and reported. |

---

## 7. Migration

- Memory has no persistent database today. The first persistent creation is a new file, so no memory migration is needed.
- Schema versioning via `PRAGMA user_version`. Unknown or newer versions are refused.
- Plaintext to encrypted conversion (only if needed later): export into a new file, verify row counts and FTS integrity, then atomically rename. Never convert in place. The plaintext original cannot be treated as securely erased on SSD or with OS caches.
- Opening an encrypted file without a key, or a plaintext file with a key, fails closed with a stable error code. Neither case converts or overwrites silently.
- The foundation database is out of scope (OD-4).

---

## 8. Test plan (synthetic data only, Windows CI)

| Area | Test |
|---|---|
| Native load | Self-built library loads through the chosen provider. Failure leads to `Faulted`, not a crash. |
| FTS5 under the engine | FTS5 create, insert, MATCH, and integrity check pass. |
| Unkeyed compatibility | Existing `SqlitePersistence` tests pass under the new native library. |
| Encryption at rest | Write synthetic tokens. Scan `.db`, `-wal` and `-shm` bytes. Assert no token appears. |
| Temp leakage | Temp store configured to memory, or verified. No plaintext in temp during FTS sorting. |
| Wrong or missing key | Stable failure code. |
| Key never logged | Inject synthetic DEK and recovery code. Assert neither appears in logs or exceptions. |
| DPAPI failure | Unprotect failure leads to `Faulted`, no fallback key, no database created. |
| Blob tamper | Single-byte change in DPAPI blob or envelope fails the GCM tag check. |
| Backup encryption | Backup snapshot contains no synthetic token in plaintext. |
| Backup consistency | Snapshot taken during a write passes `integrity_check`. |
| Restore round trip | Backup, wipe fixture, restore with recovery code, search results match. |
| Interrupted restore | Partial restore discarded. Original untouched. |
| Crash and power loss | Kill mid-write and mid-migration. No partial state accepted. |
| Migration mismatch | Plaintext opened as encrypted, and the reverse. Fail closed, no overwrite. |
| Durability | Memory database uses `synchronous = FULL`. Upstream notes that WAL with `NORMAL` may lose recent commits on power loss. |
| Architecture | No memory-key type reachable from `Aeron.Security` or `Aeron.Contracts`. |
| Regression | Full existing suite passes unchanged. Owner authentication tests unchanged. |

---

## 9. Failure handling

| Failure | Required behaviour |
|---|---|
| Native library fails to load | Memory `Faulted`. Kernel and lifecycle unaffected. Stable error code. |
| Key missing, DPAPI failure, envelope unreadable | Memory `Faulted`. Nothing created or overwritten. |
| Database corrupt or integrity check fails | Memory `Faulted`. Offer restore. Never auto-recreate. |
| Disk full | Transaction rolls back. Memory reports failure. Kernel unaffected. |

---

## 10. Owner decisions (revised OD-1 to OD-8)

All options are PROPOSED. None is approved. The recommendation column records what this proposal suggests, not a decision.

| ID | Decision | Options | Recommendation |
|---|---|---|---|
| **OD-1** | Register treatment of memory and document at-rest encryption | (a) Amend D2-10. (b) Open a new entry D2-11 and leave D2-10 as written. (c) Defer and keep memory ephemeral. | **(b).** D2-10 is not to be redefined by implication. |
| **OD-2** | Encryption engine | E1 self-built SQLCipher · E2 self-built SQLite3MC · E6 defer | **E1**, with E2 as fallback, both conditional on spike evidence. |
| **OD-3** | Native build supply chain and crypto provider | (a) AERON builds from source in CI, with a pinned upstream version, recorded provider, and attribution. (b) Paid Zetetic licence (needs spending approval). (c) Defer. | **(a)**, only after spike evidence. Owner names the person responsible for patching. |
| **OD-4** | Foundation database (`SqlitePersistence`) | Stay plaintext and record as a known gap · encrypt under a separate decision | Stay plaintext for now. Record the gap. |
| **OD-5** | Device key protection | K1 DPAPI CurrentUser · K3 TPM with PIN (later, depends on D2-01) | **K1** now. |
| **OD-6** | Recovery and data-loss policy | K2a recovery code shown once · K2b passphrase · no recovery | **K2a.** Owner also records: rebuildable indexes may be rebuilt from source; **user-created memories are not recoverable without backup**; the unrecoverable-data consequence (section 5.2) is accepted or rejected. |
| **OD-7** | Backup scope, destination and retention | Local encrypted snapshot plus envelope · off-device copy (separate decision, named provider) · exclude memory from backup. Retention period and count. Whether AERON keeps its own copy of source documents. | **Local encrypted snapshot plus envelope.** No off-device destination. Retention to be set by the Owner. |
| **OD-8** | Persistence enablement | Remain `Disabled` until S2 approval · enable after spike evidence | **Remain `Disabled`.** Persistence is enabled only by a later, explicit Owner approval after D2-10, D2-11 and the spike report are both recorded. |

Until the Owner records these, D2-10 stays **UNRESOLVED**, D2-11 stays **open and `UNRESOLVED`** (the entry exists as of 2026-12-05; no option has been selected), and production persistence stays **disabled**.

---

## 11. Sources consulted

- NuGet, `SQLitePCLRaw.bundle_e_sqlcipher` 2.1.11 (legacy, deprecated, depends on `SQLitePCLRaw.core`): https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlcipher
- NuGet, `SQLitePCLRaw.bundle_sqlcipher` 1.1.14 (superseded; successor named): https://www.nuget.org/packages/SQLitePCLRaw.bundle_sqlcipher
- NuGet, `Microsoft.Data.Sqlite.Core` 11.0.0 (managed-only, net10.0): https://www.nuget.org/packages/Microsoft.Data.Sqlite.Core/11.0.0
- NuGet, `SQLitePCLRaw.config.e_sqlite3` 3.0.5: https://www.nuget.org/packages/SQLitePCLRaw.config.e_sqlite3
- NuGet, `SQLitePCLRaw.provider.e_sqlite3` 3.0.5: https://www.nuget.org/packages/SQLitePCLRaw.provider.e_sqlite3
- NuGet, `SQLitePCLRaw.provider.dynamic_cdecl` 3.0.5: https://www.nuget.org/packages/SQLitePCLRaw.provider.dynamic_cdecl
- NuGet, `Microsoft.Data.Sqlite` 10.0.15: https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.15
- SQLitePCLRaw maintainer wiki, "SQLite encryption options for use with SQLitePCLRaw": https://github.com/ericsink/SQLitePCL.raw/wiki/SQLite-encryption-options-for-use-with-SQLitePCLRaw
- SQLitePCLRaw README (encryption, providers, `e_sqlite3`, SourceGear build service): https://github.com/ericsink/SQLitePCL.raw/blob/main/README.md
- SQLCipher README (compile flags, crypto providers, FTS5 test flag, compatibility): https://github.com/sqlcipher/sqlcipher/blob/master/README.md
- SQLCipher licence, BSD-3-Clause, ZETETIC LLC: https://github.com/sqlcipher/sqlcipher/blob/master/LICENSE.md
- SQLite3 Multiple Ciphers licence, MIT: https://github.com/utelle/SQLite3MultipleCiphers/blob/main/LICENSE
- Zetetic SQLCipher for .NET, licence model and `cipher_license` requirement: https://www.zetetic.net/sqlcipher/sqlcipher-for-dotnet/ and https://www.zetetic.net/sqlcipher/license/
- Zetetic Commercial and Enterprise support tiers: https://www.zetetic.net/sqlcipher/
- SQLite WAL durability note (`synchronous=NORMAL` may lose recent commits on power loss): SQLite documentation, consulted in an earlier session.
- AERON internal: `docs/specifications/M2/M2-DECISION-REGISTER.md`; `src/Aeron.Infrastructure/DpapiDataProtector.cs`; `src/Aeron.Infrastructure/SqlitePersistence.cs`; `docs/foundation/V-01-ARCHITECTURE-BLOCKER-REPORT.md`.

**Not consulted in this revision:** the SQLCipher Windows build recipe, the OpenSSL licence, and the Microsoft `EncryptionSample` source. Their facts are not stated above as verified. They are spike items.

---

## 12. Owner status addendum — 2026-12-13

The Project Owner confirmed **OD-8 Option (a)** in response to the explicit approval question in the ChatGPT conversation: “Do you approve OD-8(a): keep production persistence disabled until those requirements are satisfied?” The Owner's exact reply was: “ya”.

This is limited to an interim persistence hold. It does not resolve D2-10 or D2-11, approve any OD-1–OD-7 choice, approve an encryption engine, or authorize storage implementation, a durable usage ledger, a key, a backup, a migration, telemetry persistence, or a file-backed mode. Production persistence remains `Disabled`.

*D2-10 and D2-11 remain `UNRESOLVED`. OD-1–OD-7 remain open. OD-8 Option (a) is Owner-confirmed as a hold only.*
