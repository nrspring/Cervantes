using Cervantes.Services.Export.Models;
using Cervantes.Services.Support;

namespace Cervantes.Services.Settings.Interfaces;

public interface ISettingsService
{
    /// <summary>The folder the database is in, or null if none has been chosen yet.</summary>
    string? DatabaseFolder { get; }

    /// <summary>The database file inside <see cref="DatabaseFolder"/>, or null if none has been chosen yet.</summary>
    string? DatabasePath { get; }

    /// <summary>True when a folder is chosen and the database is still in it.</summary>
    bool HasUsableDatabase { get; }

    /// <summary>Reads the settings file. A missing or unreadable file means no settings yet.</summary>
    void Load();

    /// <summary>
    /// Keeps the database in <paramref name="folder"/> and remembers it. The folder is created if needed, and so
    /// is the database: one that is already there is used as it is.
    /// </summary>
    OperationResult SetDatabaseFolder(string folder);

    /// <summary>A copy of how the last PDF was set, or the usual way if none has been.</summary>
    BookOptions BookOptions { get; }

    /// <summary>Remembers how a PDF was set.</summary>
    OperationResult SaveBookOptions(BookOptions options);
}
