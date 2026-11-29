# D2-10 Data Protection Proposal — Persistent SQLite Memory

> **Status: PROPOSED. NOT APPROVED.**
> This is a proposal for Owner review. It does not approve D2-10, does not authorise persistent storage, and does not change the M2 Decision Register (`docs/specifications/M2/M2-DECISION-REGISTER.md`).
> Production memory remains `MemoryStorageMode.Disabled` (default) and in-process `EphemeralInMemory` only. Persistent storage of real user data is **blocked** until the Owner records decisions OD-1 to OD-8 and approves a separate implementation step.

- **Branch:** `arena/64f6701f-aeron-core`
- **Baseline:** `134324b` (Phase 1 memory integration; Windows CI success on push run `46229011865` and pull_request run `46229015619`)
- **Phase:** Proposal only. No source change, no dependency added, no Phase 2 work.

---

## 1. Register mismatch the Owner must resolve first

The register entry **D2-10** currently reads: *"Secret-shaped material in state files and diagnostics"*. Its open question is whether DPAPI-protected vault material in the state directory needs ACL hardening, and whether vault bytes must be barred from logging. It does **not** cover encryption at rest for memory or documents.

Phase 1 cited D2-10 for memory encryption at rest (`MemoryOptions.cs`, `FoundationHost.cs`). That citation is broader than the register text. This proposal treats the memory question as a real open decision, but it cannot be recorded under D2-10 without an Owner decision.

Closely related register items, both `UNRESOLVED`:

- **D2-05** (vault envelope encryption and algorithm policy). The current vault implements AES-256-GCM with a DPAPI-protected key. Implementing an algorithm is not approving it.
- **D2-06** (vault key recovery and backup scope). The register already recommends option B: an Owner-passphrase-wrapped copy of the data key in backups. It rejects including DPAPI blobs as-is, because they cannot be restored after a device reset.

This proposal is consistent with D2-06 B and aligns with D2-05 option A. It must not be read as approving either.

---

## 2. Requirements (from the brief and the register)

| # | Requirement | Source |
|---|---|---|
| R1 | Native Windows desktop, .NET 10, SQLite in `Aeron.Infrastructure` | Directive D |
| R2 | ₹0 budget; no paid service or paid library | Owner constraint |
| R3 | No homemade cryptography; use vetted libraries or built-in .NET primitives | Owner constraint |
| R4 | Do not weaken SecurityKernel, audit ledger, Owner authentication (D2-01) | Owner constraint |
| R5 | Fail closed: if the key or the store cannot be verified, memory does not start | Directive D, D2-10 |
| R6 | Zero secret exposure: keys never in logs, audit records or exceptions (C-12) | Register C-12 |
| R7 | Backup and restore possible without storing a bare key | D2-06, U-8R.11 |
| R8 | Recovery after device loss or Windows reset is a stated Owner decision, not a silent default | D2-06 |
| R9 | Migration never silently converts or overwrites an existing database | Proposal |

---

## 3. Options

### 3.1 Encryption at rest

