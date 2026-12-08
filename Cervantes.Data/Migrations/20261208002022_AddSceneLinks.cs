using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSceneLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SceneLinks",
                columns: table => new
                {
                    SceneLinkId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FromSceneId = table.Column<int>(type: "INTEGER", nullable: false),
                    FromAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    ToSceneId = table.Column<int>(type: "INTEGER", nullable: false),
                    ToAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SceneLinks", x => x.SceneLinkId);
                    table.CheckConstraint("CK_SceneLinks_Ends", "\"FromSceneId\" <> \"ToSceneId\"");
                    table.CheckConstraint("CK_SceneLinks_FromAnchor", "\"FromAnchor\" >= 0 AND \"FromAnchor\" < 12");
                    table.CheckConstraint("CK_SceneLinks_ToAnchor", "\"ToAnchor\" >= 0 AND \"ToAnchor\" < 12");
                    table.ForeignKey(
                        name: "FK_SceneLinks_Scenes_FromSceneId",
                        column: x => x.FromSceneId,
                        principalTable: "Scenes",
                        principalColumn: "SceneId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SceneLinks_Scenes_ToSceneId",
                        column: x => x.ToSceneId,
                        principalTable: "Scenes",
                        principalColumn: "SceneId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SceneLinks_FromSceneId_ToSceneId",
                table: "SceneLinks",
                columns: new[] { "FromSceneId", "ToSceneId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SceneLinks_ToSceneId",
                table: "SceneLinks",
                column: "ToSceneId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SceneLinks");
        }
    }
}
