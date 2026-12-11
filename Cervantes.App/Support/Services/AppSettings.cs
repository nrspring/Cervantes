using Cervantes.Data.Sqlite.Interfaces;
using Cervantes.Data.Support.Sqlite;
using Cervantes.Services.Settings.Interfaces;

namespace Cervantes.App.Support.Services;

/// <summary>What the repositories connect to: the database in the folder the user chose.</summary>
public class AppSettings(ISettingsService settingsService) : IDbSettings
{
    public string ConnectionString => ConnectionStrings.ForFile(settingsService.DatabasePath
        ?? throw new InvalidOperationException("No database folder has been chosen yet."));
}
