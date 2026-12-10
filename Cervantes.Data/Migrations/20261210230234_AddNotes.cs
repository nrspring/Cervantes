using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notes",
                columns: table => new
                {
                    NoteId = table.Column<int>(type: "INTEGER", nullable: false)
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
                    table.PrimaryKey("PK_Notes", x => x.NoteId);
                    table.CheckConstraint("CK_Notes_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.CheckConstraint("CK_Notes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                    table.CheckConstraint("CK_Notes_Text", "\"Text\" IS NULL OR (typeof(\"Text\") = 'text' AND length(trim(\"Text\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.ForeignKey(
                        name: "FK_Notes_Drafts_DraftId",
                        column: x => x.DraftId,
                        principalTable: "Drafts",
                        principalColumn: "DraftId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NoteLinks",
                columns: table => new
                {
                    NoteLinkId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    FromAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    SceneId = table.Column<int>(type: "INTEGER", nullable: true),
                    CharacterId = table.Column<int>(type: "INTEGER", nullable: true),
                    ChapterId = table.Column<int>(type: "INTEGER", nullable: true),
                    ToAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NoteLinks", x => x.NoteLinkId);
                    table.CheckConstraint("CK_NoteLinks_FromAnchor", "\"FromAnchor\" >= 0 AND \"FromAnchor\" < 12");
                    table.CheckConstraint("CK_NoteLinks_Target", "(\"SceneId\" IS NOT NULL) + (\"CharacterId\" IS NOT NULL) + (\"ChapterId\" IS NOT NULL) = 1");
                    table.CheckConstraint("CK_NoteLinks_ToAnchor", "\"ToAnchor\" >= 0 AND \"ToAnchor\" < 12");
                    table.ForeignKey(
                        name: "FK_NoteLinks_Chapters_ChapterId",
                        column: x => x.ChapterId,
                        principalTable: "Chapters",
                        principalColumn: "ChapterId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NoteLinks_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "CharacterId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NoteLinks_Notes_NoteId",
                        column: x => x.NoteId,
                        principalTable: "Notes",
                        principalColumn: "NoteId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NoteLinks_Scenes_SceneId",
                        column: x => x.SceneId,
                        principalTable: "Scenes",
                        principalColumn: "SceneId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NoteLinks_ChapterId",
                table: "NoteLinks",
                column: "ChapterId");

            migrationBuilder.CreateIndex(
                name: "IX_NoteLinks_CharacterId",
                table: "NoteLinks",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_NoteLinks_NoteId_ChapterId",
                table: "NoteLinks",
                columns: new[] { "NoteId", "ChapterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NoteLinks_NoteId_CharacterId",
                table: "NoteLinks",
                columns: new[] { "NoteId", "CharacterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NoteLinks_NoteId_SceneId",
                table: "NoteLinks",
                columns: new[] { "NoteId", "SceneId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NoteLinks_SceneId",
                table: "NoteLinks",
                column: "SceneId");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_DraftId",
                table: "Notes",
                column: "DraftId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NoteLinks");

            migrationBuilder.DropTable(
                name: "Notes");
        }
    }
}
