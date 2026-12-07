using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Cervantes.Data.Implementations;

/// <summary>
/// Used by <c>dotnet ef</c> to build the model when adding a migration. It has no real database: the app applies
/// migrations to the user's own when it starts.
/// </summary>
public class CervantesContextFactoryBuild : IDesignTimeDbContextFactory<CervantesContext>
{
    public CervantesContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CervantesContext>();
        optionsBuilder.UseSqlite("Data Source=:memory:");
        return new CervantesContext(optionsBuilder.Options);
    }
}
