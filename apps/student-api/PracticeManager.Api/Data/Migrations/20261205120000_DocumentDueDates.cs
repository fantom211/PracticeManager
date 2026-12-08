using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PracticeManager.Api.Data.Migrations
{
    /// <summary>
    /// Documents can have an explicit submission deadline set by the instructor.
    /// Dashboard deadlines are calculated from this column instead of practice stages.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261205120000_DocumentDueDates")]
    public partial class DocumentDueDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "DueDate",
                table: "documents",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DueDate",
                table: "documents");
        }
    }
}