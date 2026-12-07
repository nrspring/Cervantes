namespace Cervantes.Services.Interfaces;

public interface IAppConfig
{
    /// <summary>The folder Cervantes keeps its own settings in. Not where the database goes.</summary>
    string DataLocation { get; }

    /// <summary>The settings file inside <see cref="DataLocation"/>.</summary>
    string SettingsFilePath { get; }

    /// <summary>Where to offer to keep the database the first time Cervantes runs.</summary>
    string SuggestedDatabaseFolder { get; }
}
