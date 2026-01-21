using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateWorkPostModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "WorkPosts",
                newName: "PostCharge");

            migrationBuilder.RenameColumn(
                name: "Type",
                table: "WorkPosts",
                newName: "SortType");

            // migrationBuilder.DropColumn(
            //     name: "Type",
            //     table: "WorkPosts");

            // Check if EmailCopy exists before dropping? EF requires it to exist.
            // Since it was added in the missing migration, it exists in DB.
            // migrationBuilder.DropColumn(
            //     name: "EmailCopy",
            //     table: "WorkPosts");

            migrationBuilder.AddColumn<string>(
                name: "Designation",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // Add Phone column
            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // Add Email column
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "WorkPosts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Designation",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "WorkPosts");

            migrationBuilder.RenameColumn(
                name: "SortType",
                table: "WorkPosts",
                newName: "Type");

            migrationBuilder.RenameColumn(
                name: "PostCharge",
                table: "WorkPosts",
                newName: "Name");
        }
    }
}
