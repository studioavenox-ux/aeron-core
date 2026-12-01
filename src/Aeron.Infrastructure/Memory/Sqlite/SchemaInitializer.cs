// Adapted from Sir Thaddeus (https://github.com/raydeStar/sir-thaddeus),
// Copyright the Sir Thaddeus authors, licensed under the Apache License 2.0
// (commit 845b50c). Modified for AERON. See THIRD_PARTY_NOTICES.md.

using Microsoft.Data.Sqlite;

namespace Aeron.Infrastructure.Memory.Sqlite;

/// <summary>
/// Creates the memory database tables if they don't exist.
/// Idempotent — safe to call on every startup.
/// </summary>
public static class SchemaInitializer
{
    // Each statement is executed individually because SQLite's
    // command processor is more reliable with single statements.
    private static readonly string[] Statements =
    [
        // ── Structured facts ─────────────────────────────────────────
        """
        CREATE TABLE IF NOT EXISTS memory_facts (
            memory_id   TEXT PRIMARY KEY,
            profile_id  TEXT,
            subject     TEXT NOT NULL,
            predicate   TEXT NOT NULL,
            object      TEXT NOT NULL,
            confidence  REAL NOT NULL DEFAULT 1.0,
            weight      REAL NOT NULL DEFAULT 0.65,
            sensitivity TEXT NOT NULL DEFAULT 'public',
            source_turn_id TEXT,
            source_hash    TEXT,
            dedupe_key     TEXT,
            origin         TEXT,
            created_at  TEXT NOT NULL,
            updated_at  TEXT NOT NULL,
            source_ref  TEXT,
            is_deleted  INTEGER NOT NULL DEFAULT 0,
            embedding   BLOB,
            embedding_model TEXT,
            embedding_dims INTEGER
        )
        """,

        // ── Structured events ────────────────────────────────────────
        """
        CREATE TABLE IF NOT EXISTS memory_events (
            event_id    TEXT PRIMARY KEY,
            profile_id  TEXT,
            type        TEXT NOT NULL,
            title       TEXT NOT NULL,
            summary     TEXT,
            when_iso    TEXT,
            confidence  REAL NOT NULL DEFAULT 1.0,
            weight      REAL NOT NULL DEFAULT 0.65,
            sensitivity TEXT NOT NULL DEFAULT 'public',
            source_turn_id TEXT,
            source_hash    TEXT,
            dedupe_key     TEXT,
            origin         TEXT,
            created_at  TEXT NOT NULL,
            updated_at  TEXT NOT NULL,
            source_ref  TEXT,
            is_deleted  INTEGER NOT NULL DEFAULT 0,
            embedding   BLOB,
            embedding_model TEXT,
            embedding_dims INTEGER
        )
        """,

        // ── Chunks (conversation / document fragments) ───────────────
        """
        CREATE TABLE IF NOT EXISTS memory_chunks (
            chunk_id    TEXT PRIMARY KEY,
            source_type TEXT NOT NULL DEFAULT 'doc',
            source_ref  TEXT,
            text        TEXT NOT NULL,
            when_iso    TEXT,
            sensitivity TEXT NOT NULL DEFAULT 'public',
            is_deleted  INTEGER NOT NULL DEFAULT 0,
            embedding   BLOB,
            embedding_model TEXT,
            embedding_dims INTEGER
        )
        """,

        // ── Profile Cards ────────────────────────────────────────────
        // Lightweight identity cards for the user ("me") and other
        // people they mention (wife, son, coworker, etc.).
        // profile_json holds the structured fields as a JSON blob so
        // the schema doesn't need a migration for every new field.
        """
        CREATE TABLE IF NOT EXISTS profile_cards (
            profile_id    TEXT PRIMARY KEY,
            kind          TEXT NOT NULL DEFAULT 'user',
            display_name  TEXT NOT NULL,
            relationship  TEXT,
            aliases       TEXT,
            profile_json  TEXT NOT NULL DEFAULT '{}',
            updated_at    TEXT NOT NULL,
            is_deleted    INTEGER NOT NULL DEFAULT 0
        )
        """,

        // ── Memory Nuggets ───────────────────────────────────────────
        // Short, atomic, composable personal facts:
        //   "User often asks for help with math homework."
        //   "User prefers blunt, practical feedback."
        //
        // Retrieved by tag + score, not free-text search. Scored via
        // pin_level, weight, recency, and use_count — no embeddings
        // required in V1.
        """
        CREATE TABLE IF NOT EXISTS memory_nuggets (
            nugget_id     TEXT PRIMARY KEY,
            text          TEXT NOT NULL,
            tags          TEXT,
            weight        REAL NOT NULL DEFAULT 0.65,
            pin_level     INTEGER NOT NULL DEFAULT 0,
            sensitivity   TEXT NOT NULL DEFAULT 'low',
            source_turn_id TEXT,
            source_hash    TEXT,
            dedupe_key     TEXT,
            origin         TEXT,
            use_count     INTEGER NOT NULL DEFAULT 0,
            last_used_at  TEXT,
            created_at    TEXT NOT NULL,
            updated_at    TEXT NOT NULL,
            is_deleted    INTEGER NOT NULL DEFAULT 0,
            embedding     BLOB,
            embedding_model TEXT,
            embedding_dims  INTEGER,
            chunk_citation TEXT
        )
        """
    ];

