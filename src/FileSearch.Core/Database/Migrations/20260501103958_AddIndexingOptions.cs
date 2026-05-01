using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileSearch.Core.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexingOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IndexingOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    RootDirectory = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    IncludeSubDirectories = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    IndexInterval = table.Column<int>(type: "int", nullable: false),
                    TargetExtensions = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndexingOptions", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IndexingOptions");
        }
    }
}
