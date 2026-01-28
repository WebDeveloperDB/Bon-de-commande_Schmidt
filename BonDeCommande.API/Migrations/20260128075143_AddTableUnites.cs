using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    public partial class AddTableUnites : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UniteId",
                table: "Articles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Unites",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom_unites = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Unites", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Articles_UniteId",
                table: "Articles",
                column: "UniteId");

            migrationBuilder.AddForeignKey(
                name: "FK_Articles_Unites_UniteId",
                table: "Articles",
                column: "UniteId",
                principalTable: "Unites",
                principalColumn: "Id");

            migrationBuilder.Sql(@"
                INSERT INTO Unites ([Nom_unites], CreatedAt, UpdatedAt)
                SELECT DISTINCT TRIM([Unité de déduction]), GETUTCDATE(), GETUTCDATE()
                FROM Articles
                WHERE [Unité de déduction] IS NOT NULL
                AND TRIM([Unité de déduction]) <> ''
                AND TRIM([Unité de déduction]) NOT IN (SELECT [Nom_unites] FROM Unites);
            ");

            migrationBuilder.Sql(@"
                
                UPDATE A
                 SET A.UniteId = U.Id
                 FROM Articles A
                 JOIN Unites U ON TRIM(A.[Unité de déduction]) = U.[Nom_unites];
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_Unites_UniteId",
                table: "Articles");

            migrationBuilder.DropTable(
                name: "Unites");

            migrationBuilder.DropIndex(
                name: "IX_Articles_UniteId",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "UniteId",
                table: "Articles");
        }
    }
}
