using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <summary>
    /// Scenes move from belonging to a story to belonging to one of its drafts. Written by hand: what EF generates
    /// renames Scenes.StoryId to DraftId, which would treat story ids as draft ids. Every existing story gets a
    /// "Draft 1" and its scenes go into it. The Scenes table is rebuilt here, in order, rather than left to EF's
    /// deferred table rebuilds, so each copy happens exactly when the rows it needs exist.
    /// </summary>
    public partial class AddDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Drafts",
                columns: table => new
                {
                    DraftId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drafts", x => x.DraftId);
                    table.CheckConstraint("CK_Drafts_Description", "\"Description\" IS NULL OR (typeof(\"Description\") = 'text' AND length(trim(\"Description\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Drafts_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.ForeignKey(
                        name: "FK_Drafts_Stories_StoryId",
                        column: x => x.StoryId,
                        principalTable: "Stories",
                        principalColumn: "StoryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Drafts_StoryId",
                table: "Drafts",
                column: "StoryId");

            migrationBuilder.Sql(
                """
                INSERT INTO "Drafts" ("StoryId", "Name", "InsertTimestamp")
                SELECT "StoryId", 'Draft 1', strftime('%Y-%m-%d %H:%M:%S', 'now') FROM "Stories";
                """);

            migrationBuilder.RenameTable(name: "Scenes", newName: "ScenesByStory");

            migrationBuilder.CreateTable(
                name: "Scenes",
                columns: table => new
                {
                    SceneId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DraftId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    CanvasX = table.Column<double>(type: "REAL", nullable: false),
                    CanvasY = table.Column<double>(type: "REAL", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scenes", x => x.SceneId);
                    table.CheckConstraint("CK_Scenes_Description", "\"Description\" IS NULL OR (typeof(\"Description\") = 'text' AND length(trim(\"Description\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Scenes_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.CheckConstraint("CK_Scenes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                    table.ForeignKey(
                        name: "FK_Scenes_Drafts_DraftId",
                        column: x => x.DraftId,
                        principalTable: "Drafts",
                        principalColumn: "DraftId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Scenes_DraftId",
                table: "Scenes",
                column: "DraftId");

            // Only "Draft 1" exists at this point, so each story's scenes have exactly one draft to go to.
            migrationBuilder.Sql(
                """
                INSERT INTO "Scenes" ("SceneId", "DraftId", "Name", "Description", "CanvasX", "CanvasY", "InsertTimestamp", "UpdateTimestamp")
                SELECT s."SceneId", d."DraftId", s."Name", s."Description", s."CanvasX", s."CanvasY", s."InsertTimestamp", s."UpdateTimestamp"
                FROM "ScenesByStory" s JOIN "Drafts" d ON d."StoryId" = s."StoryId";
                """);

            migrationBuilder.DropTable(name: "ScenesByStory");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Going back, the scenes of every draft end up together on the story.
            migrationBuilder.RenameTable(name: "Scenes", newName: "ScenesByDraft");

            migrationBuilder.CreateTable(
                name: "Scenes",
                columns: table => new
                {
                    SceneId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    CanvasX = table.Column<double>(type: "REAL", nullable: false),
                    CanvasY = table.Column<double>(type: "REAL", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scenes", x => x.SceneId);
                    table.CheckConstraint("CK_Scenes_Description", "\"Description\" IS NULL OR (typeof(\"Description\") = 'text' AND length(trim(\"Description\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Scenes_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.CheckConstraint("CK_Scenes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                    table.ForeignKey(
                        name: "FK_Scenes_Stories_StoryId",
                        column: x => x.StoryId,
                        principalTable: "Stories",
                        principalColumn: "StoryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Scenes_StoryId",
                table: "Scenes",
                column: "StoryId");

            migrationBuilder.Sql(
                """
                INSERT INTO "Scenes" ("SceneId", "StoryId", "Name", "Description", "CanvasX", "CanvasY", "InsertTimestamp", "UpdateTimestamp")
                SELECT s."SceneId", d."StoryId", s."Name", s."Description", s."CanvasX", s."CanvasY", s."InsertTimestamp", s."UpdateTimestamp"
                FROM "ScenesByDraft" s JOIN "Drafts" d ON d."DraftId" = s."DraftId";
                """);

            migrationBuilder.DropTable(name: "ScenesByDraft");
            migrationBuilder.DropTable(name: "Drafts");
        }
    }
}
