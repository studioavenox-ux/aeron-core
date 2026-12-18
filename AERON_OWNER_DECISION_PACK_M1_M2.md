# AERON Owner Decision Pack — M1 and M2 Acceptance Blockers

> **Status: `PROPOSED OWNER DECISION PACK — NO OWNER DECISION IS APPROVED BY THIS DOCUMENT`.**
>
> **Prepared:** 2026-12-07 (UTC).
>
> **Session branch:** `arena/38741e26-aeron-core`.
>
> **Parent HEAD when preparation began:** `fb265420e37209070b5fd5d4518734ffa07c68d9`.
>
> **Verified `main` / `origin/main`:** `70da0e4a4db8683871dc1696f5e79c628c6425c5`.
>
> This document prepares decisions for the Project Owner. It does not select an option, grant implementation authority, authenticate an Owner, enable a vault, enable persistent memory, change repository settings, close or merge a PR, archive a branch, create a tag or release, or modify OmniRoute. Recommendations reproduced from source records remain recommendations.

## 1. Executive summary

AERON has a green current-main Windows automation baseline and a substantial M1 foundation, but **M1 is not freshly re-verified on the current artifact and M2 is not Owner-accepted**. The immediate blockers are decisions, physical evidence, and governance actions—not a lack of code alone.

### 1.1 Verified open decisions

The authoritative `docs/specifications/M2/M2-DECISION-REGISTER.md` contains **12 open entries**:

- `D2-01-T1` and `D2-01-T2`;
- `D2-02` through `D2-11`.

`D2-01` itself remains **`RESOLVED (CONDITIONAL)`** as policy text. That conditional approval does **not** authorize `MakeCredential`, `GetAssertion`, production Owner MFA, or resolution of its sub-decisions. Production still uses `UnapprovedOwnerFactorPolicy`, so no production Owner session can be minted.

### 1.2 Critical M2 blockers

1. **Owner authentication is unavailable.** `D2-01-T1`, `D2-01-T2`, `D2-02`, all conditional `D2-01` gates, and separate explicit authorization for new MFA work remain open.
2. **The credential vault is not composed in production.** The implemented `WindowsCredentialVault` refuses storage without an approved policy, and `SecurityComposition` does not instantiate the vault or `UnapprovedVaultEncryptionPolicy`. The file `vault/operation-binding.key` is an approval operation-binding key, not a vault data key.
3. **Audit rollback resistance is not established.** The current checkpoint is `WeakSameUser`; a process running as the Owner can rewrite both ledger and anchor.
4. **Approval trust is not production-complete.** The approver marker registry is in-process only, no production code registers a marker, and persisted `Approved → Consumed` behavior after a fresh agent authentication is not yet proven.
5. **Agents are not OS-isolated from the Owner.** They share the Owner's Windows identity. In-process authorization is not a Windows security boundary.
6. **Consequential production dispatch does not exist.** `G1`–`G4` and `L2` mutation paths deny with `rule.no_m2_dispatch_path`; M2 policy/primitives must not be described as end-to-end product enforcement.
7. **Memory persistence remains disabled.** Only `Disabled` and `EphemeralInMemory` exist. `D2-11`, `OD-1`–`OD-8`, memory secrecy remediation, key custody, recovery, and backup/restore remain unresolved.
8. **SQLCipher is not production-approved.** The latest non-production spike records SQLite3MC **49/49** and SQLCipher **44/49**. SQLCipher still fails `R-01`, `R-07`, `W-10`, `S-09a`, and `S-09f`. Green main CI does not establish experimental encryption safety.

### 1.3 M1 and governance blockers

- Historical Owner/APEX evidence exists for M1, including the M1-only acceptance of an approximately **280 MB** working set against the original **≤120 MB** target. It is not fresh evidence for the current seven-screen application.
- Fresh physical T9 verification, raw-evidence retention, executable SHA-256 provenance, and M1 release/tag treatment remain open.
- The repository is **public** although `D-M1-04` records a private-repository policy.
- `main` is **unprotected**, there are **zero rulesets**, and there are **zero PR review objects** across PRs #1–#14. The live collaborator list contains one administrator.
- PR #1 remains open and conflicting; its head tree is byte-identical to merged PR #2's head tree.
- There are **17 remote heads**. The 15 heads other than `main` and PR #1's head are ancestors of `main`; none has been archived by this work.
- The legacy `spikes/d2-10-sqlcipher/**` path remains in one spike workflow's path filter even though the executed canonical harness is `prototypes/d2-10-sqlite3mc/**`.
- No tags or releases exist.

### 1.4 Owner action sequence

The Owner is asked to:

1. Decide repository privacy, `main` protection/review policy, PR #1, remote-branch hygiene, legacy-spike disposition, and the R0-3 residual.
2. Authorize and perform or delegate fresh T9 on the current artifact; decide raw-evidence retention, SHA-256 provenance, and M1 release/tag treatment.
3. Resolve `D2-01-T1`, `D2-01-T2`, and `D2-02` before any Owner MFA implementation.
4. Resolve the vault, audit, approval, isolation, emergency-stop, secrecy, and memory decisions in dependency order.
5. Record each decision using the template in §10, including a separate statement about implementation authorization.
6. Require current-SHA CI, physical security-surface evidence, and formal Owner acceptance before declaring M2 complete.

## 2. Evidence baseline and limitations

### 2.1 Live state rechecked for this pack

