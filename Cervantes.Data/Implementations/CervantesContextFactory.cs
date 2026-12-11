using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Sqlite.Interfaces;

namespace Cervantes.Data.Implementations;

public class CervantesContextFactory : INrsDbContextFactory<CervantesContext>
{
    public CervantesContext CreateDbContextAsync(string connectionString)
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText =
                "PRAGMA journal_mode=WAL;" +
                "PRAGMA busy_timeout=5000;" +
                "PRAGMA synchronous=NORMAL;" +
                // EF opens no connection here (it is handed an open one), so it never turns this on itself.
                // Foreign keys and delete rules do nothing without it.
                "PRAGMA foreign_keys=ON;";
            cmd.ExecuteNonQuery();
        }

        var optionsBuilder = new DbContextOptionsBuilder<CervantesContext>();
        optionsBuilder.UseSqlite(connection, contextOwnsConnection: true);
        return new CervantesContext(optionsBuilder.Options);
    }
}
