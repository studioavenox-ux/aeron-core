# Phase 1.1: F-1 and F-2 remediation

- Fact lookup, search and browsing exclude Secret sensitivity case-insensitively, including legacy case variants. Event and chunk search and browse apply the same restriction. Browse results are unranked; the Secret exclusion applies to items and counts.
- The chunk FTS5 index tracks live rows through insert, update, soft delete, undelete and physical row deletion. Legacy indexes are rebuilt transactionally from non-deleted rows. Regression tests inspect FTS vocabulary and integrity, including reset and migration failure rollback.
- Logical deletion and FTS index removal do not guarantee physical erasure. SQLite historical pages, WALs and backups may retain content.

## F-3: production restoration deferred

Backup generation and backup restoration are separate capabilities. The existing plaintext Foundation pre-migration backup generation is unchanged. A production restore lifecycle is unsupported; no restoration safety guarantee is claimed. The previous experimental staging and replacement design had an unresolved validation-to-replacement race and has been removed. **Do not restore databases using that unverified path.** A new restoration architecture requires a separate design and security review before implementation or operational use.

D2-10 remains UNRESOLVED; D2-11 is now an open register entry (`UNRESOLVED`, opened 2026-12-05 under R0) with no Owner decision recorded. Production persistent memory remains disabled. Nugget sensitivity access is a separate security follow-up requiring Owner review.