| Option | Dependencies & licence (verified) | Advantages | Disadvantages / risks | Operational needs |
|---|---|---|---|---|
| **E1. SQLCipher** (page-level AES-256 with per-page HMAC) | Native library via `SQLitePCLRaw.bundle_sqlcipher` (**Apache-2.0**, verified). SQLCipher itself is **BSD-3-Clause**, Copyright ZETETIC LLC (verified). Managed side: `Microsoft.Data.Sqlite.Core` replaces `Microsoft.Data.Sqlite`. Both free. | Mature. Documented `Password` connection-string path in Microsoft's own sample. Whole file encrypted, including WAL and temp data if configured. Open-source, no paid tier needed. | Changes the **process-wide** native SQLite (see 3.3). Must confirm FTS5 is compiled in and works. Must confirm the crypto provider and its licence inside the bundle. The Windows binary must be verified from the package itself, since nuget.org was unreachable from this sandbox. | Pin in `Directory.Packages.props`. Upgrade cadence tied to SQLCipher security releases. |
| **E2. SQLite3 Multiple Ciphers** (`sqlite3mc`) | **MIT** (verified, Copyright 2019–2026 Ulrich Telle). Native via `SQLitePCLRaw.bundle_e_sqlite3mc`, Apache-2.0. Free. | MIT licence. Multiple cipher schemes, including ChaCha20-Poly1305. Active maintenance. | Less widely deployed than SQLCipher in .NET stacks. Same process-wide native swap. Chosen cipher and parameters must be fixed and documented. | Same as E1. |
| **E3. Application-level field encryption** of document text, on stock SQLite | Built-in `System.Security.Cryptography.AesGcm`, free and in-box. | No native change. Keeps current SQLite build. | **FTS5 indexes plaintext tokens.** Encrypting only the text column leaves the index and its tokens readable to anyone with the file. Encrypting the index would destroy search. Fails R6-style expectations. **Not recommended.** | Key handling as in section 3.2. |
| **E4. Whole-file encryption wrapper** (decrypt to temp on open, re-encrypt on close) | Built-in AES-GCM. | Simple to explain. | Plaintext on disk while open. Crash or power loss leaves plaintext. Temp and WAL leakage. Fragile. **Rejected.** | — |
| **E5. OS-level encryption only** (BitLocker device encryption, or EFS) | Windows feature, free. | No app code. | Not enforceable or verifiable by AERON. BitLocker may be absent on Windows Home. EFS is per-user and does not protect the database from the same user. Accepted only as a **complementary** control, not as the decision. | Owner must document device requirements. |
| **E6. Keep memory ephemeral** (status quo) | None. | Zero confidentiality-at-rest risk. | No persistent memory. Phase 1 utility limited to the session. | None. |
| ~~SQLite Encryption Extension (SEE)~~ | Commercial licence. | — | **Excluded:** paid. | — |

**Recommendation for encryption: E1 (SQLCipher).** E2 is the fallback if the SQLCipher package, FTS5 or licence checks fail in the spike. E6 remains the default until the Owner approves persistence.

### 3.2 Key generation, storage and access

The database key is a **random 256-bit Data Encryption Key (DEK)** from `RandomNumberGenerator`. It is never derived from a machine name, username or other guessable input.

| Option | Dependencies | Advantages | Disadvantages / risks | Notes |
|---|---|---|---|---|
| **K1. DEK wrapped by DPAPI CurrentUser** | In-box Windows DPAPI. AERON already has `DpapiDataProtector` (`crypt32.dll`, `CRYPTPROTECT_UI_FORBIDDEN`, entropy label). | Existing reviewed code path. No prompt. Free. Blob only decryptable by the enrolled Windows account on that device. | **Any process running as the same user can unprotect it.** Lost on Windows reinstall, profile loss or new device. Not a boundary against same-user malware. | Use a **separate entropy label** (for example `AERON-MEMORY-DEK-V1`) so memory blobs cannot be swapped with vault blobs. |
| **K2. DEK wrapped by an Owner-held recovery secret** | Built-in AES-GCM for wrapping. Built-in `Rfc2898DeriveBytes.Pbkdf2` if a passphrase is chosen. | Portable. Restorable on a new device. Matches D2-06 B. | Passphrase quality is the weak point. A stolen backup can be attacked offline. Requires the Owner to store the secret safely. | Option K2a: 256-bit random **recovery code**, shown once, no KDF needed (recommended). Option K2b: passphrase with PBKDF2-HMAC-SHA256 and an iteration count set at implementation time. Argon2id would need a third-party MIT package, which is optional and not recommended for the first step. |
| **K3. TPM-sealed key with Windows Hello PIN** (NCrypt Platform Provider) | Windows platform APIs, free. Depends on D2-01 authenticator policy. | Hardware-bound. Stronger against offline theft. | Requires TPM hardware. Depends on D2-01, which remains conditional. Complex. Hardware-specific recovery. | Defer. Revisit with D2-01 and D2-05 option B. |
| **K4. Per-record keys** | — | Smaller blast radius. | Multiplies key management. Not needed at the expected scale. | Not recommended now. |

