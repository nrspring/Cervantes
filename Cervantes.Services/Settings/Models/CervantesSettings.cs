namespace Cervantes.Services.Settings.Models;

public class CervantesSettings
{
    /// <summary>The folder the database is in. Null until the user has chosen one.</summary>
    public string? DatabaseFolder { get; set; }
}
