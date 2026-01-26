using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class AddTableFamilles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FamilleId",
                table: "Articles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Familles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Familles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Articles_FamilleId",
                table: "Articles",
                column: "FamilleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Articles_Familles_FamilleId",
                table: "Articles",
                column: "FamilleId",
                principalTable: "Familles",
                principalColumn: "Id");

            // Data Migration
            migrationBuilder.Sql(@"
                INSERT INTO Familles (Nom, CreatedAt, UpdatedAt)
                SELECT DISTINCT TRIM(Famille), GETUTCDATE(), GETUTCDATE()
                FROM Articles
                WHERE Famille IS NOT NULL
                AND TRIM(Famille) <> ''
                AND TRIM(Famille) NOT IN (SELECT Nom FROM Familles);
            ");

            migrationBuilder.Sql(@"
                UPDATE A
                SET A.FamilleId = F.Id
                FROM Articles A
                JOIN Familles F ON TRIM(A.Famille) = F.Nom;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_Familles_FamilleId",
                table: "Articles");

            migrationBuilder.DropTable(
                name: "Familles");

            migrationBuilder.DropIndex(
                name: "IX_Articles_FamilleId",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "FamilleId",
                table: "Articles");
        }
    }
}
