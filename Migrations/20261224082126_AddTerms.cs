using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolResults.Migrations;

/// <inheritdoc />
public partial class _20261224082126_AddTerms : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Mark_StudentId_Subject",
            table: "Mark");

        migrationBuilder.AddColumn<int>(
            name: "Term",
            table: "Mark",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<string>(
            name: "Year",
            table: "Mark",
            type: "character varying(7)",
            maxLength: 7,
            nullable: false,
            defaultValue: "2026/27");

        migrationBuilder.CreateIndex(
            name: "IX_Mark_StudentId_Subject_Year_Term",
            table: "Mark",
            columns: new[] { "StudentId", "Subject", "Year", "Term" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_Mark_Term",
            table: "Mark",
            sql: "\"Term\" BETWEEN 1 AND 3");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Mark_StudentId_Subject_Year_Term",
            table: "Mark");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Mark_Term",
            table: "Mark");

        migrationBuilder.DropColumn(
            name: "Term",
            table: "Mark");

        migrationBuilder.DropColumn(
            name: "Year",
            table: "Mark");

        migrationBuilder.CreateIndex(
            name: "IX_Mark_StudentId_Subject",
            table: "Mark",
            columns: new[] { "StudentId", "Subject" },
            unique: true);
    }
}