**Recommended key architecture (K1 + K2a):**

1. At first persistent enable, generate a random 256-bit DEK.
2. Wrap the DEK with DPAPI CurrentUser (`AERON-MEMORY-DEK-V1` entropy) for daily unattended start.
3. Wrap the same DEK with a 256-bit recovery code, using AES-256-GCM, stored in a versioned envelope with key id, nonce and tag.
4. Show the recovery code once, in the desktop UI, and require the user to confirm it has been stored offline. The recovery code is **not** an Owner login and does not change D2-01.
5. Store the DPAPI blob and the recovery envelope in the state directory under the existing ACL helper.
6. At start, unwrap the DEK, open the database with it, then drop the managed copy as far as the runtime allows. SQLCipher keeps its own derived key internally, so this is a limitation to document, not a guarantee.
7. Never log the DEK, the wrapped blobs or the recovery code. Use `IRedactionFilter` and a structural ban on logger access in the key service, as in the D2-10 register text (option A + B).

### 3.3 Process-wide native library (decision required)

Microsoft.Data.Sqlite loads one native SQLite per process. Today AERON uses the default `e_sqlite3` build. The foundation database (`SqlitePersistence`) is **plaintext** and is not covered by this proposal. Choosing E1 or E2 switches the native library for the whole process.

- An unkeyed SQLCipher or sqlite3mc database should open as ordinary SQLite. **This must be verified** by the existing `SqlitePersistence` and lifecycle tests, not assumed.
- The proposal does **not** encrypt the foundation database. That is a separate Owner decision (OD-4).

### 3.4 Application authentication and access control

- **Owner authentication (D2-01) is unchanged.** Memory encryption does not add an Owner login.
- **Memory key access** is limited to the memory service. It is never reachable from `SecurityKernel`, `ApprovalEngine`, `ActionDispatcher` or `DurableAuditLedger`. An architecture test should enforce this, extending the Phase 1 guard.
- **Residual risk:** K1 protects against theft of the file alone, but not against code already running as the same user. This must be stated in the Owner decision, not hidden.

---

## 4. Backup and restoration

| Item | Proposed rule |
|---|---|
| What is backed up | A **consistent snapshot** of `memory.db` taken with the SQLite online backup API (not a raw copy of a live WAL file), plus the recovery-wrapped DEK envelope. |
| What is never backed up | The DPAPI blob (non-portable, rejected in D2-06 C), the plaintext DEK, the recovery code, or any plaintext export. |
| Destination | Local backup folder first. Any cloud upload (for example Google Drive, U-8R.11) is a **separate Owner decision**. Encrypted contents do not remove the need to decide where they go. |
| Restore | Requires the recovery secret. Restore onto a clean profile, re-wrap the DEK with the new device's DPAPI, verify integrity, then mark memory `Running`. |
| Verification | Restore is accepted only after `PRAGMA integrity_check` and an FTS5 consistency check pass. |
| Interrupted backup or restore | The original store is untouched. The partial copy is discarded and reported as a failure. |

---

## 5. Key loss and recovery

| Scenario | Outcome under the recommended design | Owner accepts? |
|---|---|---|
| Normal restart, same user, same device | DPAPI unwraps DEK. Memory starts. | — |
| Windows reinstall or profile reset, recovery code kept | Restore from backup with recovery code. Memory restored. | Yes, by design. |
| Windows reinstall, **no** recovery code | **Unrecoverable.** Memory fails closed; the encrypted file is useless. | **Requires explicit Owner acceptance (OD-6).** |
| Recovery code lost, device intact | Memory keeps working. Backups made after the loss cannot be restored later. Recovery code must be re-issued through a rekey. | Owner must accept the rekey procedure. |
| DEK compromised | `PRAGMA rekey` to a new DEK, re-wrap both envelopes, rotate the recovery code, and invalidate old backups. | Procedure to be documented. |
| DPAPI blob corrupted | Fail closed. Do **not** create a new database over the existing file. Offer recovery path only. | — |

