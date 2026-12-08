using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PracticeManager.Staff.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class TeachingIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "order",
                table: "practice_type_document_requirements",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "stage_order",
                table: "practice_type_document_requirements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "course",
                table: "practice_stages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_archived",
                table: "practice_stages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "planned_hours",
                table: "practice_stages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "semester",
                table: "practice_stages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "completed_hours",
                table: "participant_stages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "due_date",
                table: "documents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_required",
                table: "documents",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "practice_stage_id",
                table: "documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "print_status",
                table: "documents",
                type: "text",
                nullable: false,
                defaultValue: "notSubmitted");

            migrationBuilder.CreateTable(
                name: "assignment_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    practice_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    curriculum_practice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "text", nullable: false),
                    instructor_content = table.Column<string>(type: "text", nullable: false),
                    requirements = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignment_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "student_event_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    resource = table.Column<string>(type: "text", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    payload_hash = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_event_receipts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "teacher_comments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: true),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_name = table.Column<string>(type: "text", nullable: false),
                    author_role = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    summary = table.Column<string>(type: "text", nullable: false),
                    full_text = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teacher_comments", x => x.id);
                    table.ForeignKey(
                        name: "FK_teacher_comments_documents_document_id",
                        column: x => x.document_id,
                        principalTable: "documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "teacher_notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    link = table.Column<string>(type: "text", nullable: true),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teacher_notifications", x => x.id);
                    table.ForeignKey(
                        name: "FK_teacher_notifications_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "participant_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    instructor_content = table.Column<string>(type: "text", nullable: false),
                    requirements = table.Column<string>(type: "text", nullable: false),
                    template_version = table.Column<int>(type: "integer", nullable: false),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_tasks = table.Column<string>(type: "text", nullable: true),
                    acquired_skills = table.Column<string>(type: "text", nullable: true),
                    didactic_units = table.Column<string>(type: "text", nullable: true),
                    report_updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    report_submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    review_decision = table.Column<string>(type: "text", nullable: true),
                    review_comment = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_participant_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_participant_assignments_assignment_templates_template_id",
                        column: x => x.template_id,
                        principalTable: "assignment_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_participant_assignments_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_stages_hours",
                table: "practice_stages",
                sql: "planned_hours IS NULL OR planned_hours >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_completed_hours",
                table: "participant_stages",
                sql: "completed_hours IS NULL OR completed_hours >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_documents_practice_stage_id",
                table: "documents",
                column: "practice_stage_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_documents_print_status",
                table: "documents",
                sql: "print_status IN ('notSubmitted','submitted','accepted','returned')");

            migrationBuilder.CreateIndex(
                name: "IX_participant_assignments_participant_id",
                table: "participant_assignments",
                column: "participant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_participant_assignments_template_id",
                table: "participant_assignments",
                column: "template_id");

            migrationBuilder.CreateIndex(
                name: "IX_teacher_comments_document_id",
                table: "teacher_comments",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "IX_teacher_notifications_user_id_is_read",
                table: "teacher_notifications",
                columns: new[] { "user_id", "is_read" });

            migrationBuilder.AddForeignKey(
                name: "FK_documents_practice_stages_practice_stage_id",
                table: "documents",
                column: "practice_stage_id",
                principalTable: "practice_stages",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_practice_stages_practice_stage_id",
                table: "documents");

            migrationBuilder.DropTable(
                name: "participant_assignments");

            migrationBuilder.DropTable(
                name: "student_event_receipts");

            migrationBuilder.DropTable(
                name: "teacher_comments");

            migrationBuilder.DropTable(
                name: "teacher_notifications");

            migrationBuilder.DropTable(
                name: "assignment_templates");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stages_hours",
                table: "practice_stages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_completed_hours",
                table: "participant_stages");

            migrationBuilder.DropIndex(
                name: "IX_documents_practice_stage_id",
                table: "documents");

            migrationBuilder.DropCheckConstraint(
                name: "ck_documents_print_status",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "order",
                table: "practice_type_document_requirements");

            migrationBuilder.DropColumn(
                name: "stage_order",
                table: "practice_type_document_requirements");

            migrationBuilder.DropColumn(
                name: "course",
                table: "practice_stages");

            migrationBuilder.DropColumn(
                name: "is_archived",
                table: "practice_stages");

            migrationBuilder.DropColumn(
                name: "planned_hours",
                table: "practice_stages");

            migrationBuilder.DropColumn(
                name: "semester",
                table: "practice_stages");

            migrationBuilder.DropColumn(
                name: "completed_hours",
                table: "participant_stages");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "due_date",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "is_required",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "practice_stage_id",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "print_status",
                table: "documents");
        }
    }
}
