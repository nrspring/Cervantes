using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Characters",
                columns: table => new
                {
                    CharacterId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DraftId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    PhysicalDescription = table.Column<string>(type: "TEXT", nullable: true),
                    SpeakingStyle = table.Column<string>(type: "TEXT", nullable: true),
                    Mannerisms = table.Column<string>(type: "TEXT", nullable: true),
                    Arc = table.Column<string>(type: "TEXT", nullable: true),
                    Miscellaneous = table.Column<string>(type: "TEXT", nullable: true),
                    CanvasX = table.Column<double>(type: "REAL", nullable: false),
                    CanvasY = table.Column<double>(type: "REAL", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Characters", x => x.CharacterId);
                    table.CheckConstraint("CK_Characters_Arc", "\"Arc\" IS NULL OR (typeof(\"Arc\") = 'text' AND length(trim(\"Arc\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Characters_Mannerisms", "\"Mannerisms\" IS NULL OR (typeof(\"Mannerisms\") = 'text' AND length(trim(\"Mannerisms\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Characters_Miscellaneous", "\"Miscellaneous\" IS NULL OR (typeof(\"Miscellaneous\") = 'text' AND length(trim(\"Miscellaneous\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Characters_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.CheckConstraint("CK_Characters_PhysicalDescription", "\"PhysicalDescription\" IS NULL OR (typeof(\"PhysicalDescription\") = 'text' AND length(trim(\"PhysicalDescription\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Characters_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                    table.CheckConstraint("CK_Characters_SpeakingStyle", "\"SpeakingStyle\" IS NULL OR (typeof(\"SpeakingStyle\") = 'text' AND length(trim(\"SpeakingStyle\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.ForeignKey(
                        name: "FK_Characters_Drafts_DraftId",
                        column: x => x.DraftId,
                        principalTable: "Drafts",
                        principalColumn: "DraftId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CharacterLinks",
                columns: table => new
                {
                    CharacterLinkId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CharacterId = table.Column<int>(type: "INTEGER", nullable: false),
                    FromAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    SceneId = table.Column<int>(type: "INTEGER", nullable: false),
                    ToAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CharacterLinks", x => x.CharacterLinkId);
                    table.CheckConstraint("CK_CharacterLinks_FromAnchor", "\"FromAnchor\" >= 0 AND \"FromAnchor\" < 12");
                    table.CheckConstraint("CK_CharacterLinks_ToAnchor", "\"ToAnchor\" >= 0 AND \"ToAnchor\" < 12");
                    table.ForeignKey(
                        name: "FK_CharacterLinks_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "CharacterId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CharacterLinks_Scenes_SceneId",
                        column: x => x.SceneId,
                        principalTable: "Scenes",
                        principalColumn: "SceneId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CharacterLinks_CharacterId_SceneId",
                table: "CharacterLinks",
                columns: new[] { "CharacterId", "SceneId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CharacterLinks_SceneId",
                table: "CharacterLinks",
                column: "SceneId");

            migrationBuilder.CreateIndex(
                name: "IX_Characters_DraftId",
                table: "Characters",
                column: "DraftId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CharacterLinks");

            migrationBuilder.DropTable(
                name: "Characters");
        }
    }
}
