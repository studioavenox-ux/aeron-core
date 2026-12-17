# AERON — Historical Source Recovery Record

**Review date:** 2026-12-17  
**Repository:** `studioavenox-ux/aeron-core`  
**Scope:** Direct recovery and integrity inventory for the four historical sources H1–H4 named by the M2 provenance register.  
**Change class:** Documentation evidence only.  

## Result

All four H1–H4 Library sources were opened and materialized as raw files in the current review. SHA-256 digests were computed over the exact materialized bytes. The sources establish the original U-1–U-5 questions, options and D selections; fourteen U-6 selections and meanings; four distinct U-7 memory records in H1; the U-7-E memory-identity question and A–E options in H4; and the separation of original U-8 from replacement U-8R.

This source recovery does not formally lock Season 1, authorize M2 implementation, resolve the twelve open M2 Owner decisions, or convert proposed technical controls into historical decisions.

## H1–H4 raw-file manifest

| ID | Filename | Document identity | Library version | Bytes | SHA-256 |
|---|---|---|---:|---:|---|
| H1 | `Pasted text(20261116-031230).txt` | AERON — Complete Project History & Master Development Handover (prepared 16 Nov 2026; document version not stated) | 1 | 74,478 | `b485cdb1302fef539ce1be9a9e119fc8612cc0830f8d2e991b55b29a18244983` |
| H2 | `Pasted text(20261116-041642).txt` | AERON — Complete Project Specification v1.1 | 1 | 34,864 | `6ee9fdb59e920f9be7352d58221d179aa5a35ade99619b36019655da96e80c34` |
| H3 | `Pasted text(20261116-042926).txt` | AERON — Complete Project Specification v1.3 | 1 | 31,274 | `330222223d0f151a6d3346464d14b197bb4e91b4486ddc6c63a1d26abed497e5` |
| H4 | `Pasted text(20261116-043907).txt` | AERON — Complete Project Specification v1.4 | 1 | 33,052 | `892f4728db84164fc32540df8c97410343ec587a5c77e73ee0207be2b0a4887b` |

## Decision mapping

| Decision set | Primary recovered sources | Recovery boundary |
|---|---|---|
| U-1–U-5 | H1 §§3.1–3.5; H4 §§2.1–2.5 | Original question, all five A–E options and selected D answer are recovered. H4 also records the confirmed requirements and future acceptance test for each. U-2's eight-mode list is an assistant proposal, not a separately confirmed exhaustive list. Downstream implementation and any unrecorded specification detail remain subject to review. |
| U-6 | H1 §3.6; H3 §3; H4 §3 | Fourteen selections and major recorded meanings recovered. Full original transcript/questions/options and complete specialist roster details remain incomplete. |
| U-7-A–D | H1 §3.7 | Distinct directions/selections recovered; pack-local A–D labels are not established original numbering. Original full U-7 chronology and question/option mapping remain incomplete. |
| U-7-E | H4 §5.1 | Memory-identity question, all A–E options and D selection recovered. This is not the entire original U-7 specification. |
| Original U-8 | H1 §3.8 | Explicitly unrecovered in H1. Do not substitute U-8R or ADRs. |
| U-8R | H1–H4 | Fifteen confirmed selections preserved. Full original questions/options remain incomplete except the reported U-8R.6 option set; U-8R.5 custom privacy follow-up remains undefined. |
| ADR-AUTH-001–003 | H2 and H4 §6.3 | Selection labels and recorded meanings preserved; full verbatim original clauses are not established by H1–H4. |

## H1 identity correction

The repository's canonical source register names H1 as `Pasted text(20261116-031230).txt`, the **Complete Project History & Master Development Handover**. The supplementary `Pasted text(20261116-025501).txt` file was also present as additional AERON context, but it is not the H1 source. Earlier working notes that temporarily treated `025501` as H1 are superseded by this correction.

## Integrity limits

The SHA-256 values identify the materialized byte sequences and allow later copies to be checked against these captured files. They do not establish authorship, cryptographic signature, original creation timestamp, or external document history. H1 has no stated document-version label; H2, H3 and H4 state v1.1, v1.3 and v1.4 respectively.

## Remaining Owner and governance gates

- Original U-8 is still unrecovered.
- Complete U-6 transcript and all original question/option sets remain missing.
- Complete U-7 chronology and U-7-A–D original question/option mapping remain unresolved. U-7 privacy consent, permanent archive, deletion, correction and retention still require policy reconciliation.
- U-8R.5 custom privacy/security follow-up remains undefined; U-8R original question/options remain incomplete except the reported .6 option set.
- Twelve M2 register entries remain unresolved: D2-01-T1, D2-01-T2 and D2-02 through D2-11.
- Production persistence remains disabled. The OD-8(a) hold is not an authorization to implement storage.
- Season 1 specification lock and separate M2 BUILD authorization remain outstanding.

## Change-control boundary

This record does not authorize code, runtime, database, key, backup, provider, OmniRoute, permission-policy or security-default changes. The related PR is documentation-only and must be reviewed before merge.