**Derived-data point for the Owner:** memory is built from documents the user supplies, and the source documents remain on the user's device. Memory can therefore be treated as a rebuildable index. That reduces the impact of key loss, but it is a policy decision and must be recorded (OD-6).

---

## 6. Database migration

- **Current state:** memory has no persistent database. The first persistent creation is a new database, so no migration is needed for memory.
- **Schema versioning:** use `PRAGMA user_version`. Refuse unknown or newer versions. Migrations run only after the key unwraps and the integrity check passes.
- **Plaintext to encrypted conversion** (only if ever required): `sqlcipher_export` into a new file, verify row counts and FTS integrity, then atomically rename. Never convert in place. The old plaintext file must not be treated as securely deleted, because SSD wear levelling, journals and OS caches can retain data. This must be stated to the user.
- **Mismatch handling:** opening an encrypted file without a key, or a plaintext file with a key, must fail closed with a stable error code. Neither case may convert or overwrite the file silently.
- **Foundation database:** out of scope for this proposal. Any plan to encrypt `SqlitePersistence` is a separate Owner decision (OD-4).

---

## 7. Security testing and failure handling

### 7.1 Tests (synthetic data only, in CI)

| Area | Test |
|---|---|
| Encryption at rest | Create a database with synthetic tokens. Scan `memory.db`, `-wal` and `-shm` bytes. Assert no token appears. |
| Wrong or missing key | Open without key, and with a wrong key. Assert SQLITE_NOTADB is mapped to a stable failure. |
| Key never logged | Inject a synthetic DEK and recovery code. Assert neither appears in any log file or exception text. |
| Temp leakage | Set `PRAGMA temp_store = MEMORY` (or verify temp encryption) and assert no plaintext in temp files during FTS sorting. |
| DPAPI failure | Simulate unprotect failure. Assert memory is `Faulted`, no fallback key is generated, and no database is created. |
| Blob tamper | Modify one byte of the DPAPI blob and of the recovery envelope. Assert GCM tag failure. |
| Recovery round trip | Backup, wipe profile fixture, restore with recovery code, verify search results match. |
| Backup consistency | Take a backup while a write is in progress. Assert the snapshot passes `integrity_check`. |
| Crash and power loss | Kill the process mid-write and mid-migration. Assert no partial state is accepted on restart. |
| Migration mismatch | Plaintext file opened as encrypted, and the reverse. Assert fail closed, no overwrite. |
| Architecture | No memory-key type reachable from `Aeron.Security` or `Aeron.Contracts`. Extends the Phase 1 guard. |
| Regression | Full existing suite (Security 96, Infrastructure, Core, Desktop, Architecture) must pass unchanged. Owner authentication tests unchanged. |
| Durability | Memory database uses `synchronous = FULL`, not `NORMAL`. Relevant because V-01 found that NORMAL can lose a committed consume on power loss. |

### 7.2 Failure handling

| Failure | Required behaviour |
|---|---|
| Key missing, DPAPI failure, recovery envelope unreadable | Memory `Faulted`. Lifecycle and kernel unaffected. Stable error code. Nothing created or overwritten. |
| Database corrupt or integrity check fails | Memory `Faulted`. Offer recovery from backup. Never auto-recreate. |
| Disk full | Transaction rolls back. Memory reports failure. Kernel unaffected. |
| SQLCipher native load failure | Memory `Faulted` at startup. Ephemeral mode still available only if the Owner allows it. |

---

## 8. Implementation plan (after Owner approval only)

| Step | Scope | Gate |
|---|---|---|
| S0 | Package spike in a **test-only** project: confirm SQLCipher bundle, FTS5 availability, raw-key behaviour, unkeyed compatibility with existing SQLite tests, Windows binary licence. Record evidence. | Owner approves OD-2 and OD-3. No production wiring. |
| S1 | Key service: DEK generation, DPAPI wrap with memory entropy label, recovery envelope, unit tests. | CI green on Windows. |
| S2 | Encrypted store behind a new `MemoryStorageMode.Persistent`, disabled unless the Owner records approval. | Separate Owner approval. |
| S3 | Backup and restore, rekey, migration checks, failure tests. | Owner approves OD-5 and OD-6. |
| S4 | Security regression and architecture guard. | CI green. Evidence recorded. |

