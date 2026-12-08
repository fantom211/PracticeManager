using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PracticeManager.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class StudentWorkspaceModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurriculumPracticeId",
                table: "practices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProfessionalModuleId",
                table: "practices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlannedHours",
                table: "practice_stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CompletedHours",
                table: "participant_stages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsRequired",
                table: "documents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "PracticeStageId",
                table: "documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintStatus",
                table: "documents",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "NotSubmitted");

            migrationBuilder.AddColumn<bool>(
                name: "GenerationEnabled",
                table: "document_types",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "curricula",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecialtyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AdmissionYear = table.Column<int>(type: "integer", nullable: false),
                    GraduationYear = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curricula", x => x.Id);
                    table.ForeignKey(
                        name: "FK_curricula_specialties_SpecialtyId",
                        column: x => x.SpecialtyId,
                        principalTable: "specialties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "practice_type_document_types",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PracticeTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    StageOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_type_document_types", x => x.Id);
                    table.ForeignKey(
                        name: "FK_practice_type_document_types_document_types_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "document_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_practice_type_document_types_practice_types_PracticeTypeId",
                        column: x => x.PracticeTypeId,
                        principalTable: "practice_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "professional_modules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CurriculumId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_professional_modules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_professional_modules_curricula_CurriculumId",
                        column: x => x.CurriculumId,
                        principalTable: "curricula",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "curriculum_practices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfessionalModuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PracticeTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Course = table.Column<int>(type: "integer", nullable: false),
                    Semester = table.Column<int>(type: "integer", nullable: false),
                    TotalHours = table.Column<int>(type: "integer", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curriculum_practices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_curriculum_practices_practice_types_PracticeTypeId",
                        column: x => x.PracticeTypeId,
                        principalTable: "practice_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_curriculum_practices_professional_modules_ProfessionalModul~",
                        column: x => x.ProfessionalModuleId,
                        principalTable: "professional_modules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assignment_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PracticeTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurriculumPracticeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    InstructorContent = table.Column<string>(type: "text", nullable: false),
                    Requirements = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignment_templates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assignment_templates_curriculum_practices_CurriculumPractic~",
                        column: x => x.CurriculumPracticeId,
                        principalTable: "curriculum_practices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_assignment_templates_practice_types_PracticeTypeId",
                        column: x => x.PracticeTypeId,
                        principalTable: "practice_types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "participant_assignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    InstructorContent = table.Column<string>(type: "text", nullable: false),
                    Requirements = table.Column<string>(type: "text", nullable: false),
                    TemplateVersion = table.Column<int>(type: "integer", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedTasks = table.Column<string>(type: "text", nullable: true),
                    AcquiredSkills = table.Column<string>(type: "text", nullable: true),
                    DidacticUnits = table.Column<string>(type: "text", nullable: true),
                    ReportUpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReportSubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_participant_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_participant_assignments_assignment_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "assignment_templates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_participant_assignments_practice_participants_ParticipantId",
                        column: x => x.ParticipantId,
                        principalTable: "practice_participants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_practices_CurriculumPracticeId",
                table: "practices",
                column: "CurriculumPracticeId");

            migrationBuilder.CreateIndex(
                name: "IX_practices_ProfessionalModuleId",
                table: "practices",
                column: "ProfessionalModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_PracticeStageId",
                table: "documents",
                column: "PracticeStageId");

            migrationBuilder.CreateIndex(
                name: "IX_assignment_templates_CurriculumPracticeId_Version",
                table: "assignment_templates",
                columns: new[] { "CurriculumPracticeId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assignment_templates_PracticeTypeId",
                table: "assignment_templates",
                column: "PracticeTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_curricula_SpecialtyId_AdmissionYear",
                table: "curricula",
                columns: new[] { "SpecialtyId", "AdmissionYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_practices_PracticeTypeId",
                table: "curriculum_practices",
                column: "PracticeTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_practices_ProfessionalModuleId_Order",
                table: "curriculum_practices",
                columns: new[] { "ProfessionalModuleId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_participant_assignments_ParticipantId",
                table: "participant_assignments",
                column: "ParticipantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_participant_assignments_TemplateId",
                table: "participant_assignments",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_practice_type_document_types_DocumentTypeId",
                table: "practice_type_document_types",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_practice_type_document_types_PracticeTypeId_DocumentTypeId",
                table: "practice_type_document_types",
                columns: new[] { "PracticeTypeId", "DocumentTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_professional_modules_CurriculumId_Code",
                table: "professional_modules",
                columns: new[] { "CurriculumId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_documents_practice_stages_PracticeStageId",
                table: "documents",
                column: "PracticeStageId",
                principalTable: "practice_stages",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_practices_curriculum_practices_CurriculumPracticeId",
                table: "practices",
                column: "CurriculumPracticeId",
                principalTable: "curriculum_practices",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_practices_professional_modules_ProfessionalModuleId",
                table: "practices",
                column: "ProfessionalModuleId",
                principalTable: "professional_modules",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_practice_stages_PracticeStageId",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_practices_curriculum_practices_CurriculumPracticeId",
                table: "practices");

            migrationBuilder.DropForeignKey(
                name: "FK_practices_professional_modules_ProfessionalModuleId",
                table: "practices");

            migrationBuilder.DropTable(
                name: "participant_assignments");

            migrationBuilder.DropTable(
                name: "practice_type_document_types");

            migrationBuilder.DropTable(
                name: "assignment_templates");

            migrationBuilder.DropTable(
                name: "curriculum_practices");

            migrationBuilder.DropTable(
                name: "professional_modules");

            migrationBuilder.DropTable(
                name: "curricula");

            migrationBuilder.DropIndex(
                name: "IX_practices_CurriculumPracticeId",
                table: "practices");

            migrationBuilder.DropIndex(
                name: "IX_practices_ProfessionalModuleId",
                table: "practices");

            migrationBuilder.DropIndex(
                name: "IX_documents_PracticeStageId",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "CurriculumPracticeId",
                table: "practices");

            migrationBuilder.DropColumn(
                name: "ProfessionalModuleId",
                table: "practices");

            migrationBuilder.DropColumn(
                name: "PlannedHours",
                table: "practice_stages");

            migrationBuilder.DropColumn(
                name: "CompletedHours",
                table: "participant_stages");

            migrationBuilder.DropColumn(
                name: "IsRequired",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "PracticeStageId",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "PrintStatus",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "GenerationEnabled",
                table: "document_types");
        }
    }
}
