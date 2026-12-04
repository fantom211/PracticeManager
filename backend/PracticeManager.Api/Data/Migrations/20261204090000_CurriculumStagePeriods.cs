using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PracticeManager.Api.Data.Migrations
{
    /// <summary>
    /// Practice stages now describe curriculum periods (course/semester) instead of
    /// workflow steps. Existing rows keep their dates and hours; the new fields default to 0
    /// and are filled by the demo seeder for the shipped demo data.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261204090000_CurriculumStagePeriods")]
    public partial class CurriculumStagePeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Course",
                table: "practice_stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Semester",
                table: "practice_stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Course",
                table: "practice_stages");

            migrationBuilder.DropColumn(
                name: "Semester",
                table: "practice_stages");
        }
    }
}
