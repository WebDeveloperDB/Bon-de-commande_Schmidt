using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class FixModelMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_WorkPosts_PreparationPostId",
                table: "Articles");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLines_Articles_ArticleId",
                table: "OrderLines");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Users_UserId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_WorkPosts_PreparationPostId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_WorkPosts_WorkPostId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_WorkPosts_WorkPostId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkPosts_Sites_SiteId",
                table: "WorkPosts");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "Users");

            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.RenameTable(
                name: "WorkPosts",
                newName: "WorkPosts",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Sites",
                newName: "Sites",
                newSchema: "dbo");

            migrationBuilder.AddColumn<int>(
                name: "RoleId",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // migrationBuilder.AlterColumn<string>(
            //     name: "Type",
            //     schema: "dbo",
            //     table: "WorkPosts",
            //     type: "nvarchar(max)",
            //     nullable: true,
            //     oldClrType: typeof(string),
            //     oldType: "nvarchar(50)",
            //     oldMaxLength: 50,
            //     oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Location",
                schema: "dbo",
                table: "Sites",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "dbo",
                table: "Sites",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateTable(
                name: "Roles",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.Sql("INSERT INTO Roles (Name) VALUES ('Utilisateur')");
            migrationBuilder.Sql("UPDATE Users SET RoleId = (SELECT TOP 1 Id FROM Roles)");

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoleId",
                table: "Users",
                column: "RoleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Articles_WorkPosts_PreparationPostId",
                table: "Articles",
                column: "PreparationPostId",
                principalSchema: "dbo",
                principalTable: "WorkPosts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLines_Articles_ArticleId",
                table: "OrderLines",
                column: "ArticleId",
                principalTable: "Articles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Users_UserId",
                table: "Orders",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_WorkPosts_PreparationPostId",
                table: "Orders",
                column: "PreparationPostId",
                principalSchema: "dbo",
                principalTable: "WorkPosts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_WorkPosts_WorkPostId",
                table: "Orders",
                column: "WorkPostId",
                principalSchema: "dbo",
                principalTable: "WorkPosts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users",
                column: "RoleId",
                principalSchema: "dbo",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_WorkPosts_WorkPostId",
                table: "Users",
                column: "WorkPostId",
                principalSchema: "dbo",
                principalTable: "WorkPosts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkPosts_Sites_SiteId",
                schema: "dbo",
                table: "WorkPosts",
                column: "SiteId",
                principalSchema: "dbo",
                principalTable: "Sites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Articles_WorkPosts_PreparationPostId",
                table: "Articles");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLines_Articles_ArticleId",
                table: "OrderLines");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Users_UserId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_WorkPosts_PreparationPostId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_WorkPosts_WorkPostId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_WorkPosts_WorkPostId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkPosts_Sites_SiteId",
                schema: "dbo",
                table: "WorkPosts");

            migrationBuilder.DropTable(
                name: "Roles",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "IX_Users_RoleId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "Users");

            migrationBuilder.RenameTable(
                name: "WorkPosts",
                schema: "dbo",
                newName: "WorkPosts");

            migrationBuilder.RenameTable(
                name: "Sites",
                schema: "dbo",
                newName: "Sites");

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "Users",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "WorkPosts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Location",
                table: "Sites",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Sites",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddForeignKey(
                name: "FK_Articles_WorkPosts_PreparationPostId",
                table: "Articles",
                column: "PreparationPostId",
                principalTable: "WorkPosts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLines_Articles_ArticleId",
                table: "OrderLines",
                column: "ArticleId",
                principalTable: "Articles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Users_UserId",
                table: "Orders",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_WorkPosts_PreparationPostId",
                table: "Orders",
                column: "PreparationPostId",
                principalTable: "WorkPosts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_WorkPosts_WorkPostId",
                table: "Orders",
                column: "WorkPostId",
                principalTable: "WorkPosts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_WorkPosts_WorkPostId",
                table: "Users",
                column: "WorkPostId",
                principalTable: "WorkPosts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkPosts_Sites_SiteId",
                table: "WorkPosts",
                column: "SiteId",
                principalTable: "Sites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
