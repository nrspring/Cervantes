using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Cervantes.Data.Entities;
using Cervantes.Data.Support.Constants;
using Cervantes.Data.Support.Sqlite;

namespace Cervantes.Data.Implementations;

public class CervantesContext(DbContextOptions<CervantesContext> options) : DbContext(options)
{
    public DbSet<Story> Stories { get; set; }
    public DbSet<Draft> Drafts { get; set; }
    public DbSet<Scene> Scenes { get; set; }
    public DbSet<SceneLink> SceneLinks { get; set; }
    public DbSet<Character> Characters { get; set; }
    public DbSet<CharacterLink> CharacterLinks { get; set; }
    public DbSet<Chapter> Chapters { get; set; }
    public DbSet<ChapterLink> ChapterLinks { get; set; }
    public DbSet<SceneChapterLink> SceneChapterLinks { get; set; }
    public DbSet<StartNode> StartNodes { get; set; }
    public DbSet<Note> Notes { get; set; }
    public DbSet<NoteLink> NoteLinks { get; set; }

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
            CopiedFrom<Scene>(entity, x => x.SourceSceneId);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Scenes_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Scenes_Description", CervantesSqlRules.NullOrNotBlank("Description"));
                t.HasCheckConstraint("CK_Scenes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
            });
        });

        modelBuilder.Entity<SceneLink>(entity =>
        {
            entity.HasOne<Scene>().WithMany().HasForeignKey(x => x.FromSceneId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Scene>().WithMany().HasForeignKey(x => x.ToSceneId).OnDelete(DeleteBehavior.Cascade);

            // One arrow each way between two scenes, at most.
            entity.HasIndex(x => new { x.FromSceneId, x.ToSceneId }).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SceneLinks_Ends", "\"FromSceneId\" <> \"ToSceneId\"");
                t.HasCheckConstraint("CK_SceneLinks_FromAnchor", Anchor("FromAnchor"));
                t.HasCheckConstraint("CK_SceneLinks_ToAnchor", Anchor("ToAnchor"));
            });
        });

        modelBuilder.Entity<Character>(entity =>
        {
            entity.Property(x => x.Name).IsRequired();
            entity.HasOne<Draft>().WithMany().HasForeignKey(x => x.DraftId).OnDelete(DeleteBehavior.Cascade);
            CopiedFrom<Character>(entity, x => x.SourceCharacterId);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Characters_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Characters_PhysicalDescription", CervantesSqlRules.NullOrNotBlank("PhysicalDescription"));
                t.HasCheckConstraint("CK_Characters_SpeakingStyle", CervantesSqlRules.NullOrNotBlank("SpeakingStyle"));
                t.HasCheckConstraint("CK_Characters_Mannerisms", CervantesSqlRules.NullOrNotBlank("Mannerisms"));
                t.HasCheckConstraint("CK_Characters_Arc", CervantesSqlRules.NullOrNotBlank("Arc"));
                t.HasCheckConstraint("CK_Characters_Miscellaneous", CervantesSqlRules.NullOrNotBlank("Miscellaneous"));
                t.HasCheckConstraint("CK_Characters_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
            });
        });

        modelBuilder.Entity<CharacterLink>(entity =>
        {
            entity.HasOne<Character>().WithMany().HasForeignKey(x => x.CharacterId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Scene>().WithMany().HasForeignKey(x => x.SceneId).OnDelete(DeleteBehavior.Cascade);

            // A character is joined to a scene once, at most.
            entity.HasIndex(x => new { x.CharacterId, x.SceneId }).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CharacterLinks_FromAnchor", Anchor("FromAnchor"));
                t.HasCheckConstraint("CK_CharacterLinks_ToAnchor", Anchor("ToAnchor"));
            });
        });

        modelBuilder.Entity<Chapter>(entity =>
        {
            entity.Property(x => x.Name).IsRequired();
            entity.HasOne<Draft>().WithMany().HasForeignKey(x => x.DraftId).OnDelete(DeleteBehavior.Cascade);
            CopiedFrom<Chapter>(entity, x => x.SourceChapterId);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Chapters_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Chapters_Text", CervantesSqlRules.NullOrNotBlank("Text"));
                t.HasCheckConstraint("CK_Chapters_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
            });
        });

        modelBuilder.Entity<ChapterLink>(entity =>
        {
            entity.HasOne<Chapter>().WithMany().HasForeignKey(x => x.FromChapterId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ToChapterId).OnDelete(DeleteBehavior.Cascade);

            // One arrow each way between two chapters, at most.
            entity.HasIndex(x => new { x.FromChapterId, x.ToChapterId }).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_ChapterLinks_Ends", "\"FromChapterId\" <> \"ToChapterId\"");
                t.HasCheckConstraint("CK_ChapterLinks_FromAnchor", Anchor("FromAnchor"));
                t.HasCheckConstraint("CK_ChapterLinks_ToAnchor", Anchor("ToAnchor"));
            });
        });

        modelBuilder.Entity<SceneChapterLink>(entity =>
        {
            entity.HasOne<Scene>().WithMany().HasForeignKey(x => x.SceneId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId).OnDelete(DeleteBehavior.Cascade);

            // A scene is joined to a chapter once, at most.
            entity.HasIndex(x => new { x.SceneId, x.ChapterId }).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SceneChapterLinks_FromAnchor", Anchor("FromAnchor"));
                t.HasCheckConstraint("CK_SceneChapterLinks_ToAnchor", Anchor("ToAnchor"));
            });
        });

        modelBuilder.Entity<StartNode>(entity =>
        {
            entity.HasOne<Draft>().WithMany().HasForeignKey(x => x.DraftId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId).OnDelete(DeleteBehavior.SetNull);

            // A draft begins in one place.
            entity.HasIndex(x => x.DraftId).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_StartNodes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                t.HasCheckConstraint("CK_StartNodes_FromAnchor", Anchor("FromAnchor"));
                t.HasCheckConstraint("CK_StartNodes_ToAnchor", Anchor("ToAnchor"));
            });
        });

        modelBuilder.Entity<Note>(entity =>
        {
            entity.Property(x => x.Name).IsRequired();
            entity.HasOne<Draft>().WithMany().HasForeignKey(x => x.DraftId).OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Notes_Name", CervantesSqlRules.Trimmed("Name"));
                t.HasCheckConstraint("CK_Notes_Text", CervantesSqlRules.NullOrNotBlank("Text"));
                t.HasCheckConstraint("CK_Notes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
            });
        });

        modelBuilder.Entity<NoteLink>(entity =>
        {
            entity.HasOne<Note>().WithMany().HasForeignKey(x => x.NoteId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Scene>().WithMany().HasForeignKey(x => x.SceneId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Character>().WithMany().HasForeignKey(x => x.CharacterId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Chapter>().WithMany().HasForeignKey(x => x.ChapterId).OnDelete(DeleteBehavior.Cascade);

            // A note is attached to each thing once, at most. (A missing end is NULL, which a unique index does not compare.)
            entity.HasIndex(x => new { x.NoteId, x.SceneId }).IsUnique();
            entity.HasIndex(x => new { x.NoteId, x.CharacterId }).IsUnique();
            entity.HasIndex(x => new { x.NoteId, x.ChapterId }).IsUnique();

            entity.ToTable(t =>
            {
                // An arrow ends on one card.
                t.HasCheckConstraint("CK_NoteLinks_Target",
                    "(\"SceneId\" IS NOT NULL) + (\"CharacterId\" IS NOT NULL) + (\"ChapterId\" IS NOT NULL) = 1");
                t.HasCheckConstraint("CK_NoteLinks_FromAnchor", Anchor("FromAnchor"));
                t.HasCheckConstraint("CK_NoteLinks_ToAnchor", Anchor("ToAnchor"));
            });
        });
    }

    /// <summary>A card's pointer back to the one it was copied from, which is in another draft.</summary>
    private static void CopiedFrom<T>(EntityTypeBuilder<T> entity, Expression<Func<T, int?>> source) where T : class
    {
        var name = ((MemberExpression)source.Body).Member.Name;
        entity.HasOne<T>().WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.SetNull);

        // Written when the copy is made. Cards are saved from objects that do not carry it, and must not blank it.
        entity.Property(source).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
    }

    private static string Anchor(string column) => $"\"{column}\" >= 0 AND \"{column}\" < {AnchorConstants.COUNT}";
}
