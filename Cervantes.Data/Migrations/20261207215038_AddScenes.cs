using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddScenes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Scenes");
        }
    }
}
