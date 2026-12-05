# D2-10 Candidate Comparison and Maintenance Proposal (S0.2)

**Status: PROPOSED. Not approved. D2-10 UNRESOLVED. OD-3 UNRESOLVED.**

This document compares the two self-built candidates, SQLite3MC and SQLCipher, and proposes a maintenance model for whichever Owner might later choose. It is based on CI evidence from the S0 and S0.2 spike runs (see `D2-10-SPIKE-REPORT.md`, §8). It does not declare either candidate production-ready, and it does not choose one.

Neither candidate is Zetetic-supported or SQLite-Consortium-supported in this build. Both are free self-builds from source. Both are community builds from the Owner's point of view. Commercial SQLCipher, SEE and SourceGear builds are excluded under the ₹0 constraint unless the Owner approves a paid option.

Owner direction (Directive E): SQLite3MC is the primary candidate for further testing, and SQLCipher is the comparison candidate. That is a direction for testing only, not an approval.

## 1. Comparison

Evidence column: **CI** means observed in a spike run. **Doc** means upstream documentation or source, not verified by this spike.

| Criterion | SQLite3MC v2.7.1 | SQLCipher v4.20.0 | Evidence |
|---|---|---|---|
| Cryptographic architecture | Built-in codec. Default cipher ChaCha20. Other ciphers available (AES, AEGIS, ASCON, RC4). SQLCipher-compatible codec mode. | Page-level encryption using a crypto provider. The Windows build uses OpenSSL (the default provider). No Windows CNG provider in this source tree. | CI: S-02b shows `cipher=chacha20` for SQLite3MC and `cipher_version=4.20.0` for SQLCipher. Doc: SQLCipher source has `crypto_openssl.c`, `crypto_cc.c` and `crypto_libtomcrypt.c`. |
| Build complexity | CMake. Crypto is built in. Clean rebuild in a fixed path is reproducible in CI. | `Makefile.msc` needs explicit `/LIBPATH` and `libcrypto`. Needs OpenSSL built from source first (3.5.9, pinned). Two-stage build. | CI: both builds succeed in `windows-latest`, after fixes in S0.2 (`d640c00`, `80061e0`). |
| Dependency footprint | None beyond SQLite3MC source. | OpenSSL 3.5.9 (Apache-2.0) is an additional native dependency and must be built and pinned. | Source trees and pins in `spikes/d2-10-sqlcipher/pins.json`. |
| Licence | MIT (Ulrich Telle, 2019–2026). | BSD-style (Zetetic LLC, 2025). Attribution required. | Licence files in both source trees. No GPL text found in either tree. OpenSSL Apache-2.0 for the SQLCipher build. |
| .NET integration licence | SQLitePCL.raw (Apache-2.0), `Microsoft.Data.Sqlite.Core` (MIT). Same for both candidates. | Same. | NuGet records from S0. |
| Windows compatibility | Windows x64 CI passes all tests. | Windows x64 CI passes all tests except S-09a, S-09f, R-01, R-07 (§2). | CI runs listed in §8 of the report. |
| FTS5 | Available. MATCH works. | Available. MATCH works. | CI: S-03 and B-03 PASS on both. |
| Key initialisation | `PRAGMA key` through the guarded wrapper. `Password=` keyword unsupported (S-05c fails on both). | Same. | CI: W-01 to W-09, S-05c FAIL on both. |
| Wrong-key handling | SQLITE_NOTADB (26). No key in exception (W-02). | Same. Also writes codec diagnostics to native stderr (`hmac check failed`). | CI: S-06, W-02, W-07. Native stderr leak: S0 finding 2 (not captured by any test for either candidate; SQLCipher's diagnostic was observed in CI logs). |
| Temp-file confidentiality | Temp files encrypted in the scanned surfaces (S-09a, S-09f pass). | Sorter spill files contain plaintext (S-09a, S-09f FAIL in 5 of 5 runs). | CI (§8.3). |
| Wrong-key write behaviour | No write observed on dispose (R-07). Reason for the difference from SQLCipher not established. | Connection dispose checkpoints the WAL and rewrites the DB, even with the correct key (R-08). Wrong key itself does not write. | CI (§8.4). |
| Backup and recovery | Backup, restore, integrity and FTS5 pass (B-01 to B-04, R-03 to R-05). | Same, with the same caveat on dispose (R-03 to R-05 pass). | CI. |
| Power-loss testing | Process-kill tests only. Real power loss not tested. | Same. | CI, §8.4. Doc: synchronous=NORMAL in WAL may lose committed transactions on power loss; synchronous=FULL is used in the spike. |
| Reproducibility | Bit-for-bit identical in every CI run that tested it, at a fixed work path. | Same, at a fixed work path. Differed in one run when the work path changed. | CI, §8.5. |
| Maintenance | Copyright holder in the licence: Ulrich Telle. Maintainer structure and release cadence not verified. | Upstream maintainer: Zetetic LLC. Release cadence not verified. Commercial product line exists, and community tag is not a support commitment. | Doc only. Not verified in this spike. |
| Production readiness | **Not declared.** | **Not declared.** | This document. |

## 2. Test outcomes at a glance

| Candidate | Passing | Failing | Partial | Failing tests |
|---|---|---|---|---|
| SQLite3MC | 44 | 1 | 1 | S-05c (unsupported `Password=` keyword) |
| SQLCipher | 40 | 5 | 1 | S-05c (same); S-09a and S-09f (temp-file plaintext); R-01 and R-07 (write on dispose, see §8.4 of the report) |

Inconclusive: none for either candidate.

Failures are not relaxed. Each is recorded in `D2-10-SPIKE-REPORT.md` §8.

## 3. Security and licensing concerns that remain

Both candidates:

1. **Native diagnostics.** Codec diagnostics go to native stderr, which the managed redacting logger does not capture. Production logging must route or suppress native stderr.
2. **Real power loss not tested.** Only process-kill crashes were tested.
3. **Key management not designed.** No derivation, storage or DPAPI wrapping exists. Keys in the spike are random and not stored.
4. **Supply chain.** Toolchain pins are runner-default (not locked). Tag signatures not verified. No attestation, SBOM or signing.
5. **Single-machine reproducibility.** Independent reproduction on another machine was not done.
6. **Backup temp during backup.** Not observed.
7. **Unsupported `Password=` keyword.** Does not work with this native build. Any production design must use an explicit `PRAGMA key` path.

SQLCipher only:

8. **Plaintext in sorter spill files** (S-09a, S-09f). Not mitigated by `temp_store=MEMORY` alone. The spike did not test whether a different SQLCipher build flag or `SQLITE_TEMP_STORE` setting removes it. That is a further test, not a claim.
9. **Checkpoint on dispose** (R-07, R-08). Writes the database file on close, even with the correct key. Whether this is acceptable needs an Owner decision.
10. **OpenSSL build dependency.** A second native library to pin, build and monitor.

SQLite3MC only:

11. **Difference on dispose not explained.** Must be investigated before relying on the R-07 result.
12. **Continuity risk.** The project's maintainer structure is not verified. Treat as a single-point risk until confirmed.

## 4. Preconditions before any approval (Owner)

These are not approved and are not requirements already accepted:

- Owner selects a candidate for further work (OD-2), or decides neither proceeds.
- Owner accepts or rejects the SQLCipher checkpoint-on-close write (§3.9) and the SQLCipher temp-file result (§3.8).
- Owner names a maintenance model (§5 below) and accepts or rejects OD-3.
- Power-loss test on a real or VM target, not process kill.
- Key management design (separate decision, D2-11 — register entry open and `UNRESOLVED` since 2026-12-05), not started.
- Native diagnostic routing decided.

## 5. Maintenance proposal (PROPOSED, not approved)

**OD-3 is unresolved.** The roles below are proposals. No person or organisation has been named or has agreed. Each `[Owner to name]` is a blank that the Owner must fill, not an approval.

| Role | Proposal |
|---|---|
| Responsible maintainer | `[Owner to name]`. Accountable for the pinned build, the pin set, and the emergency response. |
| Backup maintainer | `[Owner to name]`. Must be able to run the rebuild and retest pipeline without the responsible maintainer. |
| Advisory monitoring | Watch the upstream security advisories and release feeds for the chosen candidate and for OpenSSL (for SQLCipher), and for SQLite itself. Cadence and tooling to be agreed. Not established in this spike. |
| Patch process | Assess each advisory within an Owner-defined window. Record the assessment in the decision register only with Owner approval. |
| Version-pinning policy | Pin the upstream tag and the commit SHA. Pin the toolchain and build date. No floating versions. Every pin change is a reviewed commit. |
| Rebuild requirement | Rebuild from a clean environment after any pin change. Confirm bit-for-bit identity with the previous build at the same work path, or record the reason for any difference. |
| Retest requirement | Run the full spike suite (S-, W-, R-, B- and D-tests) on Windows CI. Any new FAIL blocks the change. No test is relaxed to pass. |
| Emergency update procedure | Defined in outline: (1) advisory triage by the responsible maintainer; (2) rebuild with the patched upstream tag; (3) full retest on CI; (4) Owner notification; (5) Owner approval for production use. The response time is an Owner decision. |
| Evidence retention | Keep the CI run IDs, DLL SHA-256 values and the reproducibility comparison for each pin change. |
| Licence review | Re-check the licence files (SQLCipher BSD-style, SQLite3MC MIT, OpenSSL Apache-2.0, SQLitePCL.raw Apache-2.0) on each pin change. |

Not covered by this proposal: Zetetic or SQLite commercial support, SLA, FIPS 140 validation, and any paid option. All excluded by ₹0 unless the Owner approves otherwise.

## 6. What this document does not decide

- It does not choose a candidate for production.
- It does not approve D2-10, D2-11, or OD-2 or OD-3.
- It does not change the decision register.
- It does not enable persistent memory or encryption in AERON Desktop.
- It does not merge PR #8.

*PROPOSED. Owner review required. D2-10 UNRESOLVED. OD-3 UNRESOLVED.*