Each step ends with a CI run on the Windows runner. No step begins until the previous one is verified.

---

## 9. Exact Owner decisions required

| ID | Decision | Options | Recommendation |
|---|---|---|---|
| **OD-1** | Register treatment of this question | (a) Amend D2-10 scope to include memory at rest. (b) Open a new entry (for example D2-11) and leave D2-10 as written. | **(b)**, so the existing D2-10 text is not changed by implication. |
| **OD-2** | Encryption engine | E1 SQLCipher · E2 SQLite3 Multiple Ciphers · E6 defer | **E1**, with E2 as fallback if the spike fails. |
| **OD-3** | Process-wide native SQLite switch | Accept switch for the whole process (after S0 proves unkeyed compatibility) · defer | Accept only after S0 evidence. |
| **OD-4** | Foundation database (`SqlitePersistence`) | Leave plaintext (documented) · encrypt under a separate decision | Leave plaintext for now; record as a known gap. |
| **OD-5** | Device key protection | K1 DPAPI CurrentUser · K3 TPM with PIN (later, depends on D2-01) | **K1** now. |
| **OD-6** | Recovery and data-loss policy | K2a 256-bit recovery code, shown once · K2b passphrase · no recovery (accept total loss) · and whether memory is treated as a rebuildable index | **K2a**, and record that memory is rebuildable from source documents. |
| **OD-7** | Backup scope and destination | Encrypted snapshot plus recovery envelope, local only · same plus cloud upload (separate decision) · exclude memory from backups | **Encrypted snapshot plus recovery envelope, local first.** Cloud upload separately. |
| **OD-8** | Persistence enablement | Remain `Disabled` until S2 approval · approve after S0 evidence | **Remain `Disabled`** until S2 is separately approved. |

Until these are recorded by the Owner, D2-10 stays **UNRESOLVED** and production persistence stays **disabled**.

---

## 10. Limitations of this proposal

- **Static research only.** No package was restored or built. nuget.org is not reachable from this sandbox. The SQLCipher and SQLitePCLRaw Windows binaries, and their transitive crypto-library licences, must be verified from the actual packages in step S0.
- **FTS5 under SQLCipher** is assumed to be available. It is not verified and is a spike test.
- **PBKDF2 iteration count** is not fixed here. It must be set at implementation time against current guidance.
- **No threat-model sign-off.** Same-user malware is a stated residual risk, not a solved one.

---

## 11. Sources consulted

- SQLCipher licence, BSD-3-Clause, ZETETIC LLC: https://github.com/sqlcipher/sqlcipher/blob/master/LICENSE.md
- SQLitePCL.raw licence, Apache-2.0: https://github.com/ericsink/SQLitePCL.raw/blob/main/LICENSE.TXT
- SQLite3 Multiple Ciphers licence, MIT: https://github.com/utelle/SQLite3MultipleCiphers/blob/main/LICENSE
- Microsoft .NET docs, SQLite encryption sample using `Password` with `SQLitePCLRaw.bundle_sqlcipher`: https://github.com/dotnet/docs/blob/main/samples/snippets/standard/data/sqlite/EncryptionSample/Program.cs
- Brice Lambson, "More SQLite Encryption in .NET" (SQLite3MC and SQLCipher connection-string options): https://www.bricelam.net/2023/11/10/more-sqlite-encryption.html
- `System.Security.Cryptography.AesGcm`, Microsoft Learn: https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm
- AERON internal: `docs/specifications/M2/M2-DECISION-REGISTER.md` (D2-05, D2-06, D2-10); `src/Aeron.Security/WindowsCredentialVault.cs`; `src/Aeron.Infrastructure/DpapiDataProtector.cs`; `src/Aeron.Infrastructure/SqlitePersistence.cs`; `docs/foundation/V-01-ARCHITECTURE-BLOCKER-REPORT.md` (durability finding).

---

*PROPOSED. Not approved. Owner decisions OD-1 to OD-8 are open.*
