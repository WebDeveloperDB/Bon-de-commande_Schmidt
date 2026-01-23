using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class FixArticleColumnNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Quantit?",
                table: "Articles",
                schema: "dbo",
                newName: "Quantit\u00e9");

            migrationBuilder.RenameColumn(
                name: "D?p?t pour U2",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9p\u00f4t pour U2");

            migrationBuilder.RenameColumn(
                name: "Unit? pour U2",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 pour U2");

            migrationBuilder.RenameColumn(
                name: "D?p?t pour LVR",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9p\u00f4t pour LVR");

            migrationBuilder.RenameColumn(
                name: "Unit? pour LVR",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 pour LVR");

            migrationBuilder.RenameColumn(
                name: "D?p?t pour U1",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9p\u00f4t pour U1");

            migrationBuilder.RenameColumn(
                name: "Unit? pour U1",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 pour U1");

            migrationBuilder.RenameColumn(
                name: "D?p?t pour U3",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9p\u00f4t pour U3");

            migrationBuilder.RenameColumn(
                name: "Unit? pour U3",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 pour U3");

            migrationBuilder.RenameColumn(
                name: "D?p?t pour CLS",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9p\u00f4t pour CLS");

            migrationBuilder.RenameColumn(
                name: "Unit? pour CLS",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 pour CLS");

            migrationBuilder.RenameColumn(
                name: "D?p?t d'origine",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9p\u00f4t d'origine");

            migrationBuilder.RenameColumn(
                name: "Unit? pour d?p?t d'origine",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 pour d\u00e9p\u00f4t d'origine");

            migrationBuilder.RenameColumn(
                name: "Lieu stk d?p?t d'or.",
                table: "Articles",
                schema: "dbo",
                newName: "Lieu stk d\u00e9p\u00f4t d'or.");

            migrationBuilder.RenameColumn(
                name: "D?but de validit? (1)",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9but de validit\u00e9 (1)");

            migrationBuilder.RenameColumn(
                name: "applicable ? compter du",
                table: "Articles",
                schema: "dbo",
                newName: "applicable \u00e0 compter du");

            migrationBuilder.RenameColumn(
                name: "Unit? de d?duction",
                table: "Articles",
                schema: "dbo",
                newName: "Unit\u00e9 de d\u00e9duction");

            migrationBuilder.RenameColumn(
                name: "MAJ Code p?remption 10/12/14",
                table: "Articles",
                schema: "dbo",
                newName: "MAJ Code p\u00e9remption 10/12/14");

            migrationBuilder.RenameColumn(
                name: "D?but de validit? (2)",
                table: "Articles",
                schema: "dbo",
                newName: "D\u00e9but de validit\u00e9 (2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Quantit\u00e9",
                table: "Articles",
                schema: "dbo",
                newName: "Quantit?");

            migrationBuilder.RenameColumn(
                name: "D\u00e9p\u00f4t pour U2",
                table: "Articles",
                schema: "dbo",
                newName: "D?p?t pour U2");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 pour U2",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? pour U2");

            migrationBuilder.RenameColumn(
                name: "D\u00e9p\u00f4t pour LVR",
                table: "Articles",
                schema: "dbo",
                newName: "D?p?t pour LVR");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 pour LVR",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? pour LVR");

            migrationBuilder.RenameColumn(
                name: "D\u00e9p\u00f4t pour U1",
                table: "Articles",
                schema: "dbo",
                newName: "D?p?t pour U1");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 pour U1",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? pour U1");

            migrationBuilder.RenameColumn(
                name: "D\u00e9p\u00f4t pour U3",
                table: "Articles",
                schema: "dbo",
                newName: "D?p?t pour U3");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 pour U3",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? pour U3");

            migrationBuilder.RenameColumn(
                name: "D\u00e9p\u00f4t pour CLS",
                table: "Articles",
                schema: "dbo",
                newName: "D?p?t pour CLS");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 pour CLS",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? pour CLS");

            migrationBuilder.RenameColumn(
                name: "D\u00e9p\u00f4t d'origine",
                table: "Articles",
                schema: "dbo",
                newName: "D?p?t d'origine");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 pour d\u00e9p\u00f4t d'origine",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? pour d?p?t d'origine");

            migrationBuilder.RenameColumn(
                name: "Lieu stk d\u00e9p\u00f4t d'or.",
                table: "Articles",
                schema: "dbo",
                newName: "Lieu stk d?p?t d'or.");

            migrationBuilder.RenameColumn(
                name: "D\u00e9but de validit\u00e9 (1)",
                table: "Articles",
                schema: "dbo",
                newName: "D?but de validit? (1)");

            migrationBuilder.RenameColumn(
                name: "applicable \u00e0 compter du",
                table: "Articles",
                schema: "dbo",
                newName: "applicable ? compter du");

            migrationBuilder.RenameColumn(
                name: "Unit\u00e9 de d\u00e9duction",
                table: "Articles",
                schema: "dbo",
                newName: "Unit? de d?duction");

            migrationBuilder.RenameColumn(
                name: "MAJ Code p\u00e9remption 10/12/14",
                table: "Articles",
                schema: "dbo",
                newName: "MAJ Code p?remption 10/12/14");

            migrationBuilder.RenameColumn(
                name: "D\u00e9but de validit\u00e9 (2)",
                table: "Articles",
                schema: "dbo",
                newName: "D?but de validit? (2)");
        }
    }
}
