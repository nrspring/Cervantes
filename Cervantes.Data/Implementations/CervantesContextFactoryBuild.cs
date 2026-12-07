using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Cervantes.Data.Support.Constants;

namespace Cervantes.Data.Implementations;

public class CervantesContextFactoryBuild : IDesignTimeDbContextFactory<CervantesContext>
{
    public CervantesContext CreateDbContext(string[] args)
    {
        // SQLite creates the file but not its folder, which `dotnet ef database update` needs on first run.
        Directory.CreateDirectory(Path.GetDirectoryName(DatabaseConstants.DB_FILE_PATH)!);

        var optionsBuilder = new DbContextOptionsBuilder<CervantesContext>();
        optionsBuilder.UseSqlite(DatabaseConstants.DB_CONNECTION_STRING);
        return new CervantesContext(optionsBuilder.Options);
    }
}
