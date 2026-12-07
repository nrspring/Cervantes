namespace Cervantes.Data.Support.Constants;

public static class DatabaseConstants
{
    /// <summary>%LOCALAPPDATA%\Cervantes\Database\Cervantes.db</summary>
    public static readonly string DB_FILE_PATH = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Cervantes", "Database", "Cervantes.db");

    public static readonly string DB_CONNECTION_STRING = $"Data Source={DB_FILE_PATH}";

    /// <summary>
    /// False while there are no entities, so the app starts without a database. Set to true once the first
    /// migration has created it: startup then checks for the file.
    /// </summary>
    public static readonly bool IsDatabaseRequired = false;
}
