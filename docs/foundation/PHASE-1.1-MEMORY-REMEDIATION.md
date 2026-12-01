# Phase 1.1 memory remediation

- Secret facts are excluded from fact lookup, search and browsing, including pagination counts. Event and chunk browse results also exclude secret rows, matching the store contract. Storage and deletion are not encryption or secure erasure.
- The chunk FTS5 index tracks live rows through insert, update, soft delete, restoration and physical delete. Existing legacy indexes are replaced and rebuilt transactionally from non-deleted rows on initialization. Upserts use updates so replacement cannot leave stale terms. SQLite deleted content and backups may still retain data; this is not forensic erasure.
- The pre-migration SQLite backup is exercised by restoring a synthetic snapshot to a separate database, checking integrity, data and schema version. A separate synthetic memory snapshot round trip checks restored facts and FTS integrity. These tests validate SQLite backup mechanics only; it is not a production memory recovery implementation, encryption, key recovery, or an operational restore procedure.

D2-10 remains unresolved. Production persistent memory remains disabled; Phase 1 continues to permit only disabled or ephemeral operation.
