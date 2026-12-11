using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Data.Implementations;
using Cervantes.Data.Support.Sqlite;
using Cervantes.Services.Database.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Database.Implementations;

public class DatabaseService(INrsDbContextFactory<CervantesContext> contextFactory) : IDatabaseService
{
    private const string BACKUP_FOLDER = "Backups";
    private const string HISTORY_TABLE = "__EFMigrationsHistory";

    /// <summary>Between the database's name and the date, in a daily copy's name.</summary>
    private const string DAILY = "_daily_";

    public OperationResult CreateOrUpdate(string databasePath)
    {
        string? backupPath = null;
        try
        {
            if (File.Exists(databasePath))
            {
                // Checked before the context factory touches the file: the factory changes its journal mode, and
                // nothing may be changed in a file that is going to be refused or has yet to be backed up.
                var (applied, hasOtherTables) = Inspect(databasePath);
                var known = KnownMigrations();

                if (applied.Except(known).Any())
                    return OperationResult.Refused($"The database {databasePath} was made by a newer version of Cervantes, or by another program. It has not been changed.");

                if (applied.Count == 0 && hasOtherTables)
                    return OperationResult.Refused($"The file {databasePath} is not a Cervantes database. It has not been changed.");

                // A database with no migrations and no tables is empty, so there is nothing in it to keep.
                if (applied.Count > 0 && known.Except(applied).Any())
                    backupPath = Backup(databasePath, Path.Combine(BackupFolder(databasePath),
                        $"{Path.GetFileNameWithoutExtension(databasePath)}_{DateTime.Now:yyyy-MM-dd_HHmmss_fff}{Path.GetExtension(databasePath)}"));
            }

            using var context = contextFactory.CreateDbContextAsync(ConnectionStrings.ForFile(databasePath));

            // Migrate rather than EnsureCreated: a database made by EnsureCreated can never be migrated.
            context.Database.Migrate();
            return OperationResult.Success();
        }
        catch (Exception ex) when (ex is SqliteException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            var reason = $"Cervantes can't open the database {databasePath}: {ex.Message}";
            if (backupPath is not null)
                reason += $"\nA copy from before the update is in {backupPath}";

            return OperationResult.Refused(reason);
        }
    }

    public OperationResult BackUpDaily(string databasePath)
    {
        try
        {
            var stem = Path.GetFileNameWithoutExtension(databasePath);
            var extension = Path.GetExtension(databasePath);
            var folder = BackupFolder(databasePath);
            var today = Path.Combine(folder, $"{stem}{DAILY}{DateTime.Now:yyyy-MM-dd}{extension}");

            if (!File.Exists(today))
                Backup(databasePath, today);

            // Named by date, so newest last.
            // Windows' patterns would also match a copy's -wal and -shm files.
            foreach (var old in Directory.GetFiles(folder, $"{stem}{DAILY}*{extension}")
                         .Where(x => Path.GetExtension(x).Equals(extension, StringComparison.OrdinalIgnoreCase))
                         .OrderDescending(StringComparer.Ordinal)
                         .Skip(IDatabaseService.DailyBackupsKept))
                File.Delete(old);

            return OperationResult.Success();
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            return OperationResult.Refused($"Today's backup of your database couldn't be made: {ex.Message}");
        }
    }

    /// <summary>The migrations this version of Cervantes has. Reading them needs a context but no database file.</summary>
    private List<string> KnownMigrations()
    {
        using var context = contextFactory.CreateDbContextAsync(ConnectionStrings.ForFile(":memory:"));
        return context.Database.GetMigrations().ToList();
    }

    /// <summary>Reads which migrations a database has had, and whether it holds any tables besides EF's own.</summary>
    private static (List<string> Applied, bool HasOtherTables) Inspect(string databasePath)
    {
        using var connection = Open(databasePath, SqliteOpenMode.ReadWrite);
        using var command = connection.CreateCommand();

        var tables = new List<string>();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                tables.Add(reader.GetString(0));
        }

        var applied = new List<string>();
        if (tables.Contains(HISTORY_TABLE))
        {
            command.CommandText = $"SELECT MigrationId FROM {HISTORY_TABLE}";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                applied.Add(reader.GetString(0));
        }

        var hasOtherTables = tables.Any(x => !x.StartsWith("__EF", StringComparison.Ordinal) && !x.StartsWith("sqlite_", StringComparison.Ordinal));
        return (applied, hasOtherTables);
    }

    /// <summary>The Backups folder beside the database, made if it is not there.</summary>
    private static string BackupFolder(string databasePath)
    {
        var folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, BACKUP_FOLDER);
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>Copies the database to <paramref name="backupPath"/> and returns it.</summary>
    private static string Backup(string databasePath, string backupPath)
    {
        var partialPath = backupPath + ".partial";

        // SQLite's own backup rather than a file copy: recent changes can still be in the -wal file beside the database.
        using (var source = Open(databasePath, SqliteOpenMode.ReadWrite))
        using (var target = Open(partialPath, SqliteOpenMode.ReadWriteCreate))
        {
            source.BackupDatabase(target);

            // The copy takes the database's write-ahead log mode, and would leave -wal and -shm files beside it once
            // opened. As a single file it can be copied or opened anywhere.
            using var command = target.CreateCommand();
            command.CommandText = "PRAGMA journal_mode = DELETE";
            command.ExecuteNonQuery();
        }

        // Named as a backup only once it is complete.
        File.Move(partialPath, backupPath);
        return backupPath;
    }

    /// <summary>Not pooled, so the file is released as soon as the connection is closed.</summary>
    private static SqliteConnection Open(string databasePath, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = databasePath, Mode = mode, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }
}
