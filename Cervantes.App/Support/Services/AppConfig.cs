using Cervantes.Services.Interfaces;

namespace Cervantes.App.Support.Services;

public class AppConfig : IAppConfig
{
    /// <summary>Set this environment variable to keep Cervantes's settings somewhere else, such as for a test copy.</summary>
    public const string DataLocationVariable = "CERVANTES_DATA_DIR";

    public string DataLocation { get; } = Environment.GetEnvironmentVariable(DataLocationVariable) is { Length: > 0 } custom
        ? custom
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cervantes");

    public string SettingsFilePath => Path.Combine(DataLocation, "settings.json");

    // Documents rather than AppData: the database is the user's own data, so it belongs where they
    // expect to find and back it up.
    public string SuggestedDatabaseFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Cervantes");
}
