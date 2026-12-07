using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cervantes.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Stories",
                columns: table => new
                {
                    StoryId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Image = table.Column<byte[]>(type: "BLOB", nullable: true),
                    InsertTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdateTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stories", x => x.StoryId);
                    table.CheckConstraint("CK_Stories_Description", "\"Description\" IS NULL OR (typeof(\"Description\") = 'text' AND length(trim(\"Description\", ' ' || char(9) || char(10) || char(13))) > 0)");
                    table.CheckConstraint("CK_Stories_Image", "\"Image\" IS NULL OR (typeof(\"Image\") = 'blob' AND length(\"Image\") > 0)");
                    table.CheckConstraint("CK_Stories_Name", "typeof(\"Name\") = 'text' AND length(trim(\"Name\", ' ' || char(9) || char(10) || char(13))) > 0 AND \"Name\" = trim(\"Name\") AND instr(\"Name\", char(9)) = 0 AND instr(\"Name\", char(10)) = 0 AND instr(\"Name\", char(13)) = 0");
                    table.CheckConstraint("CK_Stories_Status", "\"Status\" IN ('Idea', 'Drafting', 'Revising', 'Complete', 'OnHold')");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Stories");
        }
    }
}
