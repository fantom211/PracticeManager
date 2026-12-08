using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PracticeManager.Api.Data.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261207190000_ArchiveCurriculumStages")]
public sealed class ArchiveCurriculumStages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<bool>(
        name: "IsArchived", table: "practice_stages", type: "boolean", nullable: false, defaultValue: false);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(
        name: "IsArchived", table: "practice_stages");
}
