using Cervantes.Services.Support;

namespace Cervantes.Services.Database.Interfaces;

public interface IDatabaseService
{
    /// <summary>
    /// Creates the database at <paramref name="databasePath"/> if there is none, and applies any migrations it is
    /// missing. An existing database is backed up before it is updated, and is not updated if the backup fails.
    /// A file that is not a Cervantes database, or is from a newer version, is refused. The folder must already exist.
    /// </summary>
    OperationResult CreateOrUpdate(string databasePath);
}
