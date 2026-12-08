using System.Text.Json;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.Database.Interfaces;
using Cervantes.Services.Export.Models;
using Cervantes.Services.Interfaces;
using Cervantes.Services.Settings.Interfaces;
using Cervantes.Services.Settings.Models;
using Cervantes.Services.Support;

namespace Cervantes.Services.Settings.Implementations;

public class SettingsService(IAppConfig appConfig, IDatabaseService databaseService) : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private CervantesSettings _settings = new();

    public string? DatabaseFolder => _settings.DatabaseFolder;

    public string? DatabasePath => string.IsNullOrWhiteSpace(_settings.DatabaseFolder)
        ? null
        : Path.Combine(_settings.DatabaseFolder, DatabaseConstants.DB_FILE_NAME);

    public bool HasUsableDatabase => File.Exists(DatabasePath);

    public void Load()
    {
        try
        {
            _settings = File.Exists(appConfig.SettingsFilePath)
                ? JsonSerializer.Deserialize<CervantesSettings>(File.ReadAllText(appConfig.SettingsFilePath)) ?? new()
                : new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A damaged settings file is treated as a first run: the user is asked again.
            _settings = new();
        }
    }

    public OperationResult SetDatabaseFolder(string folder)
    {
        folder = folder.Trim();
        if (folder.Length == 0)
            return OperationResult.Refused("Choose a folder for your database.");

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(folder);
            Directory.CreateDirectory(fullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return OperationResult.Refused($"Cervantes can't use that folder: {ex.Message}");
        }

        // Only a folder whose database can actually be opened is remembered.
        var opened = databaseService.CreateOrUpdate(Path.Combine(fullPath, DatabaseConstants.DB_FILE_NAME));
        if (!opened.Succeeded)
            return opened;

        // Change only this setting and write the whole object back, so other settings survive.
        var previous = _settings.DatabaseFolder;
        _settings.DatabaseFolder = fullPath;
        var saved = Save();
        if (!saved.Succeeded)
            _settings.DatabaseFolder = previous;
        return saved;
    }

    public BookOptions BookOptions => _settings.Book?.Copy() ?? new();

    public OperationResult SaveBookOptions(BookOptions options)
    {
        _settings.Book = options.Copy();
        return Save();
    }

    /// <summary>Writes every setting to the settings file.</summary>
    private OperationResult Save()
    {
        try
        {
            Directory.CreateDirectory(appConfig.DataLocation);
            File.WriteAllText(appConfig.SettingsFilePath, JsonSerializer.Serialize(_settings, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return OperationResult.Refused($"Cervantes couldn't save its settings: {ex.Message}");
        }

        return OperationResult.Success();
    }
}
