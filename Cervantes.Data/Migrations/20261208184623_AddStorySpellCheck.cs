using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStorySpellCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSpellCheckOff",
                table: "Stories",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSpellCheckOff",
                table: "Stories");
        }
    }
}
