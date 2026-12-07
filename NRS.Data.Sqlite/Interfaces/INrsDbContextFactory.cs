using Microsoft.EntityFrameworkCore;

namespace NRS.Data.Sqlite.Interfaces;

public interface INrsDbContextFactory<TDbContext> where TDbContext : DbContext
{
    TDbContext CreateDbContextAsync(string connectionString);
}
