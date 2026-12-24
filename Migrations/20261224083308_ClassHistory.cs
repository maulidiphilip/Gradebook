using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SchoolResults.Migrations;

/// <inheritdoc />
public partial class _20261224083308_ClassHistory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Assignments_TeacherId_ClassName_Subject",
            table: "Assignments");

        migrationBuilder.AddColumn<string>(
            name: "Year",
            table: "Assignments",
            type: "character varying(7)",
            maxLength: 7,
            nullable: false,
            defaultValue: "2026/27");

        migrationBuilder.CreateTable(
            name: "Enrolments",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                StudentId = table.Column<int>(type: "integer", nullable: false),
                Year = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                ClassName = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Enrolments", x => x.Id);
                table.ForeignKey(
                    name: "FK_Enrolments_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Assignments_TeacherId_ClassName_Subject_Year",
            table: "Assignments",
            columns: new[] { "TeacherId", "ClassName", "Subject", "Year" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Enrolments_StudentId_Year",
            table: "Enrolments",
            columns: new[] { "StudentId", "Year" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Enrolments");

        migrationBuilder.DropIndex(
            name: "IX_Assignments_TeacherId_ClassName_Subject_Year",
            table: "Assignments");

        migrationBuilder.DropColumn(
            name: "Year",
            table: "Assignments");

        migrationBuilder.CreateIndex(
            name: "IX_Assignments_TeacherId_ClassName_Subject",
            table: "Assignments",
            columns: new[] { "TeacherId", "ClassName", "Subject" },
            unique: true);
    }
}
