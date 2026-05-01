using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileSearch.Core.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "HashedContent",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ContentHash = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HashedContent", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "NotIndexedPaths",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    FilePath = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotIndexedPaths", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "IndexedPaths",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    FilePath = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    LastWriteTime = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    HashedContentId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndexedPaths", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IndexedPaths_HashedContent_HashedContentId",
                        column: x => x.HashedContentId,
                        principalTable: "HashedContent",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_HashedContent_ContentHash",
                table: "HashedContent",
                column: "ContentHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IndexedPaths_FilePath",
                table: "IndexedPaths",
                column: "FilePath",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IndexedPaths_HashedContentId",
                table: "IndexedPaths",
                column: "HashedContentId");

            migrationBuilder.CreateIndex(
                name: "IX_NotIndexedPaths_FilePath",
                table: "NotIndexedPaths",
                column: "FilePath",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IndexedPaths");

            migrationBuilder.DropTable(
                name: "NotIndexedPaths");

            migrationBuilder.DropTable(
                name: "HashedContent");
        }
    }
}
