using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStartNodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StartNodes",
                columns: table => new
                {
                    StartNodeId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DraftId = table.Column<int>(type: "INTEGER", nullable: false),
                    CanvasX = table.Column<double>(type: "REAL", nullable: false),
                    CanvasY = table.Column<double>(type: "REAL", nullable: false),
                    ChapterId = table.Column<int>(type: "INTEGER", nullable: true),
                    FromAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    ToAnchor = table.Column<int>(type: "INTEGER", nullable: false),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StartNodes", x => x.StartNodeId);
                    table.CheckConstraint("CK_StartNodes_FromAnchor", "\"FromAnchor\" >= 0 AND \"FromAnchor\" < 12");
                    table.CheckConstraint("CK_StartNodes_Position", "\"CanvasX\" >= 0 AND \"CanvasY\" >= 0");
                    table.CheckConstraint("CK_StartNodes_ToAnchor", "\"ToAnchor\" >= 0 AND \"ToAnchor\" < 12");
                    table.ForeignKey(
                        name: "FK_StartNodes_Chapters_ChapterId",
                        column: x => x.ChapterId,
                        principalTable: "Chapters",
                        principalColumn: "ChapterId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_StartNodes_Drafts_DraftId",
                        column: x => x.DraftId,
                        principalTable: "Drafts",
                        principalColumn: "DraftId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StartNodes_ChapterId",
                table: "StartNodes",
                column: "ChapterId");

            migrationBuilder.CreateIndex(
                name: "IX_StartNodes_DraftId",
                table: "StartNodes",
                column: "DraftId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StartNodes");
        }
    }
}
