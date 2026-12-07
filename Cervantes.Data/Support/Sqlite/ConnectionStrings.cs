using Microsoft.Data.Sqlite;

namespace Cervantes.Data.Support.Sqlite;

public static class ConnectionStrings
{
    /// <summary>Built rather than concatenated, so a path containing ';' or quotes still works.</summary>
    public static string ForFile(string databasePath) =>
        new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
}
