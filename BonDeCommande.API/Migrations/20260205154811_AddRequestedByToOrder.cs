using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRequestedByToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequestedBy",
                table: "Orders",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestedBy",
                table: "Orders");
        }
    }
}
