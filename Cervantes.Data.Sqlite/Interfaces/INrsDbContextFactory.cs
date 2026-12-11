using Microsoft.EntityFrameworkCore;

namespace Cervantes.Data.Sqlite.Interfaces;

public interface INrsDbContextFactory<TDbContext> where TDbContext : DbContext
{
    TDbContext CreateDbContextAsync(string connectionString);
}
