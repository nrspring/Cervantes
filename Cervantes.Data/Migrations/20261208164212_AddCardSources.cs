using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCardSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourceSceneId",
                table: "Scenes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceCharacterId",
                table: "Characters",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceChapterId",
                table: "Chapters",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Scenes_SourceSceneId",
                table: "Scenes",
                column: "SourceSceneId");

            migrationBuilder.CreateIndex(
                name: "IX_Characters_SourceCharacterId",
                table: "Characters",
                column: "SourceCharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_Chapters_SourceChapterId",
                table: "Chapters",
                column: "SourceChapterId");

            migrationBuilder.AddForeignKey(
                name: "FK_Chapters_Chapters_SourceChapterId",
                table: "Chapters",
                column: "SourceChapterId",
                principalTable: "Chapters",
                principalColumn: "ChapterId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Characters_Characters_SourceCharacterId",
                table: "Characters",
                column: "SourceCharacterId",
                principalTable: "Characters",
                principalColumn: "CharacterId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Scenes_Scenes_SourceSceneId",
                table: "Scenes",
                column: "SourceSceneId",
                principalTable: "Scenes",
                principalColumn: "SceneId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Chapters_Chapters_SourceChapterId",
                table: "Chapters");

            migrationBuilder.DropForeignKey(
                name: "FK_Characters_Characters_SourceCharacterId",
                table: "Characters");

            migrationBuilder.DropForeignKey(
                name: "FK_Scenes_Scenes_SourceSceneId",
                table: "Scenes");

            migrationBuilder.DropIndex(
                name: "IX_Scenes_SourceSceneId",
                table: "Scenes");

            migrationBuilder.DropIndex(
                name: "IX_Characters_SourceCharacterId",
                table: "Characters");

            migrationBuilder.DropIndex(
                name: "IX_Chapters_SourceChapterId",
                table: "Chapters");

            migrationBuilder.DropColumn(
                name: "SourceSceneId",
                table: "Scenes");

            migrationBuilder.DropColumn(
                name: "SourceCharacterId",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "SourceChapterId",
                table: "Chapters");
        }
    }
}
