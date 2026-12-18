# Decision Recovery Matrix

> Purpose: assign exactly one review state to every reconstructed decision.  
> States: `RECOVERED`, `CONFIRMED`, `PROPOSED`, `UNRESOLVED`, `SUPERSEDED`. On 2026-12-17 this review directly opened/materialized H1–H4 from the Library and computed SHA-256 hashes of the raw files. See `SOURCE-AND-PROVENANCE-REGISTER.md` and `HISTORICAL-SOURCE-RECOVERY-2026-12-17.md`. Hashes do not attest authorship, digital signature, or original creation metadata.

| ID | Decision / content | State | Source/version | Boundary |
|---|---|---|---|---|
| `U-8R.1` | Autonomy: `C` — Controlled Full Autonomy | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.2` | Authority: `D` — Shared Authority | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.3` | Authentication: `C` — Multi-Factor Authentication | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.4` | Encryption: `D` — Comprehensive Encryption | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.5` | Privacy: `E` — Custom Security Architecture | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.6` | Emergency protection: `D` — Comprehensive Emergency Protection | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.7` | Audit: `D` — Comprehensive Audit System | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.8` | Access: `D` — Controlled Intelligent Access | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.9` | Device security: `D` — Comprehensive Device Security | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.10` | Recovery: `E` — Custom Recovery Architecture | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.11` | Application backup: `C` — Complete Application Backup | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.12` | Isolation: `C` — Component Isolation and User Alert | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.13` | Permission revocation: `D` — Comprehensive Permission Revocation | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.14` | Notifications: `D` — Comprehensive Security Notifications | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U-8R.15` | Governance: `C` — Shared Governance | `CONFIRMED` | Owner v1.1 request Part 2; H1/H2; raw-byte inspection and SHA-256 audit recorded 2026-12-17 | Exact original question/alternatives unresolved except reported U-8R.6 alternatives. |
| `U8R-DETAILS` | U-8R.4, .6, .9, .11, .15 reported descriptions | `RECOVERED` | Owner v1.1 request Part 2; H1–H4 raw-byte inspection/hash audit recorded 2026-12-17 | The five descriptions are recovered; full U-8R question/alternative wording remains incomplete. Hashes identify the inspected H1–H4 source copies. |
| `U8R-CUSTOM` | U-8R.5 custom policy follow-up | `UNRESOLVED` | Owner v1.1 request Part 2 | Not invented. |
| `U8R-OLD` | v1.0 ten-item summary as complete decision set | `SUPERSEDED` | v1.0 pack; Owner v1.1 correction | No inferred mappings. |
| `ADR-HIST-001` | C — Core-Led Governance | `CONFIRMED` | Owner v1.1 request Part 4; H2/H4 directly inspected and raw-byte hashes recorded 2026-12-17 | Routine governance led by Core. |
| `ADR-HIST-002` | C — Restricted Dual Authorization | `CONFIRMED` | Owner v1.1 request Part 4; H2/H4 directly inspected and raw-byte hashes recorded 2026-12-17 | Core proposes amendments; Owner approval before effect. |
| `ADR-HIST-003` | B — Complete Owner Authority | `CONFIRMED` | Owner v1.1 request Part 4; H2/H4 directly inspected and raw-byte hashes recorded 2026-12-17 | Ultimate authority over strategy, identity, priorities, consequential decisions and amendments. |
| `BACKUP-SAFEGUARDS` | Pre-upload encryption, separate key management, integrity verification, controlled restoration | `PROPOSED` | Owner v1.1 request Part 3 | Not separate historical decisions. |
| `H1-H4-REVIEW` | Direct Library recovery and raw-byte inspection of the four repository-identified historical sources | `RECOVERED` | H1–H4 Library items; recovery audit dated 2026-12-17 | Exact sources and source-to-decision mapping are recorded in the provenance register. |
| `H1-H4-INTEGRITY` | H1–H4 raw files materialized and SHA-256 hashed | `RECOVERED` | Library file versions and SHA-256 values in `SOURCE-AND-PROVENANCE-REGISTER.md` | Hashes identify the inspected copies; no authorship/signature or original creation-metadata claim. H1 document version remains unknown. |
| `REC-U1` | U-1 original question, A–E options, D selection, confirmed requirements and future acceptance test | `RECOVERED` | H1 §3.1; H4 §2.1 | M2 controls and implementation remain separately proposed/unauthorized. |
| `REC-U2` | U-2 original question, A–E options and D selection | `RECOVERED` | H1 §3.2; H4 §2.2 | Full recorded requirements recovered; exact final mode catalog/transition implementation remains unresolved. |
| `REC-U3` | U-3 original question, A–E options and D selection | `RECOVERED` | H1 §3.3; H4 §2.3 | Priority factors and overrides recovered; scoring formula remains unresolved. |
| `REC-U4` | U-4 original question, A–E options and D selection | `RECOVERED` | H1 §3.4; H4 §2.4 | Scheduling requirements recovered; exact implementation and persistent-action gates remain unresolved. |
| `REC-U5` | U-5 original question, A–E options and D selection | `RECOVERED` | H1 §3.5; H4 §2.5 | Notification requirements recovered; exact thresholds remain unresolved. |
| `REC-U6` | U-6 selections and recorded meanings (partial historical recovery) | `RECOVERED` | H1 §§3.6–3.7; H3 §3; H4 §3 | Fourteen selections and major meanings recovered; full original transcript/alternatives, complete roster and implementation details remain unresolved. |
| `U-7-A` | Complete Personal Knowledge System direction | `RECOVERED` | H1 §3.7, “Recovered overall memory selection” | No answer letter or conclusive canonical numbering; search/index design unresolved. |
| `U-7-B` | Automatically remember useful information; ask before storing sensitive or personal information | `CONFIRMED` | H1 §3.7, “Privacy selection” | Full original question/options not established; consent/classification implementation unresolved. |
| `U-7-C` | `D — Hybrid Cognitive Memory` | `CONFIRMED` | H1 §3.7, “Backend memory architecture — separate decision Q6” | Architecture concepts recovered; original question/alternatives and implementation unresolved. |
| `U-7-D` | Permanent archive of all conversations | `CONFIRMED` | H1 §3.7, “Conversation retention — separate decision Q6” | Separate selection recovered; technical retention/deletion/backup/encryption unresolved. |
| `U-7-E` | `D — Complete Contextual Memory` identity, with recovered question and A–E options | `CONFIRMED` | H4 §5.1 | Question/options recovered; does not replace A–D or establish the complete original U-7. |
| `REC-U7` | Complete original U-7 body/chronology and U-7-A–D original questions/options | `UNRESOLVED` | H1 §3.7; H4 §5.1 | Separate recovered records do not establish the full original U-7; no precedence or missing letter is inferred. |
| `REC-U8` | Original U-8 canonical text | `UNRESOLVED` | `U-08-ORIGINAL.md`, blob `5f72b9c9…` | Kept separate from U-8R; no clauses invented. |
| `REC-U8R` | Replacement U-8R canonical text and full original questions/options | `UNRESOLVED` | `U-08R-REPLACEMENT.md`, blob `422a0c53…`; H1–H4 inspected/hash-audited 2026-12-17 | Fifteen selections remain `CONFIRMED`; full original wording/options remain incomplete except reported U-8R.6 alternatives. The H1–H4 raw-byte hashes are recorded in the provenance register. |
| `REC-ADR1` | ADR-AUTH-001 verbatim clauses | `UNRESOLVED` | `ADR-AUTH-001.md`, blob `aa7e8a51…` | Mandate `CONFIRMED`; reconstruction `PROPOSED`. |
| `REC-ADR2` | ADR-AUTH-002 verbatim clauses | `UNRESOLVED` | `ADR-AUTH-002.md`, blob `f568793d…` | Rules `CONFIRMED`; reconstruction `PROPOSED`. |
| `REC-ADR3` | ADR-AUTH-003 verbatim clauses | `UNRESOLVED` | `ADR-AUTH-003.md`, blob `0fc6102e…` | Rules `CONFIRMED`; reconstruction `PROPOSED`. |
| `REC-AOS-01` | AVENOX/AOS Founder/final authority wording | `RECOVERED` | Google Doc version `8`, DOCX version `4`, document version `1.0 | 18 November 2026` | Context only, not AERON U/ADR canonical text. |
| `REC-AOS-02` | AVENOX/AOS explicit human approval wording | `RECOVERED` | Same blueprint | Context only. |
| `REC-CONSTRAINT-01` | Native Windows, .NET 10 LTS/WPF, ₹0, remote-only, no local models/weights, no paid fallback, OmniRoute untouched, Owner authority, default deny, permission-controlled tools, persistent memory, multi-agent, secure logging/audit/backups | `CONFIRMED` | Owner request v1 + `CONSTRAINTS.md` blob `57f9cb26…` | Preserved as boundary; not re-asked. |
| `REC-M2-COMP-01` | OwnerAuthorityGuard spec | `PROPOSED` | `SECURITY-ARCHITECTURE.md` v1.1 | Requires Owner review. |
| `REC-M2-COMP-02` | PolicyDecisionEngine spec | `PROPOSED` | `SECURITY-ARCHITECTURE.md` v1.1 | Requires Owner review. |
| `REC-M2-COMP-03` | OwnerApprovalService spec | `PROPOSED` | `SECURITY-ARCHITECTURE.md` v1.1 | Requires Owner review. |
| `REC-M2-COMP-04` | Parameter-hashing infrastructure spec | `PROPOSED` | `SECURITY-ARCHITECTURE.md` v1.1 | Requires Owner review. |
| `REC-M2-COMP-05` | AuditLedger spec | `PROPOSED` | `SECURITY-ARCHITECTURE.md` v1.1 | Requires Owner review. |
| `REC-M2-COMP-06` | Windows Security Vault spec | `PROPOSED` | `SECURITY-ARCHITECTURE.md` v1.1 | Requires Owner review; no third-party vault dependency proposed. |
| `REC-M2-TEST-01` | Threat model, CI scope, acceptance criteria | `PROPOSED` | `SECURITY-THREAT-MODEL.md`, `M2-ACCEPTANCE-CRITERIA.md` | Requires Owner review. |
| `REC-M2-GRAPH-01` | Component/module dependency graph | `PROPOSED` | `M2-DEPENDENCY-GRAPH.md` | Preserves current project references; future module proposed only. |
| `REC-D-M1-06` | M1-closure-only RAM deviation | `CONFIRMED` | `DECISION_LEDGER.md`, local modified blob `be7efb3…` | Not extended to M2 or later; no signature invented. |
| `REC-M2-BUILD` | Explicit M2 implementation authorization | `UNRESOLVED` | Current request states specification development only | Implementation blocked. |
