using Microsoft.Data.Sqlite;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class SqliteBackupRestorerTests
{
    private static async Task<string> CreateProductionBackupAsync(TempSandbox sandbox)
    {
        var factory = new SqliteConnectionFactory(sandbox.Paths);
        var builtIn = SqliteMigrationRunner.LoadBuiltInMigrations();
        Assert.Equal(1, await new SqliteMigrationRunner(factory).MigrateAsync());
        await using (var connection = await factory.OpenConnectionAsync())
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "INSERT INTO app_instance_meta(key,value,updated_at_utc) VALUES('fixture','backup-value','2026-01-01T00:00:00Z')";
            await command.ExecuteNonQueryAsync();
        }
        var broken = new List<SqliteMigration>(builtIn) { new(2, "broken", "INVALID SQL;") };
        await Assert.ThrowsAsync<SqliteException>(() => new SqliteMigrationRunner(factory, migrationsOverride: broken).MigrateAsync());
        var backup = Assert.Single(Directory.GetFiles(sandbox.Paths.BackupsDirectory, "*.db"));
        await using (var connection = await factory.OpenConnectionAsync())
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "UPDATE app_instance_meta SET value='destination-value' WHERE key='fixture'";
            await command.ExecuteNonQueryAsync();
        }
        return backup;
    }

    [Fact]
    public async Task RestoresActualPreMigrationBackupWithExpectedContents()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var sandbox = new TempSandbox();
        var backup = await CreateProductionBackupAsync(sandbox);
        var factory = new SqliteConnectionFactory(sandbox.Paths);
        await new SqliteBackupRestorer(factory).RestoreAsync(backup);
        await using var connection = await factory.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM app_instance_meta WHERE key='fixture'";
        Assert.Equal("backup-value", (string?)await command.ExecuteScalarAsync());
        command.CommandText = "SELECT MAX(version) FROM schema_migrations";
        Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
        command.CommandText = "PRAGMA integrity_check";
        Assert.Equal("ok", (string?)await command.ExecuteScalarAsync());
        Assert.Empty(Directory.GetFiles(sandbox.Paths.DataDirectory, ".aeron-restore-*"));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("empty")]
    [InlineData("truncated")]
    [InlineData("corrupt")]
    [InlineData("schema")]
    [InlineData("metadata")]
    [InlineData("column-types")]
    public async Task RejectsInvalidBackupWithoutChangingDestination(string kind)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var sandbox = new TempSandbox();
        var backup = await CreateProductionBackupAsync(sandbox);
        var invalid = Path.Combine(sandbox.Paths.BackupsDirectory, "invalid.db");
        switch (kind)
        {
            case "missing": break;
            case "empty": await File.WriteAllBytesAsync(invalid, []); break;
            case "truncated": await File.WriteAllBytesAsync(invalid, (await File.ReadAllBytesAsync(backup))[..100]); break;
            case "corrupt": await File.WriteAllTextAsync(invalid, "not a sqlite database"); break;
            case "schema":
            case "metadata":
            case "column-types":
                File.Copy(backup, invalid);
                await using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = invalid, Pooling = false }.ToString()))
                {
                    await connection.OpenAsync();
                    await using var command = connection.CreateCommand();
                    command.CommandText = kind switch
                    {
                        "schema" => "DROP TABLE lifecycle_journal",
                        "column-types" => "DROP TABLE app_instance_meta; CREATE TABLE app_instance_meta(key INTEGER, value TEXT, updated_at_utc TEXT)",
                        _ => "UPDATE schema_migrations SET checksum_sha256='invalid'"
                    };
                    await command.ExecuteNonQueryAsync();
                }
                break;
        }
        var before = await File.ReadAllBytesAsync(sandbox.Paths.DatabaseFilePath);
        await Assert.ThrowsAnyAsync<Exception>(() => new SqliteBackupRestorer(new SqliteConnectionFactory(sandbox.Paths)).RestoreAsync(invalid));
        Assert.Equal(before, await File.ReadAllBytesAsync(sandbox.Paths.DatabaseFilePath));
        Assert.Empty(Directory.GetFiles(sandbox.Paths.DataDirectory, ".aeron-restore-*"));
    }

    [Fact]
    public async Task RefusesLiveSqliteConnectionWithoutChangingDestination()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var sandbox = new TempSandbox();
        var backup = await CreateProductionBackupAsync(sandbox);
        var before = await File.ReadAllBytesAsync(sandbox.Paths.DatabaseFilePath);
        var factory = new SqliteConnectionFactory(sandbox.Paths);
        await using (var connection = await factory.OpenConnectionAsync())
        {
            await Assert.ThrowsAnyAsync<IOException>(() => new SqliteBackupRestorer(factory).RestoreAsync(backup));
        }
        Assert.Equal(before, await File.ReadAllBytesAsync(sandbox.Paths.DatabaseFilePath));
        Assert.Empty(Directory.GetFiles(sandbox.Paths.DataDirectory, ".aeron-restore-*"));
    }

    [Fact]
    public async Task RefusesExistingWalSidecarWithoutChangingDestination()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var sandbox = new TempSandbox();
        var backup = await CreateProductionBackupAsync(sandbox);
        var before = await File.ReadAllBytesAsync(sandbox.Paths.DatabaseFilePath);
        var sidecar = sandbox.Paths.DatabaseFilePath + "-wal";
        await File.WriteAllTextAsync(sidecar, "fixture");
        await Assert.ThrowsAsync<IOException>(() => new SqliteBackupRestorer(new SqliteConnectionFactory(sandbox.Paths)).RestoreAsync(backup));
        Assert.Equal(before, await File.ReadAllBytesAsync(sandbox.Paths.DatabaseFilePath));
        Assert.True(File.Exists(sidecar));
        Assert.Empty(Directory.GetFiles(sandbox.Paths.DataDirectory, ".aeron-restore-*"));
    }
}
