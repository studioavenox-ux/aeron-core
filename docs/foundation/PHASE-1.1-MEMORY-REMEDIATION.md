# Phase 1.1 memory remediation

- Secret facts are excluded from fact lookup, search and browsing, including pagination counts. Event and chunk browse results also exclude secret rows, matching the store contract. Storage and deletion are not encryption or secure erasure.
- The chunk FTS5 index tracks live rows through insert, update, soft delete, restoration and physical delete. Existing legacy indexes are replaced and rebuilt transactionally from non-deleted rows on initialization. Upserts use updates so replacement cannot leave stale terms. SQLite deleted content and backups may still retain data; this is not forensic erasure.
- The pre-migration SQLite backup is exercised by restoring a synthetic snapshot to a separate database, checking integrity, data and schema version. A separate synthetic memory snapshot round trip checks restored facts and FTS integrity. These tests validate SQLite backup mechanics only; it is not a production memory recovery implementation, encryption, key recovery, or an operational restore procedure.

D2-10 remains unresolved. Production persistent memory remains disabled; Phase 1 continues to permit only disabled or ephemeral operation.

## Revision 2: Foundation restore

`SqliteBackupRestorer` is an explicit offline Windows-only operation for the existing **plaintext Foundation** `aeron_core.db` pre-migration backups, not memory or the SQLite3MC/SQLCipher spike. It requires an existing destination, no open database connections, and no WAL/SHM/journal sidecars. It stages in the same secured data directory, validates SQLite integrity, Foundation column names/types/constraints, index, and known migration metadata while excluding stage writes, then uses Windows file-sharing exclusion and same-volume replacement. Validation or lock failures leave the destination untouched. A backup is not authenticated: integrity and schema checks do not establish provenance or prevent intentional tampering by an actor able to alter the snapshot. This operation is not wired into startup or a user interface; an operator must stop AERON and resolve sidecars safely before use. No key or encrypted backup support is added.

Logical deletion and FTS term removal do not guarantee physical erasure. SQLite historical pages, WALs and old backups may retain content. Nugget sensitivity access is a separate security follow-up requiring Owner review; this revision does not redesign nuggets.

**Open restore race:** Windows replacement requires releasing the stage validation handle before `File.Replace`. A same-user process with access to the data directory could change or replace the staged file in that interval. The protected directory limits exposure but does not eliminate this race. Do not treat this restore path as ready for operational use until independently reviewed and corrected.
