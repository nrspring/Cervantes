using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChapters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Chapters",
                columns: table => new
                {
                    ChapterId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DraftId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Text = table.Column<string>(type: "TEXT", nullable: true),
                    CanvasX = table.Column<double>(type: "REAL", nullable: false),
                    CanvasY = table.Column<double>(type: "REAL", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chapters", x => x.ChapterId);
                    table.CheckConstraint("CK_Chapters_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.CheckConstraint("CK_Chapters_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                    table.CheckConstraint("CK_Chapters_Text", "\"Text\" IS NULL OR (typeof(\"Text\") = 'text' AND length(trim(\"Text\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.ForeignKey(
                        name: "FK_Chapters_Drafts_DraftId",
                        column: x => x.DraftId,
                        principalTable: "Drafts",
                        principalColumn: "DraftId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChapterLinks",
                columns: table => new
                {
                    ChapterLinkId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FromChapterId = table.Column<int>(type: "INTEGER", nullable: false),
                    FromAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    ToChapterId = table.Column<int>(type: "INTEGER", nullable: false),
                    ToAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChapterLinks", x => x.ChapterLinkId);
                    table.CheckConstraint("CK_ChapterLinks_Ends", "\"FromChapterId\" <> \"ToChapterId\"");
                    table.CheckConstraint("CK_ChapterLinks_FromAnchor", "\"FromAnchor\" >= 0 AND \"FromAnchor\" < 12");
                    table.CheckConstraint("CK_ChapterLinks_ToAnchor", "\"ToAnchor\" >= 0 AND \"ToAnchor\" < 12");
                    table.ForeignKey(
                        name: "FK_ChapterLinks_Chapters_FromChapterId",
                        column: x => x.FromChapterId,
                        principalTable: "Chapters",
                        principalColumn: "ChapterId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChapterLinks_Chapters_ToChapterId",
                        column: x => x.ToChapterId,
                        principalTable: "Chapters",
                        principalColumn: "ChapterId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SceneChapterLinks",
                columns: table => new
                {
                    SceneChapterLinkId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SceneId = table.Column<int>(type: "INTEGER", nullable: false),
                    FromAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    ChapterId = table.Column<int>(type: "INTEGER", nullable: false),
                    ToAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SceneChapterLinks", x => x.SceneChapterLinkId);
                    table.CheckConstraint("CK_SceneChapterLinks_FromAnchor", "\"FromAnchor\" >= 0 AND \"FromAnchor\" < 12");
                    table.CheckConstraint("CK_SceneChapterLinks_ToAnchor", "\"ToAnchor\" >= 0 AND \"ToAnchor\" < 12");
                    table.ForeignKey(
                        name: "FK_SceneChapterLinks_Chapters_ChapterId",
                        column: x => x.ChapterId,
                        principalTable: "Chapters",
                        principalColumn: "ChapterId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SceneChapterLinks_Scenes_SceneId",
                        column: x => x.SceneId,
                        principalTable: "Scenes",
                        principalColumn: "SceneId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChapterLinks_FromChapterId_ToChapterId",
                table: "ChapterLinks",
                columns: new[] { "FromChapterId", "ToChapterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChapterLinks_ToChapterId",
                table: "ChapterLinks",
                column: "ToChapterId");

            migrationBuilder.CreateIndex(
                name: "IX_Chapters_DraftId",
                table: "Chapters",
                column: "DraftId");

            migrationBuilder.CreateIndex(
                name: "IX_SceneChapterLinks_ChapterId",
                table: "SceneChapterLinks",
                column: "ChapterId");

            migrationBuilder.CreateIndex(
                name: "IX_SceneChapterLinks_SceneId_ChapterId",
                table: "SceneChapterLinks",
                columns: new[] { "SceneId", "ChapterId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChapterLinks");

            migrationBuilder.DropTable(
                name: "SceneChapterLinks");

            migrationBuilder.DropTable(
                name: "Chapters");
        }
    }
}