| Evidence item | Verified state | Evidence class / limitation |
|---|---|---|
| Session Git state | Branch `arena/38741e26-aeron-core`; parent HEAD `fb265420e37209070b5fd5d4518734ffa07c68d9`; clean before this file was added | Local Git inspection |
| `main` | `70da0e4a4db8683871dc1696f5e79c628c6425c5` | Local remote-tracking ref and live GitHub run metadata |
| Current-main Windows CI | Run [`47677835402`](https://github.com/studioavenox-ux/aeron-core/actions/runs/47677835402), `success`, head `70da0e4` | GitHub Actions API; not physical verification |
| Test results | **289/289** total: infrastructure 93/93, security 96/96, core 13/13, architecture 9/9, desktop 78/78 | CI annotations |
| Other current CI gates | 22/22 substantive workflow steps; 35/35 clean automated renders; T9 script self-tests 20/20; `win-x64` executable file-verified | CI/API evidence; no human visual inspection |
| Code coverage | No code-coverage collector or coverage percentage is produced; the workflow's “coverage” step summarizes TRX counts | Workflow inspection |
| Main desktop artifact | `aeron-desktop-win-x64`, artifact ID `15999009553`, 1,688,235 bytes, API digest `sha256:dfc97823d168c97ab93ef7520cce63dcb8a1a18c8309954eda9de38ee2fd4687`, unexpired at recheck, expires `2026-12-20T17:15:30Z` | API-reported artifact archive digest; **not** the executable's SHA-256 |
| Latest D2 spike | Run [`47676883447`](https://github.com/studioavenox-ux/aeron-core/actions/runs/47676883447), head `421cbf98a9282f10cdd9fc16633d82db2837dd88`, overall `failure`; SQLite3MC job `success`, SQLCipher job `failure` | Non-production spike only |
| D2 spike artifacts | SQLite3MC artifact ID `15999216319`, digest `sha256:487cf0b3a031063d64127f0ae4896e315f1ad1f0fbb0ff5bd3ef75ae66164c37`; SQLCipher artifact ID `16000140994`, digest `sha256:64e2425f10703c2ba3a3d6af6acc4a363d3de8387fee635f5c45390e6986f9fe`; both expire `2026-12-20` | API-reported archive digests; not downloaded or physically inspected |
| Repository visibility | `isPrivate: false` | `gh repo view` |
| `main` protection | Branch record `protected: false`; rulesets `0` | Branch record and rulesets API. The dedicated protection endpoint returned HTTP 403 for this integration, so no deeper protection configuration is claimed |
| Reviews | Zero review objects on each of PRs #1–#14 | Per-PR GitHub API queries |
| Collaborators | One collaborator: `studioavenox-ux`, `admin` | GitHub API |
| PR #1 | `OPEN`, `CONFLICTING` / `DIRTY`, head `ffcabbb2c5dc9beb675211b02412b17fa7f8c973`; tree `5ebe61541b4269d5ef4004d66284b821dd2c39a3` | GitHub API and local Git tree comparison |
| PR #2 comparison | PR #2 head tree is also `5ebe61541b4269d5ef4004d66284b821dd2c39a3` | Local Git tree comparison |
| Remote branches | 17 remote heads; 15 other than `main` and PR #1's head are ancestors of `main` | `git ls-remote` plus ancestry checks |
| Tags/releases | Zero remote tags; zero releases | Git and GitHub API |
| R0-3 scoped residual | Exactly one memory/spike/S0.3 path differs between `main` and `arena/r0-integration`: `src/Aeron.Infrastructure/Memory/MemoryService.cs`; `main` has a three-line `Options` accessor absent on the R0 branch | Scoped `git diff`; unrelated later UI changes are outside R0-3's stated path scope |
| Local execution | No local `dotnet` or `pwsh`; no compiled test was run locally for this pack | Environment inspection |

### 2.2 Source and evidence boundaries

- The **authoritative open-decision list** is `docs/specifications/M2/M2-DECISION-REGISTER.md`. This pack does not amend it.
- The starting audit is `AERON_MISSION_10_COMPLETION_AUDIT_AND_MASTER_EXECUTION_PLAN.md` at `fb26542`. Where older source documents conflict with current code or live state, this pack states the conflict rather than silently rewriting history.
- The register contains the available approved summary of **D2-01 Revision 3.10**. No separate Revision 3.10 document was found in the repository. Original historical H1–H4 bytes, versions, and hashes were not independently inspected by Arena.
- `docs/governance/U-08R-REPLACEMENT.md` and `docs/milestones/M2-BUILD-PROGRESS.md` record Owner confirmation of the recovered U-8R implementation baseline and M2 BUILD authorization. That is **implementation authority for the recorded build**, not M2 acceptance and not resolution of any open D2 entry.
- No CI artifact was downloaded, extracted, executed, or visually inspected for this pack. No current physical APEX/T9 result is claimed.
- Historical M1 APEX rows remain valid historical evidence for their original scope. They are not extended to M2, the current UI, or the current artifact.
- Older D2-10 spike sections preserve earlier failures and later corrections chronologically. The latest evidence reports `S-05c` passing for both candidates; earlier `Password=` failures remain historical, not current results.

### 2.3 Important reconciliations used throughout this pack

| Earlier wording or implication | Current reconciliation |
|---|---|
| D2-05 says production composition wires `UnapprovedVaultEncryptionPolicy` | It does not. `SecurityComposition` constructs no vault and no vault policy. The vault status is a hardcoded unavailable projection |
| D2-06 calls `vault/operation-binding.key` the vault key | It is the HMAC operation-binding key for approvals. No production credential-vault data key exists because the vault is not composed |
| D2-01 is described in UI/comments as wholly unresolved | The policy is conditionally approved; T1, T2, D2-02, all conditional gates, and separate MFA implementation authorization remain open |
| Memory comments cite D2-10 as the at-rest blocker | Current register scope is D2-10 for secret-shaped state/diagnostics and D2-11 for memory/document at-rest encryption |
| D2-11 recommendation lists four SQLCipher failures | Latest evidence has five: `R-01`, `R-07`, `W-10`, `S-09a`, `S-09f` |
| M2 acceptance gate 9 uses M1 APEX results | M1 APEX results are historical M1 evidence, not M2/current-runtime proof |
| “Security kernel operational” can be read as full M2 completion | It means the constructed kernel's startup/ledger checks passed. Owner MFA, vault composition, production approver registration, OS isolation, and consequential dispatch remain unavailable or partial |

## 3. Complete D2 decision matrix

**No option in the “register recommendation” column is approved unless the authoritative register already says so.** `D2-01` is the only conditionally resolved parent policy; the 12 rows below it remain open.

| ID | Verified status | What it controls | Source-supported choices | Register recommendation / standing | Current fail-closed or partial behavior | Work blocked |
|---|---|---|---|---|---|---|
| **D2-01** | `RESOLVED (CONDITIONAL)` | Owner MFA factor, enrollment, and ceremony policy | A Windows Hello/TPM-bound platform authenticator was conditionally approved; historical B TOTP, C FIDO2 key, and D no MFA are not current fallbacks | Approved policy only; T1/T2, D2-02, all gates, and separate implementation authorization remain mandatory | `UnapprovedOwnerFactorPolicy`; no Owner session; no `MakeCredential` or `GetAssertion` | Production Owner authentication and every Owner-only control |
| **D2-01-T1** | `OPEN / UNRESOLVED` | TPM attestation trust anchor, Gate 2 | A AERON-governed pinned vendor roots; B strict `LocalMachine` root constraints; C signed FIDO MDS snapshots | No selection | Gate 2 cannot be satisfied | Owner MFA implementation and attestation acceptance |
| **D2-01-T2** | `OPEN / UNRESOLVED` | Cleanup applicability for plugin-managed platform credentials | A AAGUID-as-proof **excluded by Owner direction 2026-11-26**; B no plugin authenticator installed, deferred unless independently proven; C empirical post-creation determination with exact-ID cleanup, available but unselected; D defer creation until supported cleanup behavior is established | D recommended, not resolved | Read-only capability preflight only; no credential creation; no AAGUID proof; no alternate deletion | `MakeCredential`, `GetAssertion` probing, and Owner MFA implementation |
| **D2-02** | `UNRESOLVED` | Owner recovery after factor loss, Windows reinstall, or new device | A printed single-use recovery codes; B second Windows recovery Owner; C destructive manual reset | A | No reset path; manual state deletion would destroy audit evidence | Usable and recoverable Owner authentication |
| **D2-03** | `UNRESOLVED` | Device identity, admission, per-device trust, remote revocation | A single-device machine-bound trust; B TPM per-device key plus local Owner-approved device list; C remote revocation service | B for M2, with remote revocation explicitly deferred and recorded as partial U-8R.9 satisfaction | Single-machine SID assumption; no device list or revocation channel | Multi-device trust and remote-revocation claims |
| **D2-04** | `UNRESOLVED` | Windows isolation between Owner and agents | A separate standard Windows account; B AppContainer/restricted-token host; C in-process logical isolation only | B, with A as fallback | Agents share the Owner's Windows identity; logical controls only | OS-isolation claims and safe agent-host boundary |
| **D2-05** | `UNRESOLVED` | Vault envelope encryption and algorithm policy | A implemented AES-256-GCM/DPAPI-CurrentUser scheme; B TPM-bound KDF/PIN; C per-secret keys | A | Vault implementation refuses storage; no vault is composed | Production credential storage and vault acceptance |
| **D2-06** | `UNRESOLVED` | Vault key recovery and backup scope | A exclude vault material; B Owner-passphrase-wrapped data key; C include DPAPI blobs as-is, listed for rejection | B, with A as fallback | No vault data key, backup, or restore path in production | Restorable complete-backup design and vault recovery |
| **D2-07** | `UNRESOLVED` | Independently protected audit checkpoint | A TPM-sealed monotonic NV counter; B separate checkpoint-owning Windows account/helper; C remote append-only anchor; D Windows event log | A | `WeakSameUser` file anchor; no rollback-resistance claim | Audit rollback/truncation-resistance acceptance |
| **D2-08** | `UNRESOLVED` | Approval role separation and cross-process exclusion | A in-process marker relying on D2-04; B authenticated local IPC/per-session token; C authenticator-signed approvals | C | In-process marker only; no production marker registration; store serialization is in-process only | Production approval trust and cross-process exclusion |
| **D2-09** | `UNRESOLVED` | Emergency-stop reach and irreversibility statement | A logical latch only; B terminate agent host after D2-04; C firewall/network suppression | A for M2, B later; C rejected unless Owner requests | Latch + agent-session revocation + epoch bump; desktop action refuses without Owner session; no process/network containment | Comprehensive emergency-protection claims |
| **D2-10** | `UNRESOLVED` | Secret-shaped material in state files and diagnostics | A structural no-logger vault boundary; B SHA-256 fingerprint diagnostics; C DPAPI-prefix redaction, weak | A+B | A implemented; B not exercised; opaque bytes are not reliably pattern-redacted | Approved diagnostic/secrecy policy and persistence readiness |
| **D2-11** | `UNRESOLVED` | Memory/document at-rest encryption and persistence enablement | A defer/keep ephemeral; B self-built native engine with named owner; C vetted managed provider/native engine; D plaintext with explicitly accepted gap | A now; B conditional on a named build owner | `MemoryStorageMode.Disabled`; no file-backed mode; real data forbidden | Persistent memory, M5, memory backup/restore, and the “all D2 decisions resolved” M2 gate |

## 4. Cross-cutting architecture and security requirements

These requirements are already recorded and are not new options created by this pack.

- **C-01–C-12 remain binding:** ₹0 budget; native .NET 10 LTS/WPF `win-x64`; remote-only inference; no local model weights/runtimes; OmniRoute untouched; no paid or local fallback; AERON-owned engines; no mandatory third-party agent framework; no skill scripts; ultimate Owner authority; explicit approval for consequential actions; zero secret exposure in configs, logs, prompts, or memory.
- **G1–G4 and L0–L3 remain distinct:** G1 is approved ₹0 remote inference under guards; G2 restricted disclosure requires exact source/destination approval and hard-blocks secrets; G3 external communications and G4 external account changes require per-action parameter-hashed approval; L2 consequential local actions require approval; L3 actions are hard-denied.
- **Owner authority is non-delegable.** Core and agents are bounded delegates. Owner pause, cancel, revoke, reconfigure, and emergency stop preempt subsystems. Unknown or unresolved authority state denies.
- **Approval must be exact, expiring, single-use, and revalidated immediately before execution.** No side effect precedes explicit approval. Redacted display must not collapse materially different operations; the protected binding is separate from display/audit text.
- **Audit must be append-only, redacted, startup-verified, and fail closed.** A hash chain alone does not prove resistance to whole-chain replacement or rollback; an independently protected checkpoint or equivalent is required for that claim.
- **Vault and memory are different decisions.** DPAPI/Credential Manager do not implement MFA. D2-05/D2-06 govern the credential vault; D2-10 governs secret-shaped state/diagnostics; D2-11 governs memory/document at-rest encryption.
- **Backup does not authorize disclosure.** Google Drive is the recorded U-8R destination, but unrestricted upload, paid storage, raw-secret backup, and OmniRoute changes are not authorized. G2/G4, privacy, retention, integrity, and restore requirements still apply.
- **No reversal guarantee:** emergency stop can prevent later starts and invalidate permits. It cannot promise rollback of an external effect that already started; uncertain outcomes must be recorded and reconciled.
- **Current M2 dispatch scope is limited:** there is no production G1–G4/L2 mutation path. Policy and approval primitives are not evidence that those product capabilities exist.

## 5. Individual Owner decision briefs

Each brief separates existing requirements from the evidence that would be needed after the Owner selects an option. “Evidence required” means proof to collect after authorization; it is not a claim that the proof already exists.

### 5.1 D2-01-T1 — TPM attestation trust anchors

**Status:** `OPEN / UNRESOLVED`. This is Gate 2 of the conditionally approved D2-01 policy.

**What the decision controls.** Which trust roots or metadata authority AERON accepts when validating the TPM attestation chain for a Windows Hello platform credential.

**Why it is unresolved.** The register records three viable approaches but no selection or implicit default. `LocalMachine\Root` is expressly noted not to be a dedicated TPM attestation root store. Without a selected trust anchor, Gate 2 cannot pass even if the other attestation checks are implemented correctly.

**Architecture and security requirements already fixed by D2-01.**

- Native Windows WebAuthn API, `webauthn.h`, `WEBAUTHN_API_VERSION_9` floor; cryptographic assertions only.
- `DIRECT` attestation and `UV REQUIRED` for enrollment and authentication.
- `fmt = "tpm"` mandatory; `none` and non-TPM formats refused.
- Full `certInfo` validation, including `TPM_GENERATED_VALUE`, `TPM_ST_ATTEST_CERTIFY`, `extraData` under the `attStmt.alg` hash, and `attested.name`.
- `pubArea` must match the COSE `credentialPublicKey`.
- AIK certificate must use `2.23.133.8.3` with `CA = FALSE`.
- `attStmt.alg` allowlist: `RS256`, `PS256`, `ES256`.
- Approved hardware AAGUIDs only: `08987058-cadc-4b81-b6e1-30de50dcbe96` and `9ddd1817-af5a-4672-a2b9-3e3dd95000a9`. AAGUID is a selector, never proof of TPM backing.
- Full `TPMA_OBJECT` / `TPMT_PUBLIC` checks remain mandatory: `fixedTPM`, `fixedParent`, and `sensitiveDataOrigin` set; `sign` set; `restricted`, `decrypt`, and `x509sign` clear; `encryptedDuplication` clear when `fixedTPM` is set; reserved-bit mask `0xFFF0F009` must be zero; firmware/SVN bits parsed and consistency-checked without invented prohibitions.
- Type-specific RSA/ECC parameter checks and the recorded `TPM_ALG_NULL` handling remain required. Final credential-key algorithm policy is deferred to implementation design.

**Source-supported choices.**

| Choice | Supported meaning | Main implications |
|---|---|---|
| **A** | AERON ships and governs a pinned set of TPM vendor root certificates | Gives AERON explicit trust policy and update control, but AERON owns pin review, expiry/rotation, attribution, and failure handling |
| **B** | Use `LocalMachine` certificate stores with strict root constraints | Uses OS-managed storage, but the store is broader than a dedicated TPM attestation trust store and administrator changes can affect trust |
| **C** | Use signed FIDO Metadata Service snapshots | Uses signed metadata provenance, but AERON must govern snapshot acquisition, signature verification, accepted metadata scope, and update/replay policy |

**Security, privacy, reliability, and maintenance implications.**

- **Security:** the trust anchor determines whether a well-formed but untrusted attestation can be accepted. AAGUID matching alone is insufficient.
- **Privacy:** attestation metadata and diagnostics must remain redacted; no credential secrets or unnecessary device identifiers belong in logs or audit records.
- **Reliability:** root expiry, missing metadata, unavailable stores, or unsupported TPM certificate profiles must fail closed with a stable redacted reason, not fall back to another factor.
- **Maintenance:** A and C require an explicit update owner and review process. B shifts some maintenance to Windows/OS administrators but broadens the trust-management surface.

**Dependencies.** D2-01 conditional gates; TPM/AIK certificate-chain validation; D2-01-T2 before any credential-creation probe; D2-02 before production recovery; separate authorization for MFA implementation.

**Blocked implementation and acceptance.** Gate 2, `MakeCredential`/`GetAssertion` implementation or probing, production Owner authentication, and M2 Owner-authority acceptance.

**Evidence required after selection.**

- Positive hardware-backed enrollment/authentication evidence on the supported APEX/Windows baseline, only after T2 and separate authorization permit it.
- Negative tests for untrusted, expired, malformed, wrong-purpose, and mismatched attestation chains under the selected trust source.
- Tests proving the fixed AAGUID allowlist and every recorded TPM attribute/public-key check; no silent fallback.
- For A: pin/update/rotation evidence. For B: strict store-constraint evidence. For C: signed-snapshot verification and provenance evidence.
- Redacted audit evidence showing acceptance/denial without secrets, plus current-SHA Windows CI and physical verification.

**Owner record needed.** Select A, B, or C; state trust-update authority and failure policy; explicitly state whether any implementation/probe authorization is granted separately.

### 5.2 D2-01-T2 — Cleanup applicability for plugin-managed credentials

**Status:** `OPEN / UNRESOLVED`. This is an implementation-blocking sub-decision; Gate 1 evidence is unobtainable while it remains open.

**What the decision controls.** Whether AERON may create a platform credential before it has established that `WebAuthNDeletePlatformCredential` / `WebAuthNGetPlatformCredentialList` can reliably clean up plugin-managed credentials by exact ID.

**Why it is unresolved.** The register records no selected approach. Prior Owner direction excluded AAGUID-as-proof, deferred the “no plugin authenticator installed” approach, and left empirical deletion available but unselected. Empirical success alone does not resolve the policy question.

**Binding restrictions while this entry remains open.**

1. Read-only WebAuthn API capability preflight is permitted.
2. No `MakeCredential` operation is permitted.
3. An approved AAGUID match must not be used as proof of cleanup applicability.
4. No alternative deletion mechanism may be introduced without separate Owner authorization.
5. Exact-ID deletion and verification requirements remain intact in full.
6. Alternative B may be reconsidered only if a reliable independent mechanism establishes that no plugin authenticator is installed; authenticator inventory alone is insufficient.
7. Empirical deletion success in a probe does not independently resolve D2-01-T2.

**Source-supported choices and standing.**

| Choice | Standing | Security/reliability/maintenance meaning |
|---|---|---|
| **A — AAGUID proves cleanup applicability** | **Excluded** by Owner direction dated 2026-11-26 | Not a current option; AAGUID is only a selector and does not prove cleanup behavior |
| **B — require no plugin authenticator installed** | Deferred; reconsider only with reliable independent proof | Avoids plugin ambiguity only if absence can be established reliably; inventory alone is insufficient; creates an ongoing device-state dependency |
| **C — post-creation empirical determination with unconditional exact-ID cleanup** | Available, not selected | Could produce direct evidence, but still requires authorized creation, exact-ID cleanup, verification, and a policy decision; success alone is insufficient |
| **D — defer credential creation until supported cleanup behavior is documented** | **Recommended, not resolved** | Keeps the current no-creation boundary; requires supported platform documentation or other accepted authoritative evidence before implementation |

**Security, privacy, reliability, and maintenance implications.**

- **Security:** creating a credential that cannot be reliably removed can leave an unintended authentication path or stale credential residue.
- **Privacy:** credential metadata and device residue should be minimized; raw credential material must never enter diagnostics.
- **Reliability:** failed or partial cleanup must not be hidden, retried through an unapproved alternate mechanism, or treated as successful enrollment rollback.
- **Maintenance:** platform API behavior and plugin interactions can change; the accepted evidence and supported platform scope must be recorded.

**Dependencies.** D2-01-T1; supported Windows/WebAuthn platform behavior; D2-02 recovery design; separate authorization for any creation probe; exact-ID cleanup/verification implementation.

**Blocked implementation and acceptance.** `MakeCredential`, `GetAssertion` probing, Gate 1 evidence, Owner MFA implementation, and production enrollment rollback acceptance.

**Evidence required after selection.**

- Documented, supported platform behavior covering plugin-managed credentials and the exact relevant APIs, with source/version and Owner acceptance of its scope.
- If a probe is separately authorized: evidence that only the exact created credential ID is deleted, deletion is verified, unrelated credentials are untouched, and failure is reported without secret exposure.
- Negative tests for unsupported API capability, missing credential, deletion failure, and verification failure, all fail closed.
- A recorded Owner resolution; a successful probe by itself is not that resolution.

**Owner record needed.** Select D or explicitly revisit B/C under the standing restrictions; state whether any read-only preflight or separately authorized probe is permitted. A remains excluded unless the Owner expressly reverses the 2026-11-26 direction.

### 5.3 D2-02 — Owner secure recovery procedure

**Status:** `UNRESOLVED`.

**What the decision controls.** How the Owner regains control after losing the authentication factor, reinstalling Windows, or moving to a new device without creating an attacker-usable bypass.

**Why it is unresolved.** U-8R.10 confirms Custom Recovery Architecture, but no recovery procedure is recorded. `EnrollOwner` refuses re-enrollment while an Owner is enrolled, and M2 deliberately has no reset path. Manually deleting AERON state would also destroy the audit chain.

**Architecture and security requirements.**

- Recovery must not become a silent authentication fallback or a way for an agent/process to seize Owner authority.
- Recovery attempts must be durably audited without exposing recovery secrets.
- The procedure must state what happens to existing authority, approvals, audit evidence, and data.
- The selected method must remain within ₹0, native Windows, and fail-closed constraints.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — printed one-time recovery codes** | Offline, single-use codes reduce same-device bypass risk; physical loss/theft is the residual | Codes stay off-device; no cloud copy is proposed | Available when the factor/device is lost; depends on the Owner retaining the codes | Register recommends codes generated at enrollment, hashed at rest, with PBKDF2-SHA-256 ≥600,000 iterations or reviewed Argon2id; every attempt audited |
| **B — second Windows recovery Owner account** | Adds a permanent Owner-equivalent identity and widens the authority surface | Two OS accounts increase administrative/privacy scope | Can recover through another account, but only if that account remains controlled and available | Requires ongoing account provisioning, revocation, and audit discipline |
| **C — destructive manual reset** | Fail-safe but unrecoverable; reset process itself must not become an unauthenticated bypass | May destroy private local state and audit history | Simple but irreversibly destructive | Requires a documented reset and signed Owner statement; new enrollment required |

**Register recommendation.** A, with codes stored off-device, each usable once, hashed at rest, and every recovery attempt durably audited. This is not approval.

**Dependencies.** D2-01 factor policy; D2-01-T1/T2; D2-06 if recovery passphrases or key custody interact; D2-08 for authority evidence; privacy policy under unresolved U-8R.5.

**Blocked implementation and acceptance.** Recovery enrollment, re-enrollment/reset, factor-loss handling, new-device recovery, and usable Owner authentication.

**Evidence required after selection.**

- Enrollment and recovery tests using synthetic data only.
- Single-use/replay, wrong-code, interrupted-recovery, and post-recovery session tests as applicable to the selected method.
- Proof that recovery secrets are not stored or logged in plaintext and that attempts are durably audited.
- Proof that audit/data destruction is explicit and visible for C, or preserved/handled as documented for A/B.
- Physical Owner verification of the recovery procedure on the supported Windows baseline.

**Owner record needed.** Select A, B, or C; state custody, loss handling, audit/data consequences, and whether implementation is separately authorized.

### 5.4 D2-03 — Device identity and trust policy

**Status:** `UNRESOLVED`.

**What the decision controls.** Whether AERON trusts only the enrolled device, how another device is admitted, and whether remote revocation is required for M2 or deferred.

**Why it is unresolved.** U-8R.9 confirms Comprehensive Device Security, including device identity/trust, per-device permissions, risk-based authorization, logging, and remote revocation. M2 currently binds identity to the enrolled Windows SID on the current machine and has no device record, second-device flow, or remote revocation channel.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — single-device machine-bound trust** | Simple local boundary; removes remote revocation unless separately added | Minimal device data | Good fit for a single desktop; lost-device revocation is weak | Simplest to maintain |
| **B — TPM per-device key + local Owner-approved device list** | Adds explicit device admission and local revocation; existing device approves additions | Requires governed device identifiers/list | Works locally; remote revocation from a lost device still needs a channel | Requires list backup/recovery, approval flow, and revocation tests |
| **C — remote revocation service** | Only listed option providing true remote revocation | Introduces external device/status data and network trust | Adds availability and connectivity dependencies | Expands attack surface and conflicts with ₹0 unless an acceptable free channel exists |

**Register recommendation.** B for M2, with the remote channel explicitly deferred and recorded as **partial** satisfaction of U-8R.9, not complete satisfaction. No option is selected.

**Dependencies.** D2-01 authenticator/TPM assumptions; D2-04 isolation; D2-08 approval evidence; U-8R.5 privacy policy; any future remote channel requires separate architecture and budget review.

**Blocked implementation and acceptance.** Device enrollment/admission, per-device permission claims, second-device support, remote-revocation claims, and full U-8R.9 acceptance.

**Evidence required after selection.**

- Device-key creation/binding and negative tests for unenrolled or mismatched devices.
- Owner-approved admission and revocation tests, including propagation to sessions/agents.
- Evidence that a lost-device scenario is handled exactly as the selected option states.
- If remote revocation is deferred: an explicit Owner-accepted partial-satisfaction record; no claim of complete U-8R.9 implementation.
- Redacted device/audit evidence with no unnecessary personal or device identifiers.

**Owner record needed.** Select A, B, or C; state M2 scope, remote-revocation treatment, and accepted partial satisfaction if applicable.

### 5.5 D2-04 — Windows isolation between Owner and agents

**Status:** `UNRESOLVED`.

**What the decision controls.** The real Windows security boundary between the Owner/Core process and agent host processes.

**Why it is unresolved.** U-8R.12 confirms Component Isolation and User Alert, but the Windows mechanism is unrecorded. M2 agent authentication uses ECDSA keys and sessions, yet agents run as the same Windows user and can potentially reach the same files, including audit and approval stores. `ApproverTrustRegistry` is an API-level logical control, not OS isolation.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — separate standard Windows account for agent host** | Real cross-account boundary; Core runs as Owner and enforces access | Adds a second OS identity and permission surface | Requires account provisioning, logon/service design, and packaging | More operational setup; clear account lifecycle needed |
| **B — AppContainer / restricted-token agent host** | Real OS boundary within one user; register's preferred target | Reduces agent access to Owner resources | Requires Win32 packaging, Capability SIDs, and compatibility work for tray/WPF | More complex native integration; fallback A if impractical |
| **C — in-process logical isolation only** | No OS boundary; relies on code correctness | Agent code shares Owner context | Simplest, but not isolation in the OS sense | Current state; cannot satisfy U-8R.12 by itself |

**Register recommendation.** B, with A as fallback if AppContainer packaging proves impractical. C is the current implementation and must not be described as OS isolation.

**Dependencies.** D2-03 device policy; D2-08 approval separation; D2-09 process termination; D2-07 option B if a separate checkpoint account is selected; native packaging constraints.

**Blocked implementation and acceptance.** OS-isolated agent host, cross-account/process resource protection, component-isolation acceptance, safe M6 agent execution, and D2-09 option B.

**Evidence required after selection.**

- Architecture and packaging tests proving the chosen process/token/profile boundary.
- Adversarial same-user tests showing an agent cannot read protected audit/approval/vault state or exercise Owner-only capabilities outside the approved boundary.
- User-alert behavior and redacted denial/audit evidence.
- Windows runtime tests on the supported baseline, including the selected fallback if B proves impractical.
- No claim that in-process markers alone provide OS isolation.

**Owner record needed.** Select B or A; explicitly accept or reject C as an interim limitation, without relabeling it as OS isolation.

### 5.6 D2-05 — Vault envelope encryption and algorithm policy

**Status:** `UNRESOLVED`.

**What the decision controls.** Whether the implemented AES-256-GCM/DPAPI-CurrentUser envelope scheme is the approved credential-vault policy.

**Why it is unresolved.** Implementing an algorithm is not approving it. `WindowsCredentialVault` exists and is tested, but production composition does not instantiate it or `UnapprovedVaultEncryptionPolicy`; storage and rotation therefore remain unavailable in production.

**Architecture and security requirements.**

- U-8R.4 Comprehensive Encryption remains confirmed; exact algorithms/key recovery are not.
- Current-user DPAPI protection and current-user ACLs; no machine-wide or cross-user secret exposure.
- Zero secrets in `aeron.config.json`, logs, prompts, memory, audit, approval UI, or backups.
- Fail closed on missing, corrupt, unavailable, or unapproved key/vault state.
- No third-party vault dependency without explicit justification and Owner approval.
- No OmniRoute secret read or modification.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — approve implemented AES-256-GCM + DPAPI-CurrentUser data key** | Standard authenticated encryption; 96-bit random nonce per record and 128-bit tag | Local current-user protection; not MFA or device trust | Simple, built-in, ₹0; DPAPI loss prevents restore | Register's safety rationale depends on bounded secret counts well below 2^32 and rotation under fresh nonces |
| **B — TPM-bound KDF/key with PIN** | Hardware-bound key; stronger device binding | Adds PIN/authenticator dependency | More failure/recovery paths | Depends on D2-01 and adds TPM/PIN lifecycle work |
| **C — per-secret keys** | Reduces blast radius per secret | Same local/cloud boundaries | More complex rotation and recovery | Multiplies key-management burden |

**Register recommendation.** A, with the record-count/nonce/rotation rationale stated explicitly. This is not approval.

**Dependencies.** D2-06 recovery/backup; D2-01 if B is selected; D2-10 secrecy; D2-04 for same-user threat boundary; production composition work.

**Blocked implementation and acceptance.** Vault composition, production secret storage/retrieval/rotation/deletion, backup integration, and M2 vault acceptance.

**Evidence required after selection.**

- Windows round-trip, wrong-key/corrupt-envelope, tamper, rotation, deletion, restart, and ACL tests using synthetic secrets.
- Composition tests proving the approved policy and vault are actually wired, or explicitly excluded, rather than merely described in comments.
- Zero-secret scans across config, logs, audit, prompts/memory boundaries, exceptions, and backup outputs.
- Recorded nonce/rotation policy and evidence that the accepted secret-count bound is enforced or otherwise controlled.
- Physical Windows verification of fail-closed behavior.

**Owner record needed.** Select A, B, or C; state rotation/key-lifecycle policy and separate implementation authorization.

### 5.7 D2-06 — Vault key recovery and backup scope

**Status:** `UNRESOLVED`.

**What the decision controls.** Whether and how vault key material is recoverable after device/profile loss, and how “complete application backup” treats credentials and secrets.

**Why it is unresolved.** DPAPI-CurrentUser blobs are not portable after a device reset by construction. U-8R.11 confirms Complete Application Backup and U-8R.10 records Google Drive, but the treatment of vault material, retention, restoration, and key custody is unrecorded. No backup implementation exists.

**Architecture and security requirements.**

- Google Drive remains the recorded destination, not authorization for unrestricted upload.
- Restricted private folder, explicit G2/G4 approval as applicable, secret redaction, ₹0 quota, and no personal filenames/private `Documents` listings.
- No raw secrets or bare data key in backup.
- Integrity verification and controlled restoration are proposed safeguards, not separately confirmed historical selections.
- Backup scope must distinguish credential-vault material from memory/document backup under D2-11.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — exclude vault material; re-enter secrets after restore** | Lowest key-exposure risk | Avoids uploading key wrappers | Restore is operationally incomplete for secrets but explicit | Simplest; Owner must re-provision secrets |
| **B — Owner-passphrase-wrapped data key in backup** | Leaked backup alone is insufficient if the passphrase remains secret | Passphrase stays in Owner memory/off-device | Makes vault restore possible | Owner must retain a strong passphrase; rotation/recovery procedures needed |
| **C — include DPAPI blobs as-is** | Does not expose a bare key, but creates false restore expectations | Copies non-portable protected material | Fails after device/profile reset | Listed for rejection |

**Register recommendation.** B, with A as fallback if the Owner will not maintain a separate recovery passphrase. No option is selected.

**Dependencies.** D2-05; D2-02 recovery; U-8R.5 privacy policy; Drive account/folder permissions; retention/restore decisions; D2-11/OD-7 for memory backup scope.

**Blocked implementation and acceptance.** Vault backup/restore, complete-backup claims, production key recovery, and backup acceptance.

**Evidence required after selection.**

- Restore after device/profile reset using synthetic data and the selected recovery material.
- Wrong/missing passphrase or envelope, corrupt backup, interrupted restore, and key-rotation tests.
- Backup content scans proving no raw secrets, plaintext key, recovery code, or unauthorized personal data.
- Approval and audit evidence for backup/restore operations.
- Documented retention, deletion, and rekey/compromise procedures appropriate to the selected option.

**Owner record needed.** Select A or B; C is listed for rejection. State passphrase custody if B, retention/restore scope, and separate implementation authorization.

### 5.8 D2-07 — Independently protected audit checkpoint

**Status:** `UNRESOLVED`.

**What the decision controls.** Which mechanism is independent enough to support rollback and truncation resistance claims for the audit ledger.

**Why it is unresolved.** `DurableAuditLedger` detects modification, reordering, interior deletion, truncation, and checkpoint mismatch, but `FileAuditCheckpointStore` writes a sibling file under the same current-user ACL. A process running as the Owner can rewrite both. The status therefore reports `WeakSameUser` and does not claim rollback resistance.

**Architecture and security requirements.**

- U-8R.7 Comprehensive Audit System remains confirmed.
- Append-only hash-chained records, startup verification, redacted recovery, and no silent repair/truncation.
- Whole-chain replacement and rollback require an independently protected checkpoint or equivalent; a same-user hash chain alone is insufficient.
- Audit failure must deny new sensitive operations and preserve the last verified head.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — TPM-sealed monotonic NV counter / index** | Hardware-backed boundary against same-user rewriting | Keeps anchor local | Depends on TPM/TBS availability and NV lifecycle | Requires Windows TPM interop and operational testing |
| **B — separate Windows account/helper owns checkpoint** | Real account boundary with write-through helper | Adds an OS identity and access-control surface | Helper availability becomes part of audit availability | Provisioning, service lifecycle, and recovery burden |
| **C — remote append-only anchor** | Independent remote witness | Introduces network/cloud trust and metadata | Connectivity/availability dependency | Conflicts with ₹0 and expands attack surface |
| **D — Windows event log witness** | Secondary local evidence | Local log exposure/retention concerns | Cheap and integrated | Administrators can write the event log; not equivalent to A/B against the same-user threat |

**Register recommendation.** A, retaining the file anchor explicitly labelled weak until implemented. No option is selected.

**Dependencies.** TPM baseline; D2-04 if B is selected; D2-01/TPM work where applicable; audit recovery/status work.

**Blocked implementation and acceptance.** Rollback/truncation-resistance claims, independent checkpoint implementation, and M2 audit acceptance.

**Evidence required after selection.**

- Tests against whole-chain replacement, rollback, truncation, interior deletion, and same-user adversarial rewriting under the selected threat model.
- Failure tests for unavailable/corrupt checkpoint state, with sensitive operations denied and no silent repair.
- Recovery evidence preserving the last verified head and requiring explicit Owner-visible action.
- Status/UI evidence that reports the actual protection level, not a stronger claim.
- Physical Windows/TPM or helper-account verification as applicable.

**Owner record needed.** Select A, B, C, or D; state the accepted threat model and whether rollback resistance will be claimed.

### 5.9 D2-08 — Approval role separation and cross-process exclusion

**Status:** `UNRESOLVED`.

**What the decision controls.** Whether approval decisions are separated from requesters at the OS/process level and whether the durable approval store is protected across processes.

**Why it is unresolved.** `ApproverTrustRegistry` is an in-process marker registry. It blocks API callers without the marker but does not stop a same-user process from manipulating the store's file format directly. The store serializes within one process only. No production code calls `TryRegisterApprover`; only the test harness registers a marker.

**Architecture and security requirements.**

- ADR-AUTH-003 requires explicit Owner approval before consequential actions.
- No self-approval by Core, agents, background services, or tool runners.
- Approval remains parameter-bound, expiring, single-use, cancellable, preemptible, and revalidated immediately before execution.
- The production lifecycle for approver registration and permission administration must be real and tested, not a comment or test-only facade.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — in-process marker, relying on D2-04** | Logical separation only unless D2-04 supplies the real boundary | Minimal new surface | Simple; current state | Cannot alone stop same-user file manipulation |
| **B — authenticated local IPC / per-session token** | Real process boundary; token protection becomes critical | Token must not enter logs/config/audit | IPC availability and session lifecycle matter | More moving parts and token rotation/revocation |
| **C — authenticator-signed approval records** | Strongest listed option; forged approval file fails verification | Signature evidence must be redacted and retained appropriately | Depends on D2-01 authenticator and key lifecycle | Register's preferred composition with D2-01 |

**Register recommendation.** C. No option is selected.

**Dependencies.** D2-01/T1/T2; D2-04; D2-07 audit integrity; durable approval-store crash/restart work.

**Blocked implementation and acceptance.** Production approver registration, cross-process approval exclusion, trusted Owner approval UI, and M2 approval acceptance.

**Evidence required after selection.**

- Tests proving requesters/agents cannot approve their own requests or forge approval state through another process.
- Replay, expiry, cancellation, parameter mismatch, policy-version change, preemption, and single-use concurrency tests retained and passing.
- Restart test proving a newly authenticated agent consumes a persisted approval exactly once and replay is denied; current evidence proves only that a stale session cannot consume it.
- Crash-injection evidence around approval consumption and dispatch.
- Redacted audit evidence and physical Owner-surface verification.

**Owner record needed.** Select A, B, or C; state the production approver lifecycle and separate implementation authorization.

### 5.10 D2-09 — Emergency-stop reach and irreversibility

**Status:** `UNRESOLVED`.

**What the decision controls.** What emergency stop must do beyond the current logical latch: process termination, network suppression, cache wiping, or re-authentication to clear.

**Why it is unresolved.** M2 latches preemption, revokes agent sessions, bumps the dispatch epoch, and denies new authentication/approvals/dispatch. It does not terminate agent processes or reverse an external effect already started. Additional reach requires design and, for process termination, a decision about whether AERON may kill Owner processes.

**Current behavior that must be described accurately.**

- Setting the stop latches before audit append and does not refuse to halt if audit append fails; clearing requires a successful audit append.
- The existing Owner session is preserved so the Owner can clear the stop; agent authentication stays suspended.
- The desktop emergency-stop command refuses without an authenticated Owner session.
- `App.OnSessionEnding` triggers lifecycle cancellation/logging, not the kernel preemption latch; the desktop callback is currently a no-op.
- No firewall suppression, cache wipe, process termination, or reversal of started effects exists.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — logical latch only** | Prevents later authorized starts; no containment of already-running agent code | No new OS-wide side effect | Simple and fail-safe | Must document limits honestly |
| **B — terminate agent host after D2-04** | Improves containment once a real process boundary exists | Affects only the approved agent-host scope | Depends on correct host identity/lifecycle | Requires process-control and crash/recovery tests |
| **C — firewall/network suppression** | Powerful egress control | Can affect unrelated Owner network activity | Risky OS-state change | Firewall rule injection would itself be an L2 consequential action |

**Register recommendation.** A for M2, B when D2-04 lands; C should be explicitly rejected unless the Owner asks for it. No option is selected.

**Dependencies.** D2-01 for Owner-authenticated set/clear; D2-04 for B; D2-08 approval trust; audit behavior under D2-07.

**Blocked implementation and acceptance.** Comprehensive emergency-protection claims, process/network containment, physical emergency-stop verification, and M2 acceptance.

**Evidence required after selection.**

- Tests that stop invalidates pending approvals/permits, revokes agent sessions, blocks new authentication/approvals/dispatch, and preserves the Owner's ability to clear.
- Audit-failure tests proving set remains fail-safe and clear fails closed when required.
- Tests and documentation proving no rollback guarantee for already-started external effects and showing outcome reconciliation.
- If B is selected: tests that only the defined agent host is affected and Owner processes are not arbitrarily killed.
- If C is requested: separate L2 approval/design and tests for unrelated network impact.

**Owner record needed.** Select A or B, or expressly request separate design for C; state the accepted irreversibility boundary.

### 5.11 D2-10 — Secret-shaped material in state files and diagnostics

**Status:** `UNRESOLVED`.

**What the decision controls.** Whether DPAPI-protected vault material needs ACL hardening beyond the M1 current-user ACL and whether vault bytes must be structurally barred from every logging path.

**Why it is unresolved.** `RedactionFilter` recognizes known secret patterns, but DPAPI/AES-GCM blobs are opaque bytes that may match no pattern. The current no-logging invariant rests substantially on type design and discipline rather than a format-aware filter.

**Architecture and security requirements.**

- C-12 zero secret exposure remains confirmed.
- Raw secrets and key material must not enter logs, audit, prompts, memory, approval UI, configuration, exceptions, or backups.
- Vault state remains under `%LOCALAPPDATA%\Aeron` with current-user ACL protection, outside cloud-synced `Documents` and OmniRoute directories.
- Fail closed on redaction or vault-state errors.

**Source-supported choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — structural ban: vault has no logger reference** | Removes raw-byte logging at the type level | Strongest structural secrecy | Simple invariant | Requires architecture tests and review to prevent regression |
| **B — SHA-256 fingerprint diagnostics** | Allows correlation without emitting raw material | Fingerprint still needs threat-model review and no secret-derived low-entropy exposure | Useful operational diagnostic | Must govern when fingerprints are emitted and retained |
| **C — DPAPI-prefix redaction** | Format-coupled and weak | May miss variants or opaque bytes | Depends on stable prefixes | Register lists this as weak |

**Register recommendation.** A+B. A is implemented: `WindowsCredentialVault` takes `IRedactionFilter` and no logger. B is not exercised because no current diagnostic needs a key fingerprint. No option is approved.

**Dependencies.** D2-05 vault policy; D2-11 persistence readiness; logging/audit architecture; D2-04 same-user boundary.

**Blocked implementation and acceptance.** Approved diagnostic policy, persistence readiness under OD-8, and final vault/secrecy acceptance.

**Evidence required after selection.**

- Architecture/static tests proving no logger or raw-byte diagnostic path from vault types.
- Synthetic DPAPI/AES-GCM blob scans across logs, structured properties, exceptions, SQLite journals, audit, approval UI, test diagnostics, and backups.
- If B is selected: tests that only the approved fingerprint form is emitted and raw material never appears.
- ACL/path tests and failure tests proving deny rather than unsafe fallback.

**Owner record needed.** Select A, B, or A+B; state fingerprint use/retention if B and any additional ACL hardening required.

### 5.12 D2-11 — Memory and document at-rest encryption

**Status:** `UNRESOLVED`. Opened 2026-12-05; opening the entry selected nothing and authorized nothing.

**What the decision controls.** Whether the memory database and ingested source documents are encrypted at rest; which engine and key protection apply; what recovery/backup consequences follow; and on what basis persistence may be enabled.

**Why it is unresolved.** Production has only `Disabled` and `EphemeralInMemory`; there is no file-backed mode. `MemoryOptions.Default` is used in production, and disabled operations return `MEMORY_UNAVAILABLE`. The directly tested `SqliteMemoryStore` proves prototype behavior, not an approved production persistence mode. OD-1–OD-8 remain unapproved.

**Architecture and security requirements from the proposal/register.**

- R1–R2: native Windows/.NET 10/SQLite in `Aeron.Infrastructure`; ₹0.
- R3: no homemade cryptography; use vetted libraries or built-in .NET primitives.
- R4: do not weaken SecurityKernel, audit ledger, or Owner authentication.
- R5: fail closed if key or store cannot be verified.
- R6: keys never appear in logs, audit records, or exceptions.
- R7: no deprecated or unmaintained native package.
- R8: any native cryptographic build needs a named owner, source-controlled recipe, and reproducible CI build.
- R9: migration never silently converts or overwrites an existing database.
- R10: production persistence stays disabled until the Owner decides.
- Current nugget read/search/browse/pinned/count paths have incomplete secret exclusion and inconsistent sensitivity vocabulary; this must be fixed before real data is exposed.

**Source-supported register choices.**

| Choice | Security | Privacy | Reliability | Maintenance |
|---|---|---|---|---|
| **A — defer; keep memory ephemeral** | No persistent at-rest exposure | No new stored corpus | No persistent memory capability | No native build or key custody; current recommendation for now |
| **B — self-built native engine with named owner** | Strongest listed plaintext-absence path when correctly implemented | Local encryption; key custody still matters | Adds native build/provider failure modes | AERON owns pins, patches, rebuilds, attribution, and advisory response |
| **C — vetted managed provider with native encryption** | Potentially less managed build surface | Same local/cloud boundaries | Native binary still must be obtained, pinned, attributed, and loaded | Proposal found no free maintained prebuilt SQLCipher/SQLite3MC .NET bundle; this option is not a supply-chain solution by itself |
| **D — plaintext with explicitly accepted gap** | Readable by same-user processes/offline access | Explicit privacy gap | Simple | Requires written Owner acceptance; never a default |

**Register recommendation.** A now, then B conditional on the Owner naming a build owner. No candidate is selected for production.

**OD-1–OD-8 remain open.** The following are the proposal's options and recommendations, not approvals.

| OD ID | Decision | Source-supported options | Proposal recommendation / current caution |
|---|---|---|---|
| **OD-1** | Register treatment | (a) amend D2-10; (b) open D2-11 and leave D2-10 as written; (c) defer and keep ephemeral | (b). D2-11 now exists, but that does not record Owner approval of OD-1 |
| **OD-2** | Encryption engine | E1 self-built SQLCipher; E2 self-built SQLite3MC; E6 defer | E1 with E2 fallback, conditional on spike evidence. Later evidence records five SQLCipher failures; this old proposal recommendation cannot override them |
| **OD-3** | Native supply chain/crypto provider | (a) AERON builds pinned source in CI with recorded provider/attribution; (b) paid Zetetic licence requiring spending approval; (c) defer | (a) only after spike evidence, with a named patch owner. Paid route conflicts with C-01 unless the Owner expressly changes the budget constraint |
| **OD-4** | Foundation database | Stay plaintext and record a known gap; encrypt under a separate decision | Stay plaintext for now and record the gap; not approved |
| **OD-5** | Device key protection | K1 DPAPI CurrentUser; K3 TPM with PIN later | K1 now, with same-user residual explicitly stated; K3 depends on D2-01 |
| **OD-6** | Recovery/data loss | K2a random recovery code shown once; K2b passphrase; no recovery | K2a; Owner must accept that user-created memories are unrecoverable without backup and state the unrecoverable-data consequence |
| **OD-7** | Backup scope/destination/retention | Local encrypted snapshot plus envelope; off-device copy under separate decision; exclude memory | Local encrypted snapshot plus envelope; no off-device destination; Owner sets retention/count and source-document copy policy |
| **OD-8** | Persistence enablement | Remain `Disabled` until S2 approval; enable after spike evidence | Remain `Disabled`; enable only by later explicit Owner approval after D2-10, D2-11, and spike evidence are recorded |

**Latest spike evidence, rechecked live.**

- Run `47676883447` at `421cbf98a9282f10cdd9fc16633d82db2837dd88`, non-production.
- **SQLite3MC 2.7.1: 49/49 passed.** `W-10` refused pooled wrong-key access; `S-09a`–`S-09g`, `R-01`–`R-09`, and `S-05c` passed in this run.
- **SQLCipher 4.20.0: 44/49 passed; five failed:** `W-10` wrong-key pooled read, `S-09a` and `S-09f` plaintext sorter spill, `R-01` wrong-key session file change, and `R-07` first change at dispose.
- `S-05c` passed for both candidates after candidate-specific provider identity was used. Earlier failures are historical.
- Process-kill tests are not real power-loss tests. Native diagnostics, production key management, signed provenance, arbitrary-environment reproducibility, and production readiness are not established by 49/49.
- Main CI remains green and is independent evidence; it does not erase these spike failures.

**Security, privacy, reliability, and maintenance implications.**

- **Security:** B/C can reduce at-rest disclosure but do not stop code already running as the same Windows user; DPAPI CurrentUser has the same boundary. D leaves content readable under the current ACL boundary.
- **Privacy:** memory may contain personal/private data; U-7 consent, retention, review/export/deletion, and unresolved U-8R.5 policy must be reconciled before real data is stored.
- **Reliability:** key loss, profile reset, corrupt stores, native load failures, migration mismatch, and interrupted restore must fail closed without overwriting the original.
- **Maintenance:** a self-build transfers native patch, crypto-provider, advisory, attribution, and rebuild responsibility to AERON. A named responsible maintainer and backup maintainer are proposed, not assigned.

**Dependencies.** D2-05/D2-06 key-custody precedents; D2-10 secrecy; D2-04 same-user boundary; U-7 privacy/memory design; Track A memory-safety work; separate implementation authorization.

**Blocked implementation and acceptance.** File-backed memory mode, real-user persistence, memory/document encryption, memory backup/restore, M5, and the M2 gate requiring all D2 entries resolved.

**Evidence required after selection.**

- Owner-recorded D2-11 choice plus OD-1–OD-8 decisions, named maintenance owner if B/C proceeds, and separate enablement authorization.
- Supply-chain evidence: pinned upstream tag/commit, provider/toolchain, licence/attribution, build recipe, clean reproducible CI build, retained DLL hashes, and advisory/patch process.
- Security tests for database/WAL/SHM/journal/temp/backup plaintext scans, wrong/missing key, pooling, tamper, rekey, migration mismatch, interrupted backup/restore, and fail-closed behavior.
- Real power-loss testing, native stderr routing/suppression, in-flight backup coverage, independent-image reproducibility, and signed provenance/SBOM follow-up as identified in the Mission 10 memory track.
- Complete secret exclusion across facts, events, chunks, and every nugget read/search/browse/pinned/count path; consistent data classification; retention/deletion/consent and restore tests.
- Current-SHA CI, physical Windows verification where applicable, and formal Owner acceptance. A spike pass alone is insufficient.

**Owner record needed.** Select A, B, C, or D; record OD-1–OD-8; name the maintenance owner if applicable; state accepted data-loss/privacy residuals; separately authorize or refuse persistence enablement.

## 6. M1 closeout checklist

All items below are **open** unless explicitly described as historical evidence. No box is checked by this pack.

### 6.1 Current artifact to verify

| Item | Verified value |
|---|---|
| Main commit | `70da0e4a4db8683871dc1696f5e79c628c6425c5` |
| CI run | `47677835402` |
| Artifact | `aeron-desktop-win-x64`, ID `15999009553` |
| API archive digest | `sha256:dfc97823d168c97ab93ef7520cce63dcb8a1a18c8309954eda9de38ee2fd4687` |
| Archive size | 1,688,235 bytes |
| Expiry | `2026-12-20T17:15:30Z`; unexpired at the 2026-12-07 recheck |
| Required runtime | .NET 10 LTS Windows Desktop Runtime, `x64` |
| Minimum OS | Windows 11 Version 25H2, Build 26200+, `x64` |

The API digest identifies the uploaded artifact archive. It does **not** establish the SHA-256 of `Aeron.Desktop.exe` inside the archive or of the executable installed on APEX.

### 6.2 Fresh physical T9

- [ ] **Owner/authorized operator preserves the artifact before expiry.** Download through an Owner-controlled Windows environment, record run ID/artifact ID/archive digest, and compute the downloaded archive's SHA-256.
- [ ] Extract outside `Documents`, OmniRoute directories, and cloud-synced folders. Record the extracted executable's SHA-256, size, and ProductVersion.
- [ ] Confirm the .NET 10 Windows Desktop Runtime `x64` and OS Build ≥26200.
- [ ] Run `scripts/verify-apex-t9.ps1` preflight, then the full automated sweep. Preserve the raw report and exit code.
- [ ] Complete every manual row by human observation. A green automated sweep is **not** a T9 pass.

| T9 area | Required physical evidence |
|---|---|
| `T9-01a`–`T9-01d` | OS baseline, desktop runtime, executable presence, executable SHA-256 |
| `T9-02a`–`T9-02d` | Clean start, process stability, visual rendering/DPI/banner/no console or firewall prompt, state directories |
| `T9-03a`/`T9-03b` | X hides to tray without exit; tray icon/tooltip visible |
| `T9-04a` | Double-click or Open AERON restores to foreground; observe-only visible-window confirmation |
| `T9-05a`/`T9-05b` | Repeated cycles keep one process; no duplicate tray icons |
| `T9-06a`/`T9-06b` | Second launch exits 0; existing window restores to foreground |
| `T9-07a`/`T9-08a`/`T9-08b` | Explicit tray Exit removes icon/process; repeated cold starts/exits leave no orphans |
| `T9-09a` | Idle CPU recorded verbatim against the <1.0% target |
| `T9-10a` | Working set and private memory recorded verbatim against the ≤120 MB target |
| `T9-11a` | GPU measurement recorded verbatim; `N/A` is not 0% and requires Task Manager observation |
| `T9-12a`–`T9-12c` | Log written, no unhandled/Error/Fatal entries, graceful failure behavior |
| `T9-05c`/`T9-05d` | Documents and OmniRoute before/after non-interference; preserve skipped/unreadable-file qualifications |

The script is read-only with respect to the machine except that it starts/stops the AERON executable under test and writes the configured report/output directory. It does not install software or modify OmniRoute, registry, firewall, Defender, runtime, or application state.

### 6.3 Raw evidence retention

- [ ] Owner chooses a durable, Owner-controlled archive outside cloud-synced `Documents` and outside OmniRoute directories.
- [ ] Retain raw T9 report(s), measurement output, relevant redacted logs/screenshots, exit codes, archive/executable hashes, artifact/run identifiers, operator/date, and a retention note.
- [ ] Keep raw evidence private. It can contain computer names, local paths, and file-difference details.
- [ ] Publish only a sanitized manifest to the repository, and only after explicit Owner approval: no personal filenames, private `Documents` listings, secrets, tokens, or API keys.
- [ ] If historical raw APEX evidence cannot be supplied, Owner records that it is unavailable and explicitly accepts the resulting limitation. Do not reconstruct or invent raw evidence.

### 6.4 Artifact SHA-256 provenance

- [ ] Record CI run, head SHA, artifact name/ID, API archive digest, downloaded archive SHA-256, extracted executable SHA-256, size, and ProductVersion.
- [ ] Record the APEX-installed executable's SHA-256 and compare it to the extracted current artifact.
- [ ] Do not infer equality from a ProductVersion suffix or from “only docs changed.” The historical reported suffix `0.1.0+47c86b6d1e8cda25378c170964d54d6e60b6be18` mapped to an older merge-ref commit, not the current artifact.
- [ ] Record mismatches as failures/limitations until explained and accepted by the Owner.

### 6.5 Historical evidence limitations

- [ ] Preserve the historical M1 APEX table as M1-scoped evidence; do not overwrite it with current results.
- [ ] Record fresh current-artifact results separately.
- [ ] Preserve the three OS-locked skipped files from the historical Documents scan as a permanent qualification unless the Owner explicitly resolves them; those files were not inspected.
- [ ] Preserve D-M1-06 accurately: approximately 280 MB was accepted for **M1 closure only**; the ≤120 MB target was not achieved and the deviation does not extend to M2 or later milestones.
- [ ] Owner decides whether the M1-only deviation is accepted for the fresh current M1 artifact or whether a new exception/optimization decision is needed. This pack does not extend it automatically.
- [ ] Do not treat 35/35 automated renders as human visual acceptance or Stitch/design reconciliation.

### 6.6 Release/tag treatment and M1 acceptance

- [ ] Owner decides whether M1 receives a tag/release, and if so its name, privacy level, included artifact, retention, provenance fields, and acceptance statement.
- [ ] Owner decides how historical M1 evidence, the current T9 run, artifact hashes, D-M1-06, and any residual exceptions are referenced in that acceptance record.
- [ ] No tag or release is created by this pack. No existing tag/release is present.
- [ ] Formal M1 acceptance is recorded by the Owner only after the evidence and exceptions are explicit. Current CI success alone is not acceptance.

## 7. Arena-preparable work versus Owner/device/approval actions

| Work area | Arena can prepare or verify | Owner/device/approval action required | Current boundary |
|---|---|---|---|
| Decision records | Draft briefs, matrices, source citations, approval template | Select options, record rationale/conditions, sign/attest Owner statement | No decision selected |
| Documentation reconciliation | Identify stale comments/status and prepare a separate patch | Authorize documentation changes and accept wording | This mission changes only this pack |
| Test design | Draft source-derived test/evidence plans | Authorize implementation and choose acceptance evidence | No source/test changes |
| Windows CI | Inspect workflow/run metadata; run static repo checks | Authorize new workflow/test scope; review final commit | No workflow changes |
| Physical T9 | Provide existing script/runbook and evidence-manifest template | Run on APEX or delegate to an authorized operator; observe manual rows | Not performed |
| Artifact provenance | Record API metadata/digests and required fields | Download/preserve artifact; hash archive/executable; compare APEX install | No artifact downloaded |
| Raw evidence archive | Propose sanitized manifest structure | Choose private archive, retention, and publication approval | No raw evidence collected |
| Repository privacy | Report current public state and policy conflict | Change visibility in GitHub and verify | Unchanged |
| `main` protection/reviews | Report protection/ruleset/review state and existing CI check | Choose/apply protection and review model; add reviewer if required | Unchanged |
| PR #1 | Provide duplicate/conflict evidence | Close, retain, or otherwise disposition | Unchanged |
| Remote branches | List heads/ancestry | Authorize archive/consolidation | Unchanged; active session branch must not be silently included |
| Legacy spike path | Show executed path and retained filter | Consolidate/retire or formally accept retained filter | Unchanged |
| MFA | Prepare source-derived design/evidence plan after decisions | Resolve T1/T2/D2-02; authorize implementation/probes; perform hardware verification | No implementation/activation |
| Vault/audit/isolation | Prepare designs/tests after decisions | Resolve D2-03–D2-10; authorize work; approve evidence | No enablement |
| Memory | Prepare Track A and D2-11 evidence plan | Resolve OD-1–OD-8, name maintainer, authorize persistence | Remains disabled |
| Tags/releases | Prepare provenance/acceptance manifest template | Authorize and create release/tag | None created |

## 8. R0 and repository governance decisions

### 8.1 Current R0 classification

The historical final R0 report's **10 PASS / 6 BLOCKED** tally is superseded for R0-3 only in substance. The live classification is:

**10 PASS / 5 BLOCKED / 1 MET-IN-SUBSTANCE RESIDUAL.**

| Criterion | Current state | Owner decision/action |
|---|---|---|
| R0-1 canonical branch | **Blocked** | `main` is canonical and contains the R0 work, but 15 superseded remote heads remain besides `main` and PR #1's head; authorize archival/consolidation |
| R0-3 no memory/spike/S0.3 diff | **Met in substance / residual** | Accept the later three-line `MemoryService.Options` accessor as satisfying intent, or direct a criterion update; do not silently rewrite the historical criterion |
| R0-5 one canonical spike path | **Blocked** | Consolidate/retire `spikes/d2-10-sqlcipher/**` and update references, or formally accept the retained filter |
| R0-11 T1–T9 | **Blocked on T9** | Perform fresh physical T9 on the current artifact; T1–T8 automation exists |
| R0-13 private + protected/reviewed `main` | **Blocked** | Make repository private; choose/apply protection and review policy |
| R0-14 PR closure pointers | **Partially met / Owner action** | PR #8 is merged; PR #1 remains open/conflicting and needs Owner disposition |

### 8.2 Privacy and visibility

- **Verified conflict:** repository is public; `D-M1-04` requires private and the licence is Proprietary — All Rights Reserved.
- **Owner action:** change visibility to private and verify the resulting state.
- **Security implication:** making the repository private does not erase any prior public exposure. This pack does not assert that a leak occurred; the Owner should decide whether any exposure review or remediation is needed.
- Green in-repository hygiene and secret scans do not prove that no historical exposure ever occurred.

### 8.3 `main` protection and review model

- **Verified state:** `main protected: false`; zero rulesets; zero PR review objects across PRs #1–#14; one administrator collaborator.
- **Owner action:** choose and apply a protection/review model that requires the existing Windows CI check and is operable with the actual collaborator count.
- The R0 report expressly warns that requiring one approving review with only one collaborator can make the repository unmaintainable. If the Owner requires an independent approval, an authorized second reviewer/collaborator must exist first. No review count is selected by this pack.
- Arena must not approve PRs, change protection, add collaborators, or merge.

### 8.4 PR #1

- **Verified state:** open, conflicting/dirty, head `ffcabbb2c5dc9beb675211b02412b17fa7f8c973`; its tree is byte-identical to merged PR #2's head tree.
- **Source-supported disposition choices:** close with a pointer to PR #2/current `main`, retain as a historical record, or another explicit Owner-directed disposition.
- The duplicate-tree evidence supports closure with a pointer, but this pack does not select or perform that action.

### 8.5 Remote branches

- **Verified state:** 17 remote heads; the 15 heads other than `main` and PR #1's head are ancestors of `main`.
- **Owner action:** authorize which superseded heads to archive or consolidate and preserve any recovery/history requirement.
- The active session branch `arena/38741e26-aeron-core` is not in the current remote-head list and must not be renamed, deleted, or changed by this mission.

### 8.6 Legacy SQLCipher spike path

- **Verified state:** the executed harness is `prototypes/d2-10-sqlite3mc/**`; `.github/workflows/d2-10-spike-windows.yml` still lists `spikes/d2-10-sqlcipher/**` as a change-detection path.
- The retained legacy harness is cited by historical spike evidence, so it cannot be silently removed without breaking provenance.
- **Owner action:** either consolidate to the canonical prototype path and update historical references in a separate authorized change, or formally accept the retained filter as the R0-5 exception.
- Neither choice approves SQLCipher or enables production encryption.

## 9. Dependency map

### 9.1 Decision and implementation dependencies

```text
Repository privacy/protection/review policy
                    |
                    v
          R0 governance closure
                    |
                    v
     M1 current T9 + provenance + acceptance
                    |
                    v
       Mission 10 Phase 0 evidence freeze

D2-01-T1 + D2-01-T2 + D2-02 + separate MFA authorization
                    |
                    v
          Owner MFA / live Owner session
          |                 |
          |                 +--> D2-08 signed approvals / production approver
          |                 +--> D2-09 Owner-authenticated stop clear
          |                 +--> D2-05 option B / D2-11 K3 if selected

D2-04 OS isolation ---------------------> D2-08 real process boundary
          |                              D2-09 option B process termination
          +-----------------------------> D2-07 option B helper boundary

D2-05 + D2-06 --------------------------> vault composition + backup/restore
D2-07 ----------------------------------> audit rollback-resistance claim
D2-10 + D2-11 + Track A ----------------> safe persistent memory / M5
D2-03 + D2-04 + D2-08 ------------------> device/agent trust / M6
```

### 9.2 Milestone dependency order

The BLUEPRINT/Mission 10 roadmap order remains:

```text
M1 -> M2 -> M3 -> M4 -> M5 -> M6
                         |-> M7 -> M9 -> M10 -> M11
                         |-> M8 ------------> M9
```

- M7 depends on M2, M5, and M6. M8 depends on M4 and M6. They may proceed in parallel after M6 is accepted.
- M9 depends on M5, M6, and M7. M10 depends on M6, M8, and M9.
- Track A memory safety may run in parallel with M3/M4 after the M2 security decisions it depends on are resolved, but it must complete before M5.
- Mission 10's Phase 0/Phase 1 sequencing is an execution recommendation. M2 BUILD authority is already recorded; M2 acceptance is not.
- M3 remains unstarted and separately requires an Owner-approved OmniRoute identity/endpoint, ₹0 provider/model allowlist, and G2 policy. This pack does not authorize M3.

## 10. Owner approval-record template

Complete one record per decision. A selection is not implementation authorization unless the record explicitly says so. Do not fill blanks with assumptions.

```text
AERON OWNER DECISION RECORD

Decision ID:
Decision title:
Register status before this record:
Date (UTC):
Owner identity / attestation method:
Source record(s) reviewed:

OWNER STATEMENT (verbatim):
[Owner writes the decision statement here.]

SELECTED OPTION:
[Exact option letter/name from the authoritative source.]

CONDITIONS / LIMITATIONS:
[Scope, threat model, accepted residuals, deferred capabilities.]

REJECTED / DEFERRED OPTIONS:
[Only as expressly stated by the Owner.]

PRIVACY / DATA-LOSS CONSEQUENCES ACCEPTED OR REJECTED:
[Explicit statement; do not infer.]

DEPENDENCIES AND REQUIRED FOLLOW-UP:
[Related D2/OD/R0/M1 items.]

IMPLEMENTATION AUTHORIZATION:
[ ] NOT GRANTED
[ ] GRANTED ONLY FOR: [named work package / branch / scope]
[ ] SEPARATE AUTHORIZATION REQUIRED BEFORE ANY CODE OR PROBE

PROBE / DEVICE AUTHORIZATION (if relevant):
[ ] NOT GRANTED
[ ] GRANTED FOR: [read-only preflight / exact authorized probe / physical device]

EVIDENCE REQUIRED FOR ACCEPTANCE:
[Tests, CI, physical verification, provenance, review.]

EXCEPTIONS:
[Exact exception, scope, expiry/review date, and non-extension.]

AFFECTED RECORDS TO UPDATE AFTER APPROVAL:
[Decision register, status surface, architecture/acceptance docs, etc.]

OWNER SIGNATURE / VERIFIABLE STATEMENT REFERENCE:
[No signature or reference is invented by Arena.]
```

### 10.1 Governance-record supplement

For visibility, protection/review policy, PR #1, branch archival, legacy spike disposition, R0-3, and release/tag decisions, also record:

```text
Current verified state:
Owner-selected end state:
Who will perform the GitHub/device action:
Verification command/evidence after action:
Effective date:
Rollback/recovery consideration:
R0 criterion affected and closure statement:
```

### 10.2 D2-11 supplement

```text
D2-11 register choice:
OD-1 selection:
OD-2 selection:
OD-3 selection:
OD-4 selection / accepted foundation gap:
OD-5 selection:
OD-6 selection / accepted unrecoverable-data consequence:
OD-7 destination, scope, retention, count, source-copy policy:
OD-8 persistence enablement decision:
Named responsible maintainer:
Named backup maintainer:
Advisory/patch response window:
Separate persistence implementation authorization:
```

## 11. Implementation and acceptance gates still blocked

| Gate | Blocking input | Work that remains blocked | Evidence needed to unblock |
|---|---|---|---|
| **GOV-01 Repository privacy** | Owner visibility action | D-M1-04/R0-13 compliance | Private visibility verified |
| **GOV-02 `main` protection/review model** | Owner settings/reviewer decision | Safe integration policy and R0-13 | Protection/rulesets and operable review model verified |
| **GOV-03 R0 branch/spike/PR residuals** | Owner decisions on R0-1/R0-3/R0-5/R0-14 | Formal R0 closure | Recorded dispositions and dated R0 closure statement |
| **M1-01 Fresh T9** | Physical APEX/operator | Current-runtime claims and R0-11 | Complete automated + manual T9 evidence on current artifact |
| **M1-02 Raw evidence retention** | Owner archive/retention decision | Durable M1 evidence closeout | Private raw archive or explicit non-availability acceptance; sanitized manifest approval |
| **M1-03 SHA-256 provenance** | Owner/authorized Windows operator | Proof that tested artifact equals APEX artifact | Archive/executable/APEX hashes and comparison record |
| **M1-04 Release/tag treatment** | Owner release decision | M1 release/freeze | Owner acceptance and, if chosen, authorized tag/release with provenance |
| **AUTH-01 TPM trust anchor** | D2-01-T1 | Gate 2 and Owner MFA | Owner-selected trust source and attestation evidence |
| **AUTH-02 Credential cleanup** | D2-01-T2 | Gate 1, `MakeCredential`, `GetAssertion` | Supported cleanup evidence and Owner resolution |
| **AUTH-03 Owner recovery** | D2-02 | Factor-loss/reinstall/new-device recovery | Selected procedure and recovery tests |
| **AUTH-04 MFA implementation authorization** | Separate explicit Owner authorization | New Owner MFA implementation/activation | Named authorized work package; all prior gates satisfied |
| **VAULT-01 Encryption policy** | D2-05 | Vault composition/storage/rotation | Approved algorithm/key policy and composition tests |
| **VAULT-02 Recovery/backup** | D2-06 | Restorable vault and complete-backup claims | Approved backup/recovery scope and restore evidence |
| **AUDIT-01 Independent checkpoint** | D2-07 | Rollback/truncation-resistance claim | Selected anchor and adversarial checkpoint tests |
| **APPROVAL-01 Production approval trust** | D2-08 plus composition/durability work | Production approver lifecycle and cross-process exclusion | Production marker/IPC/signature evidence; restart/crash/single-use tests |
| **ISOLATION-01 Device/agent boundary** | D2-03/D2-04 | Multi-device/OS-isolated agent claims | Device policy and OS-boundary tests |
| **STOP-01 Emergency-stop reach** | D2-09 | Comprehensive containment claims | Selected reach, irreversibility statement, and physical/negative tests |
| **SECRECY-01 State/diagnostics** | D2-10 | Approved diagnostic policy and persistence readiness | Structural/no-raw-byte evidence and fingerprint policy if selected |
| **MEMORY-01 Persistent memory** | D2-11, OD-1–OD-8, Track A | File-backed memory, real data, M5 | Approved engine/key/recovery/backup, named maintainer, secrecy/migration/restore evidence |
| **M2-01 All D2 decisions** | All 12 open entries | M2 acceptance gate 4 | Dated Owner resolutions recorded in the authoritative register |
| **M2-02 Final M2 acceptance** | Current-SHA CI, physical security surface, formal review | M2 freeze and downstream milestone entry | Owner acceptance record with provenance and explicit exceptions |

Additional technical proof gaps remain even after decisions: production approver/permission-administration lifecycle, persisted approval consumption after fresh authentication, execution crash injection, post-start audit failure/status refresh, honest status projections, and current physical security-surface verification. These are engineering work only after authorization, not Owner decisions to be made by this pack.

## 12. Source index

| Source | Use in this pack |
|---|---|
| `docs/specifications/M2/M2-DECISION-REGISTER.md` | Authoritative statuses, choices, recommendations, fail-closed behavior, D2-01 conditional policy |
| `AERON_MISSION_10_COMPLETION_AUDIT_AND_MASTER_EXECUTION_PLAN.md` | Starting audit, live-state reconciliation, execution/dependency plan |
| `docs/governance/CONSTRAINTS.md` | C-01–C-12, G1–G4, L0–L3 |
| `docs/governance/DECISION_LEDGER.md` | D-M1-01–D-M1-06 and governance status vocabulary |
| `docs/governance/U-08R-REPLACEMENT.md` | U-8R implementation gate and subsequent recorded baseline confirmation |
| `docs/specifications/M2/U-08R.md` | Fifteen confirmed U-8R selections and unresolved historical boundaries |
| `docs/specifications/M2/ADR-AUTH-001.md`–`003.md` | Owner authority, authorization separation, approval/preemption/audit mandates |
| `docs/specifications/M2/SECURITY-ARCHITECTURE.md` | Proposed security components, fail-closed flow, backup/privacy boundaries |
| `docs/specifications/M2/SECURITY-THREAT-MODEL.md` | Required security test principles and threat coverage |
| `docs/specifications/M2/M2-IMPLEMENTED-ARCHITECTURE.md` | As-built component inventory and honest limitations |
| `docs/specifications/M2/M2-ACCEPTANCE-CRITERIA.md` | M2 gates; reconciled where stale |
| `docs/specifications/M2/M2-DEPENDENCY-GRAPH.md` | Preserved project graph and capability dependencies |
| `docs/milestones/M2-BUILD-PROGRESS.md` | Recorded M2 BUILD authority and historical build evidence |
| `docs/foundation/D2-10-DATA-PROTECTION-PROPOSAL.md` | R1–R10 and OD-1–OD-8 |
| `docs/foundation/D2-10-SPIKE-REPORT.md` | Historical and latest spike evidence, including all five SQLCipher failures |
| `docs/foundation/D2-10-SPIKE-COMPARISON-AND-MAINTENANCE.md` | Candidate comparison and proposed maintenance model |
| `docs/milestones/M1-APEX-VERIFICATION.md` | Historical M1 APEX evidence and D-M1-06 deviation |
| `docs/milestones/M1-FOUNDATION.md` | M1 automated and interactive acceptance separation |
| `docs/milestones/M2-PREPARATION.md` | Historical M1 evidence/provenance/release closeout checklist; stale current-state statements reconciled |
| `scripts/verify-apex-t9.ps1` | Current automated T9 procedure and manual-row boundaries |
| `src/Aeron.Core/SecurityComposition.cs` | Actual production composition; no vault instance |
| `src/Aeron.Security/WindowsCredentialVault.cs` | Implemented vault and refusal policy |
| `src/Aeron.Security/SecurityKernel.cs`, `DurableApprovalStore.cs`, `PreemptionState.cs` | Checkpoint, approver, permission, and emergency-stop behavior |
| `src/Aeron.Desktop/ViewModels/SecurityViewModel.cs`, `SecurityDashboardViewModel.cs` | Status-projection and availability caveats |
| `src/Aeron.Infrastructure/Memory/MemoryOptions.cs`, `MemoryService.cs` | Disabled/ephemeral-only production memory and R0-3 residual |
| `.github/workflows/ci-windows.yml`, `d2-10-spike-windows.yml`, `d2-10-repro-windows.yml`, `d2-10-s0.3-windows.yml` | CI gates, artifact retention, and legacy spike path filter |

## 13. Final boundary statement

This pack records **no Owner approval**. The 12 open decisions remain open, production Owner authentication remains disabled, no vault or persistent memory is enabled, and no tool execution or SQLCipher production adoption is authorized. This mission adds only this document; it does not change any Git ref, repository setting, PR, tag, release, or OmniRoute state. The correct next step is Owner review and explicit decision records, followed only by separately authorized implementation and evidence collection.