    // ── Post-Migration Indexes ────────────────────────────────────────
    // These depend on columns that may not exist until Migrations run,
    // so they must execute AFTER the migration loop.
    private static readonly string[] PostMigrationStatements =
    [
        "CREATE UNIQUE INDEX IF NOT EXISTS idx_memory_facts_dedupe ON memory_facts(dedupe_key) WHERE dedupe_key IS NOT NULL",
        "CREATE UNIQUE INDEX IF NOT EXISTS idx_memory_events_dedupe ON memory_events(dedupe_key) WHERE dedupe_key IS NOT NULL",
        "CREATE UNIQUE INDEX IF NOT EXISTS idx_memory_nuggets_dedupe ON memory_nuggets(dedupe_key) WHERE dedupe_key IS NOT NULL"
    ];

    // ── Migrations ────────────────────────────────────────────────────
    // ALTER TABLE statements to add columns to existing databases.
    // Each is wrapped in a try/catch because SQLite throws if the
    // column already exists and there is no IF NOT EXISTS for ALTER.
    private static readonly string[] Migrations =
    [
        "ALTER TABLE memory_facts ADD COLUMN profile_id TEXT",
        "ALTER TABLE memory_events ADD COLUMN profile_id TEXT",
        "ALTER TABLE memory_facts ADD COLUMN weight REAL NOT NULL DEFAULT 0.65",
        "ALTER TABLE memory_facts ADD COLUMN source_turn_id TEXT",
        "ALTER TABLE memory_facts ADD COLUMN source_hash TEXT",
        "ALTER TABLE memory_facts ADD COLUMN dedupe_key TEXT",
        "ALTER TABLE memory_facts ADD COLUMN origin TEXT",

        "ALTER TABLE memory_events ADD COLUMN weight REAL NOT NULL DEFAULT 0.65",
        "ALTER TABLE memory_events ADD COLUMN source_turn_id TEXT",
        "ALTER TABLE memory_events ADD COLUMN source_hash TEXT",
        "ALTER TABLE memory_events ADD COLUMN dedupe_key TEXT",
        "ALTER TABLE memory_events ADD COLUMN origin TEXT",
        "ALTER TABLE memory_events ADD COLUMN created_at TEXT NOT NULL DEFAULT ''",
        "ALTER TABLE memory_events ADD COLUMN updated_at TEXT NOT NULL DEFAULT ''",

        "ALTER TABLE memory_nuggets ADD COLUMN source_turn_id TEXT",
        "ALTER TABLE memory_nuggets ADD COLUMN source_hash TEXT",
        "ALTER TABLE memory_nuggets ADD COLUMN dedupe_key TEXT",
        "ALTER TABLE memory_nuggets ADD COLUMN origin TEXT",
        "ALTER TABLE memory_nuggets ADD COLUMN updated_at TEXT NOT NULL DEFAULT ''",
        "ALTER TABLE memory_nuggets ADD COLUMN chunk_citation TEXT",

        // Embeddings
        "ALTER TABLE memory_facts ADD COLUMN embedding BLOB",
        "ALTER TABLE memory_facts ADD COLUMN embedding_model TEXT",
        "ALTER TABLE memory_facts ADD COLUMN embedding_dims INTEGER",

        "ALTER TABLE memory_events ADD COLUMN embedding BLOB",
        "ALTER TABLE memory_events ADD COLUMN embedding_model TEXT",
        "ALTER TABLE memory_events ADD COLUMN embedding_dims INTEGER",

        "ALTER TABLE memory_chunks ADD COLUMN embedding_model TEXT",
        "ALTER TABLE memory_chunks ADD COLUMN embedding_dims INTEGER",

        "ALTER TABLE memory_nuggets ADD COLUMN embedding_model TEXT",
        "ALTER TABLE memory_nuggets ADD COLUMN embedding_dims INTEGER"
    ];

