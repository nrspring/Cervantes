using Cervantes.Data.Support.Constants;

namespace Cervantes.App.Support.Services;

public static class DatabaseAvailability
{
    /// <summary>
    /// True when the database file can be opened for read/write. Checked up front because SQLite would
    /// otherwise silently create an empty database if the folder exists but the file does not.
    /// </summary>
    public static bool IsAvailable()
    {
        try
        {
            if (!File.Exists(DatabaseConstants.DB_FILE_PATH))
                return false;

            using var stream = new FileStream(
                DatabaseConstants.DB_FILE_PATH, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
