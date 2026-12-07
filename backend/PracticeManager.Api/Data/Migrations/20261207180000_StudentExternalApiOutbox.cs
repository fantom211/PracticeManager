using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PracticeManager.Api.Data.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261207180000_StudentExternalApiOutbox")]
public sealed class StudentExternalApiOutbox : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("student_outbox_messages", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            Payload = table.Column<string>(type: "jsonb", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
            NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            Attempts = table.Column<int>(type: "integer", nullable: false),
            LastError = table.Column<string>(type: "text", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_student_outbox_messages", x => x.Id));
        migrationBuilder.CreateIndex("IX_student_outbox_messages_DeliveredAt_NextAttemptAt", "student_outbox_messages", new[] { "DeliveredAt", "NextAttemptAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("student_outbox_messages");
}
