# Owner decision register — v1.1.1

> `PROPOSED` review items only; do not restate any confirmed selection. H1–H4 were directly opened/materialized and SHA-256 hashed on 2026-12-17; see `SOURCE-AND-PROVENANCE-REGISTER.md`. This closes the prior request to make those four sources accessible for byte-level review. It does not attest authorship or original creation metadata.

## Historical and evidence questions (`UNRESOLVED`)

1. Original U-8 canonical content, source, scope, rationale and relationship to U-8R remain unresolved; never merge the two. Supply exact original U-8 text if it exists.
2. Full original U-6 question wording and alternative sets remain unavailable. The fourteen selections and recorded meanings have been reconciled from H1/H3/H4; do not re-ask those selections. The full specialist roster, role assignments, personality parameters and avatar/HQ implementation details must not be inferred from proposed material.
3. Complete original U-7 chronology and exact question/alternative mapping remain unresolved. H1 §3.7 supplies distinct A–D memory directions/selections; H4 §5.1 supplies the U-7-E memory-identity question and A–E options. Do not infer a letter for U-7-A/B/D or impose a precedence order between privacy, permanent archive, deletion and retention.
4. Full original U-8R question wording and alternatives remain unresolved except the reported U-8R.6 alternatives. U-8R.5 custom privacy/security follow-up was explicitly not completed; determine its policy without changing selection E.
5. Verbatim historical clauses and full source versions for ADR-AUTH-001–003 remain unavailable in the recovered files. Their confirmed selection labels and recorded meanings remain preserved; do not reselect them.

## 
## Memory design reconciliation (`UNRESOLVED`)

Clarify how permanent conversation archival coexists with asking before storing sensitive/personal information and with review, correction, deletion, retention, backup and recovery controls. Determine sensitivity classification, consent workflow, storage and encryption mechanisms and retention policies without changing the five recorded decisions.

## Design decisions requiring review (`PROPOSED` / `UNRESOLVED`)

6. MFA factors, enrollment, recovery and fallback; device identity/trust and remote revocation; Windows isolation mechanism; encryption algorithms, key management and recovery; security-notification sensitivity, coverage and controls.
7. Complete AERON application-data backup boundaries versus exclusion/protection of credentials and secrets; Drive account/folder permissions, per-operation G2/G4 approvals, retention, integrity, restoration, protected-key recovery and ₹0 quota. Historical 5 TB / ~1% is not current verification. Proposed pre-upload encryption, separate key management, integrity verification and controlled restoration are not separately confirmed historical decisions.
8. Approve/revise the exact-operation binding separate from display redaction, independently protected audit checkpoint or equivalent, and revocation/irreversible-action execution boundary. Define failure and recovery behavior; no promise of reversing an already-started side effect.
9. Review proposed component specs, threat model, dependency graph and acceptance criteria, including how Core-led routine governance and shared authority operate under Owner supremacy without self-elevation. Do not rewrite U-8R.2/.15 or ADR selections.
10. Review and explicitly approve the v1.1.1 specification lock only after evidence and decisions are reconciled. Existing U-8R authoritative-specification gate remains in force unless explicitly reconciled by the Owner. Separate explicit `M2 BUILD` authorization is needed later; this request does not authorize implementation.
