using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonDeCommande.API.Migrations
{
    /// <inheritdoc />
    public partial class AddArticleExcelColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
                    migrationBuilder.RenameColumn(
                        name: "Unit",
                        table: "Articles",
                        newName: "Unit? de d?duction");

                    migrationBuilder.RenameColumn(
                        name: "StartDate",
                        table: "Articles",
                        newName: "applicable ? compter du");

                    migrationBuilder.RenameColumn(
                        name: "Reference",
                        table: "Articles",
                        newName: "Article");

                    migrationBuilder.RenameColumn(
                        name: "EndDate",
                        table: "Articles",
                        newName: "applicable jusqu'au");

                    migrationBuilder.AlterColumn<string>(
                        name: "Unit? de d?duction",
                        table: "Articles",
                        type: "nvarchar(50)",
                        maxLength: 50,
                        nullable: true,
                        oldClrType: typeof(string),
                        oldType: "nvarchar(50)",
                        oldMaxLength: 50);

                    migrationBuilder.AlterColumn<DateTime>(
                        name: "applicable ? compter du",
                        table: "Articles",
                        type: "datetime2",
                        nullable: true,
                        oldClrType: typeof(DateTime),
                        oldType: "datetime2");

                    migrationBuilder.AlterColumn<DateTime>(
                        name: "applicable jusqu'au",
                        table: "Articles",
                        type: "datetime2",
                        nullable: true,
                        oldClrType: typeof(DateTime),
                        oldType: "datetime2");

                    migrationBuilder.AddColumn<string>(
                        name: "Commentaires",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Concept",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Config",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Date (1)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Date (2)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?but de validit? (1)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?but de validit? (2)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?p?t d'origine",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?p?t pour CLS",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?p?t pour LVR",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?p?t pour U1",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?p?t pour U2",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "D?p?t pour U3",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Famille",
                        table: "Articles",
                        type: "nvarchar(50)",
                        maxLength: 50,
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu de stockage CLS",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu de stockage LVR",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu de stockage LVR QUINC",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu de stockage U1",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu de stockage U2",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu de stockage U3",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Lieu stk d?p?t d'or.",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "MAJ Code p?remption 10/12/14",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "PDC",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Quantit?",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "STATUT 04 10 29/04/2021",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Statut article (1)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Statut article (2)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Unit? pour CLS",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Unit? pour LVR",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Unit? pour U1",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Unit? pour U2",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Unit? pour U3",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "Unit? pour d?p?t d'origine",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "col vide (1)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);

                    migrationBuilder.AddColumn<string>(
                        name: "col vide (2)",
                        table: "Articles",
                        type: "nvarchar(max)",
                        nullable: true);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
                    migrationBuilder.DropColumn(
                        name: "Commentaires",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Concept",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Config",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Date (1)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Date (2)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?but de validit? (1)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?but de validit? (2)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?p?t d'origine",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?p?t pour CLS",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?p?t pour LVR",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?p?t pour U1",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?p?t pour U2",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "D?p?t pour U3",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Famille",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu de stockage CLS",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu de stockage LVR",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu de stockage LVR QUINC",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu de stockage U1",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu de stockage U2",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu de stockage U3",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Lieu stk d?p?t d'or.",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "MAJ Code p?remption 10/12/14",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "PDC",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Quantit?",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "STATUT 04 10 29/04/2021",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Statut article (1)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Statut article (2)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Unit? pour CLS",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Unit? pour LVR",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Unit? pour U1",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Unit? pour U2",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Unit? pour U3",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "Unit? pour d?p?t d'origine",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "col vide (1)",
                        table: "Articles");

                    migrationBuilder.DropColumn(
                        name: "col vide (2)",
                        table: "Articles");

                    migrationBuilder.RenameColumn(
                        name: "applicable ? compter du",
                        table: "Articles",
                        newName: "StartDate");

                    migrationBuilder.RenameColumn(
                        name: "applicable jusqu'au",
                        table: "Articles",
                        newName: "EndDate");

                    migrationBuilder.RenameColumn(
                        name: "Unit? de d?duction",
                        table: "Articles",
                        newName: "Unit");

                    migrationBuilder.RenameColumn(
                        name: "Article",
                        table: "Articles",
                        newName: "Reference");

                    migrationBuilder.AlterColumn<DateTime>(
                        name: "StartDate",
                        table: "Articles",
                        type: "datetime2",
                        nullable: false,
                        defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                        oldClrType: typeof(DateTime),
                        oldType: "datetime2",
                        oldNullable: true);

                    migrationBuilder.AlterColumn<DateTime>(
                        name: "EndDate",
                        table: "Articles",
                        type: "datetime2",
                        nullable: false,
                        defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                        oldClrType: typeof(DateTime),
                        oldType: "datetime2",
                        oldNullable: true);

                    migrationBuilder.AlterColumn<string>(
                        name: "Unit",
                        table: "Articles",
                        type: "nvarchar(50)",
                        maxLength: 50,
                        nullable: false,
                        defaultValue: "",
                        oldClrType: typeof(string),
                        oldType: "nvarchar(50)",
                        oldMaxLength: 50,
                        oldNullable: true);
        }

    }
}
