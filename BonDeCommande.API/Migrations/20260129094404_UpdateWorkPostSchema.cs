using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateWorkPostSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SortType",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.AddColumn<string>(
                name: "Atelier",
                schema: "dbo",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Atelier2",
                schema: "dbo",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Secteur",
                schema: "dbo",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Section",
                schema: "dbo",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TypePoste",
                schema: "dbo",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);


        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_Unites_UniteId",
                table: "Articles");

            migrationBuilder.DropIndex(
                name: "IX_Articles_UniteId",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "Atelier",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "Atelier2",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "Secteur",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "Section",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "TypePoste",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "UniteId",
                table: "Articles");

            migrationBuilder.AddColumn<string>(
                name: "SortType",
                schema: "dbo",
                table: "WorkPosts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }
    }
}
