using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolResults.Migrations;

/// <inheritdoc />
public partial class _20261227204557_TeacherOwnership : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Enrolments_Year_ClassName",
            table: "Enrolments",
            columns: new[] { "Year", "ClassName" });

        migrationBuilder.CreateIndex(
            name: "IX_Assignments_Year_ClassName_Subject",
            table: "Assignments",
            columns: new[] { "Year", "ClassName", "Subject" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Enrolments_Year_ClassName",
            table: "Enrolments");

        migrationBuilder.DropIndex(
            name: "IX_Assignments_Year_ClassName_Subject",
            table: "Assignments");
    }
}
