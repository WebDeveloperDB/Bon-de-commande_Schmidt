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

            // Pre-fill existing Phone nulls to allow NOT NULL constraint
            migrationBuilder.Sql("UPDATE WorkPosts SET Phone = '' WHERE Phone IS NULL");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                table: "WorkPosts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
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