    // AERON document metadata. Chunks for a document live in memory_chunks; this table
    // holds the document-level record (title, digest, size, chunk count, ingest time).
    private static readonly string[] DocumentStatements =
    [
        """
        CREATE TABLE IF NOT EXISTS memory_documents (
            document_id     TEXT PRIMARY KEY,
            title           TEXT NOT NULL,
            media_type      TEXT NOT NULL,
            sha256          TEXT NOT NULL,
            byte_length     INTEGER NOT NULL,
            chunk_count     INTEGER NOT NULL,
            ingested_at_utc TEXT NOT NULL
        )
        """,
        "CREATE INDEX IF NOT EXISTS idx_memory_documents_ingested ON memory_documents(ingested_at_utc)"
    ];

    /// <summary>
    /// Ensures all required tables and indexes exist in the database.
    /// Also runs forward-only migrations for schema evolution.
    /// </summary>
    public static async Task InitializeAsync(
        SqliteConnection connection, CancellationToken ct = default)
    {
        // Create tables / indexes / triggers
        foreach (var sql in Statements.Concat(DocumentStatements))
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await EnsureChunkIndexAsync(connection, ct);

        // Apply migrations (idempotent — ignores "duplicate column" errors)
        foreach (var migration in Migrations)
        {
            try
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = migration;
                await cmd.ExecuteNonQueryAsync(ct);
            }
            catch (SqliteException)
            {
                // Column already exists — expected for repeat startups
            }
        }

        // Create indexes that depend on migrated columns
        foreach (var sql in PostMigrationStatements)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
    // Upgrade the old external-content index atomically; the filtered view ensures
    // rebuild and integrity-check agree with the live (non-deleted) rows.
    private static async Task EnsureChunkIndexAsync(SqliteConnection connection, CancellationToken ct)
    {
        await using var transaction = await connection.BeginTransactionAsync(ct);
        using var check = connection.CreateCommand();
        check.Transaction = (SqliteTransaction)transaction;
        check.CommandText = "SELECT sql FROM sqlite_master WHERE type='table' AND name='memory_chunks_fts'";
        var existing = (string?)await check.ExecuteScalarAsync(ct);
        if (existing is null || !existing.Contains("memory_chunks_fts_content", StringComparison.Ordinal))
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = (SqliteTransaction)transaction;
            cmd.CommandText = """
                DROP TRIGGER IF EXISTS memory_chunks_ai;
                DROP TRIGGER IF EXISTS memory_chunks_ad;
                DROP TRIGGER IF EXISTS memory_chunks_au;
                DROP TABLE IF EXISTS memory_chunks_fts;
                CREATE VIEW IF NOT EXISTS memory_chunks_fts_content AS
                    SELECT rowid, text FROM memory_chunks WHERE is_deleted = 0;
                CREATE VIRTUAL TABLE memory_chunks_fts USING fts5(
                    text, content='memory_chunks_fts_content', content_rowid='rowid');
                CREATE TRIGGER memory_chunks_ai AFTER INSERT ON memory_chunks WHEN new.is_deleted = 0 BEGIN
                    INSERT INTO memory_chunks_fts(rowid, text) VALUES (new.rowid, new.text);
                END;
                CREATE TRIGGER memory_chunks_ad AFTER DELETE ON memory_chunks WHEN old.is_deleted = 0 BEGIN
                    INSERT INTO memory_chunks_fts(memory_chunks_fts, rowid, text) VALUES ('delete', old.rowid, old.text);
                END;
                CREATE TRIGGER memory_chunks_au AFTER UPDATE ON memory_chunks BEGIN
                    INSERT INTO memory_chunks_fts(memory_chunks_fts, rowid, text)
                        SELECT 'delete', old.rowid, old.text WHERE old.is_deleted = 0;
                    INSERT INTO memory_chunks_fts(rowid, text)
                        SELECT new.rowid, new.text WHERE new.is_deleted = 0;
                END;
                INSERT INTO memory_chunks_fts(memory_chunks_fts) VALUES ('rebuild');
                """;
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }

}
