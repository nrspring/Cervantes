using Cervantes.Services.Export.Models;

namespace Cervantes.Services.Settings.Models;

public class CervantesSettings
{
    /// <summary>The folder the database is in. Null until the user has chosen one.</summary>
    public string? DatabaseFolder { get; set; }

    /// <summary>How the last PDF was set. Null until one has been looked at.</summary>
    public BookOptions? Book { get; set; }
}
