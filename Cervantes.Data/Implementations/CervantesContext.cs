using Microsoft.EntityFrameworkCore;
using Cervantes.Data.Entities;
using Cervantes.Data.Support.Constants;
using Cervantes.Data.Support.Sqlite;

namespace Cervantes.Data.Implementations;

public class CervantesContext(DbContextOptions<CervantesContext> options) : DbContext(options)
{
    public DbSet<Story> Stories { get; set; }
    public DbSet<Draft> Drafts { get; set; }
    public DbSet<Scene> Scenes { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Rules live in the database as well as in C# validation: anything that writes around the
        // repositories (raw SQL, another tool, a future bug) still cannot store a bad row.
        modelBuilder.Entity<Story>(entity =>
        {
            entity.Property(x => x.Name).IsRequired();
            entity.Property(x => x.Status).IsRequired();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Stories_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Stories_Description", CervantesSqlRules.NullOrNotBlank("Description"));
                t.HasCheckConstraint("CK_Stories_Status", CervantesSqlRules.OneOf("Status", StoryStatusConstants.All));
                t.HasCheckConstraint("CK_Stories_Image", CervantesSqlRules.NullOrBlob("Image"));
            });
        });

        modelBuilder.Entity<Draft>(entity =>
        {
            entity.Property(x => x.Name).IsRequired();
            entity.HasOne<Story>().WithMany().HasForeignKey(x => x.StoryId).OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Drafts_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Drafts_Description", CervantesSqlRules.NullOrNotBlank("Description"));
            });
        });

        modelBuilder.Entity<Scene>(entity =>
        {
            entity.Property(x => x.Name).IsRequired();
            entity.HasOne<Draft>().WithMany().HasForeignKey(x => x.DraftId).OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Scenes_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Scenes_Description", CervantesSqlRules.NullOrNotBlank("Description"));
                t.HasCheckConstraint("CK_Scenes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
            });
        });
    }
}
