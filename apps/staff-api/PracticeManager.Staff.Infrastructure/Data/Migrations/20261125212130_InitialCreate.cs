using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PracticeManager.Staff.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "college_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    short_name = table.Column<string>(type: "text", nullable: false),
                    legal_address = table.Column<string>(type: "text", nullable: false),
                    actual_address = table.Column<string>(type: "text", nullable: false),
                    phone = table.Column<string>(type: "text", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    director_position = table.Column<string>(type: "text", nullable: false),
                    director_position_genitive = table.Column<string>(type: "text", nullable: false),
                    director_full_name = table.Column<string>(type: "text", nullable: false),
                    director_name_genitive = table.Column<string>(type: "text", nullable: false),
                    director_short_name = table.Column<string>(type: "text", nullable: false),
                    director_authority = table.Column<string>(type: "text", nullable: false),
                    director_acting_form = table.Column<string>(type: "text", nullable: false),
                    city = table.Column<string>(type: "text", nullable: false),
                    program_level = table.Column<string>(type: "text", nullable: false),
                    program_kind = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_college_settings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "counters",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope = table.Column<string>(type: "text", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    value = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_counters", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "document_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    inn = table.Column<string>(type: "text", nullable: true),
                    ogrn = table.Column<string>(type: "text", nullable: true),
                    legal_address = table.Column<string>(type: "text", nullable: true),
                    actual_address = table.Column<string>(type: "text", nullable: true),
                    phone = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true),
                    contact_person = table.Column<string>(type: "text", nullable: true),
                    full_name = table.Column<string>(type: "text", nullable: true),
                    short_name = table.Column<string>(type: "text", nullable: true),
                    legal_form = table.Column<string>(type: "text", nullable: true),
                    legal_form_genitive = table.Column<string>(type: "text", nullable: true),
                    director_position = table.Column<string>(type: "text", nullable: true),
                    director_position_genitive = table.Column<string>(type: "text", nullable: true),
                    director_full_name = table.Column<string>(type: "text", nullable: true),
                    director_name_genitive = table.Column<string>(type: "text", nullable: true),
                    director_short_name = table.Column<string>(type: "text", nullable: true),
                    director_authority = table.Column<string>(type: "text", nullable: true),
                    director_acting_form = table.Column<string>(type: "text", nullable: true),
                    kpp = table.Column<string>(type: "text", nullable: true),
                    okpo = table.Column<string>(type: "text", nullable: true),
                    okved = table.Column<string>(type: "text", nullable: true),
                    postal_address = table.Column<string>(type: "text", nullable: true),
                    contact_person_position = table.Column<string>(type: "text", nullable: true),
                    contact_person_phone = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organizations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "practice_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "specialties",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    qualification = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_specialties", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "teachers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_name = table.Column<string>(type: "text", nullable: false),
                    first_name = table.Column<string>(type: "text", nullable: false),
                    middle_name = table.Column<string>(type: "text", nullable: true),
                    position = table.Column<string>(type: "text", nullable: true),
                    phone = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teachers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "document_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    document_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    practice_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    professional_module = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    file_name = table.Column<string>(type: "text", nullable: true),
                    file_path = table.Column<string>(type: "text", nullable: true),
                    placeholders_json = table.Column<string>(type: "jsonb", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    sha256 = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_templates", x => x.id);
                    table.ForeignKey(
                        name: "FK_document_templates_document_types_document_type_id",
                        column: x => x.document_type_id,
                        principalTable: "document_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_document_templates_practice_types_practice_type_id",
                        column: x => x.practice_type_id,
                        principalTable: "practice_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "practice_type_document_requirements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    practice_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_required = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_type_document_requirements", x => x.id);
                    table.ForeignKey(
                        name: "FK_practice_type_document_requirements_document_types_document~",
                        column: x => x.document_type_id,
                        principalTable: "document_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_practice_type_document_requirements_practice_types_practice~",
                        column: x => x.practice_type_id,
                        principalTable: "practice_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "professional_modules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    specialty_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_professional_modules", x => x.id);
                    table.ForeignKey(
                        name: "FK_professional_modules_specialties_specialty_id",
                        column: x => x.specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "student_groups",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    specialty_id = table.Column<Guid>(type: "uuid", nullable: false),
                    admission_year = table.Column<int>(type: "integer", nullable: false),
                    graduation_year = table.Column<int>(type: "integer", nullable: false),
                    education_form = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_groups", x => x.id);
                    table.ForeignKey(
                        name: "FK_student_groups_specialties_specialty_id",
                        column: x => x.specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    teacher_id = table.Column<Guid>(type: "uuid", nullable: true),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.CheckConstraint("ck_users_role", "\"role\" IN ('admin', 'teacher')");
                    table.ForeignKey(
                        name: "FK_users_teachers_teacher_id",
                        column: x => x.teacher_id,
                        principalTable: "teachers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "practice_catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    specialty_id = table.Column<Guid>(type: "uuid", nullable: false),
                    professional_module_id = table.Column<Guid>(type: "uuid", nullable: true),
                    practice_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    semester = table.Column<int>(type: "integer", nullable: false),
                    hours = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_catalog", x => x.id);
                    table.ForeignKey(
                        name: "FK_practice_catalog_practice_types_practice_type_id",
                        column: x => x.practice_type_id,
                        principalTable: "practice_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_practice_catalog_professional_modules_professional_module_id",
                        column: x => x.professional_module_id,
                        principalTable: "professional_modules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_practice_catalog_specialties_specialty_id",
                        column: x => x.specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "students",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_name = table.Column<string>(type: "text", nullable: false),
                    first_name = table.Column<string>(type: "text", nullable: false),
                    middle_name = table.Column<string>(type: "text", nullable: true),
                    full_name_dative = table.Column<string>(type: "text", nullable: true),
                    full_name_genitive = table.Column<string>(type: "text", nullable: true),
                    group_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_number = table.Column<string>(type: "text", nullable: true),
                    phone = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_students", x => x.id);
                    table.ForeignKey(
                        name: "FK_students_student_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "student_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_email = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    entity_type = table.Column<string>(type: "text", nullable: false),
                    entity_id = table.Column<string>(type: "text", nullable: false),
                    old_values_json = table.Column<string>(type: "jsonb", nullable: true),
                    new_values_json = table.Column<string>(type: "jsonb", nullable: true),
                    ip_address = table.Column<string>(type: "text", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    trace_id = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_audit_logs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "contracts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "text", nullable: false),
                    sign_date = table.Column<DateOnly>(type: "date", nullable: true),
                    valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                    valid_to = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    city = table.Column<string>(type: "text", nullable: false),
                    program_level = table.Column<string>(type: "text", nullable: false),
                    program_kind = table.Column<string>(type: "text", nullable: false),
                    program_code = table.Column<string>(type: "text", nullable: false),
                    program_name = table.Column<string>(type: "text", nullable: false),
                    qualification = table.Column<string>(type: "text", nullable: false),
                    rendered_values_json = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contracts", x => x.id);
                    table.CheckConstraint("ck_contracts_dates", "\"valid_from\" <= \"valid_to\"");
                    table.CheckConstraint("ck_contracts_status", "\"status\" IN ('draft', 'onApproval', 'active', 'expired', 'terminated')");
                    table.ForeignKey(
                        name: "FK_contracts_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracts_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "curriculum_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academic_year = table.Column<string>(type: "text", nullable: false),
                    specialty_id = table.Column<Guid>(type: "uuid", nullable: false),
                    admission_year = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    source_file_name = table.Column<string>(type: "text", nullable: true),
                    source_file_path = table.Column<string>(type: "text", nullable: true),
                    import_rows_json = table.Column<string>(type: "jsonb", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curriculum_plans", x => x.id);
                    table.CheckConstraint("ck_curriculum_plans_status", "\"status\" IN ('draft', 'active', 'archived')");
                    table.ForeignKey(
                        name: "FK_curriculum_plans_specialties_specialty_id",
                        column: x => x.specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_curriculum_plans_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    link = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.id);
                    table.ForeignKey(
                        name: "FK_notifications_students_student_id",
                        column: x => x.student_id,
                        principalTable: "students",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "contract_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "text", nullable: false),
                    file_path = table.Column<string>(type: "text", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<int>(type: "integer", nullable: false),
                    sha256 = table.Column<string>(type: "text", nullable: true),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contract_files", x => x.id);
                    table.CheckConstraint("ck_contract_files_kind", "\"kind\" IN ('generated', 'signedScan')");
                    table.CheckConstraint("ck_contract_files_version", "\"version\" >= 1");
                    table.ForeignKey(
                        name: "FK_contract_files_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_contract_files_users_uploaded_by_user_id",
                        column: x => x.uploaded_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "contract_premises",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    address = table.Column<string>(type: "text", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contract_premises", x => x.id);
                    table.ForeignKey(
                        name: "FK_contract_premises_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "curriculum_practices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    curriculum_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    professional_module_id = table.Column<Guid>(type: "uuid", nullable: true),
                    practice_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    semester = table.Column<int>(type: "integer", nullable: false),
                    course = table.Column<int>(type: "integer", nullable: true),
                    hours = table.Column<int>(type: "integer", nullable: false),
                    planned_start = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_end = table.Column<DateOnly>(type: "date", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_curriculum_practices", x => x.id);
                    table.ForeignKey(
                        name: "FK_curriculum_practices_curriculum_plans_curriculum_plan_id",
                        column: x => x.curriculum_plan_id,
                        principalTable: "curriculum_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_curriculum_practices_practice_types_practice_type_id",
                        column: x => x.practice_type_id,
                        principalTable: "practice_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_curriculum_practices_professional_modules_professional_modu~",
                        column: x => x.professional_module_id,
                        principalTable: "professional_modules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "practices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_id = table.Column<Guid>(type: "uuid", nullable: false),
                    teacher_id = table.Column<Guid>(type: "uuid", nullable: true),
                    practice_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    professional_module = table.Column<string>(type: "text", nullable: true),
                    course = table.Column<int>(type: "integer", nullable: true),
                    hours = table.Column<int>(type: "integer", nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    curriculum_practice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    academic_year = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practices", x => x.id);
                    table.CheckConstraint("ck_practices_dates", "\"start_date\" <= \"end_date\"");
                    table.CheckConstraint("ck_practices_status", "\"status\" IN ('draft', 'planned', 'active', 'completed', 'cancelled')");
                    table.ForeignKey(
                        name: "FK_practices_curriculum_practices_curriculum_practice_id",
                        column: x => x.curriculum_practice_id,
                        principalTable: "curriculum_practices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_practices_practice_types_practice_type_id",
                        column: x => x.practice_type_id,
                        principalTable: "practice_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_practices_student_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "student_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_practices_teachers_teacher_id",
                        column: x => x.teacher_id,
                        principalTable: "teachers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "practice_contracts",
                columns: table => new
                {
                    practice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_contracts", x => new { x.practice_id, x.contract_id });
                    table.ForeignKey(
                        name: "FK_practice_contracts_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_practice_contracts_practices_practice_id",
                        column: x => x.practice_id,
                        principalTable: "practices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "practice_stages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    practice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    planned_start = table.Column<DateOnly>(type: "date", nullable: true),
                    planned_end = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_stages", x => x.id);
                    table.ForeignKey(
                        name: "FK_practice_stages_practices_practice_id",
                        column: x => x.practice_id,
                        principalTable: "practices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "practice_participants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    practice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    external_supervisor_name = table.Column<string>(type: "text", nullable: true),
                    external_supervisor_phone = table.Column<string>(type: "text", nullable: true),
                    external_supervisor_position = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    result = table.Column<string>(type: "text", nullable: true),
                    progress_percent = table.Column<int>(type: "integer", nullable: false),
                    current_stage_id = table.Column<Guid>(type: "uuid", nullable: true),
                    place_type = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_practice_participants", x => x.id);
                    table.CheckConstraint("ck_participants_place_type", "\"place_type\" IS NULL OR \"place_type\" IN ('organization', 'college')");
                    table.CheckConstraint("ck_participants_progress", "\"progress_percent\" BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_participants_status", "\"status\" IN ('assigned', 'notStarted', 'inProgress', 'completed', 'failed')");
                    table.ForeignKey(
                        name: "FK_practice_participants_organizations_organization_id",
                        column: x => x.organization_id,
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_practice_participants_practice_stages_current_stage_id",
                        column: x => x.current_stage_id,
                        principalTable: "practice_stages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_practice_participants_practices_practice_id",
                        column: x => x.practice_id,
                        principalTable: "practices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_practice_participants_students_student_id",
                        column: x => x.student_id,
                        principalTable: "students",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    teacher_id = table.Column<Guid>(type: "uuid", nullable: true),
                    grade = table.Column<string>(type: "text", nullable: true),
                    result = table.Column<string>(type: "text", nullable: false),
                    comment = table.Column<string>(type: "text", nullable: true),
                    assessed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    assessed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessments", x => x.id);
                    table.CheckConstraint("ck_assessments_grade", "\"grade\" IS NULL OR \"grade\" IN ('5', '4', '3', '2', 'зачтено', 'не зачтено')");
                    table.CheckConstraint("ck_assessments_result", "\"result\" IN ('notAssessed', 'passed', 'failed')");
                    table.ForeignKey(
                        name: "FK_assessments_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assessments_teachers_teacher_id",
                        column: x => x.teacher_id,
                        principalTable: "teachers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_assessments_users_assessed_by_user_id",
                        column: x => x.assessed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "diary_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    work_description = table.Column<string>(type: "text", nullable: false),
                    supervisor_mark = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_diary_entries", x => x.id);
                    table.ForeignKey(
                        name: "FK_diary_entries_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "participant_stages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stage_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_participant_stages", x => x.id);
                    table.CheckConstraint("ck_participant_stages_status", "\"status\" IN ('notStarted', 'inProgress', 'completed')");
                    table.ForeignKey(
                        name: "FK_participant_stages_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_participant_stages_practice_stages_stage_id",
                        column: x => x.stage_id,
                        principalTable: "practice_stages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    practice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    deadline = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    teacher_comment = table.Column<string>(type: "text", nullable: true),
                    is_group = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    group_task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tasks", x => x.id);
                    table.CheckConstraint("ck_tasks_status", "\"status\" IN ('assigned', 'inProgress', 'submitted', 'accepted', 'returned')");
                    table.ForeignKey(
                        name: "FK_tasks_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tasks_practices_practice_id",
                        column: x => x.practice_id,
                        principalTable: "practices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tasks_users_reviewed_by_user_id",
                        column: x => x.reviewed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "document_reviews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reviewer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decision = table.Column<string>(type: "text", nullable: false),
                    comment = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_reviews", x => x.id);
                    table.CheckConstraint("ck_document_reviews_decision", "\"decision\" IN ('accept', 'return')");
                    table.ForeignKey(
                        name: "FK_document_reviews_users_reviewer_user_id",
                        column: x => x.reviewer_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "text", nullable: false),
                    file_path = table.Column<string>(type: "text", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<int>(type: "integer", nullable: false),
                    sha256 = table.Column<string>(type: "text", nullable: true),
                    source = table.Column<string>(type: "text", nullable: false),
                    teacher_comment = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_versions", x => x.id);
                    table.CheckConstraint("ck_document_versions_number", "\"version_number\" >= 1");
                    table.CheckConstraint("ck_document_versions_source", "\"source\" IN ('generated', 'uploaded', 'seed')");
                    table.ForeignKey(
                        name: "FK_document_versions_users_reviewed_by_user_id",
                        column: x => x.reviewed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: true),
                    document_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "text", nullable: true),
                    current_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documents", x => x.id);
                    table.CheckConstraint("ck_documents_status", "\"status\" IN ('notUploaded', 'draft', 'submitted', 'returned', 'accepted')");
                    table.ForeignKey(
                        name: "FK_documents_document_templates_template_id",
                        column: x => x.template_id,
                        principalTable: "document_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_documents_document_types_document_type_id",
                        column: x => x.document_type_id,
                        principalTable: "document_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documents_document_versions_current_version_id",
                        column: x => x.current_version_id,
                        principalTable: "document_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_documents_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_documents_users_reviewed_by_user_id",
                        column: x => x.reviewed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessments_assessed_by_user_id",
                table: "assessments",
                column: "assessed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_participant_id",
                table: "assessments",
                column: "participant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessments_teacher_id",
                table: "assessments",
                column: "teacher_id");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_created_at",
                table: "audit_logs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_entity_type_entity_id",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_user_id",
                table: "audit_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_contract_files_contract_id_kind_version",
                table: "contract_files",
                columns: new[] { "contract_id", "kind", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contract_files_uploaded_by_user_id",
                table: "contract_files",
                column: "uploaded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_contract_premises_contract_id",
                table: "contract_premises",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracts_created_by_user_id",
                table: "contracts",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_contracts_organization_id_number",
                table: "contracts",
                columns: new[] { "organization_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contracts_status_valid_to",
                table: "contracts",
                columns: new[] { "status", "valid_to" });

            migrationBuilder.CreateIndex(
                name: "IX_counters_scope_year",
                table: "counters",
                columns: new[] { "scope", "year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_plans_created_by_user_id",
                table: "curriculum_plans",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_plans_specialty_id_admission_year_academic_year",
                table: "curriculum_plans",
                columns: new[] { "specialty_id", "admission_year", "academic_year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_practices_curriculum_plan_id",
                table: "curriculum_practices",
                column: "curriculum_plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_practices_curriculum_plan_id_professional_module~",
                table: "curriculum_practices",
                columns: new[] { "curriculum_plan_id", "professional_module_id", "practice_type_id", "semester" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_practices_practice_type_id",
                table: "curriculum_practices",
                column: "practice_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_curriculum_practices_professional_module_id",
                table: "curriculum_practices",
                column: "professional_module_id");

            migrationBuilder.CreateIndex(
                name: "IX_diary_entries_participant_id",
                table: "diary_entries",
                column: "participant_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_reviews_document_id",
                table: "document_reviews",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_reviews_document_id_created_at",
                table: "document_reviews",
                columns: new[] { "document_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_document_reviews_document_version_id",
                table: "document_reviews",
                column: "document_version_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_reviews_reviewer_user_id",
                table: "document_reviews",
                column: "reviewer_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_templates_code_version",
                table: "document_templates",
                columns: new[] { "code", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_templates_document_type_id",
                table: "document_templates",
                column: "document_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_templates_practice_type_id",
                table: "document_templates",
                column: "practice_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_types_code",
                table: "document_types",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_versions_document_id_version_number",
                table: "document_versions",
                columns: new[] { "document_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_versions_reviewed_by_user_id",
                table: "document_versions",
                column: "reviewed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_documents_current_version_id",
                table: "documents",
                column: "current_version_id");

            migrationBuilder.CreateIndex(
                name: "IX_documents_document_type_id",
                table: "documents",
                column: "document_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_documents_participant_id",
                table: "documents",
                column: "participant_id");

            migrationBuilder.CreateIndex(
                name: "IX_documents_reviewed_by_user_id",
                table: "documents",
                column: "reviewed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_documents_status",
                table: "documents",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_documents_template_id",
                table: "documents",
                column: "template_id");

            migrationBuilder.CreateIndex(
                name: "IX_notifications_student_id",
                table: "notifications",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "IX_organizations_inn",
                table: "organizations",
                column: "inn");

            migrationBuilder.CreateIndex(
                name: "IX_organizations_name",
                table: "organizations",
                column: "name");

            migrationBuilder.CreateIndex(
                name: "IX_participant_stages_participant_id_stage_id",
                table: "participant_stages",
                columns: new[] { "participant_id", "stage_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_participant_stages_stage_id",
                table: "participant_stages",
                column: "stage_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_catalog_practice_type_id",
                table: "practice_catalog",
                column: "practice_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_catalog_professional_module_id",
                table: "practice_catalog",
                column: "professional_module_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_catalog_specialty_id",
                table: "practice_catalog",
                column: "specialty_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_contracts_contract_id",
                table: "practice_contracts",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_participants_current_stage_id",
                table: "practice_participants",
                column: "current_stage_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_participants_organization_id",
                table: "practice_participants",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_participants_practice_id_organization_id",
                table: "practice_participants",
                columns: new[] { "practice_id", "organization_id" });

            migrationBuilder.CreateIndex(
                name: "IX_practice_participants_practice_id_student_id",
                table: "practice_participants",
                columns: new[] { "practice_id", "student_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_practice_participants_student_id",
                table: "practice_participants",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_stages_practice_id_order",
                table: "practice_stages",
                columns: new[] { "practice_id", "order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_practice_type_document_requirements_document_type_id",
                table: "practice_type_document_requirements",
                column: "document_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_practice_type_document_requirements_practice_type_id_docume~",
                table: "practice_type_document_requirements",
                columns: new[] { "practice_type_id", "document_type_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_practices_curriculum_practice_id",
                table: "practices",
                column: "curriculum_practice_id");

            migrationBuilder.CreateIndex(
                name: "IX_practices_group_id",
                table: "practices",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_practices_practice_type_id",
                table: "practices",
                column: "practice_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_practices_start_date_end_date",
                table: "practices",
                columns: new[] { "start_date", "end_date" });

            migrationBuilder.CreateIndex(
                name: "IX_practices_teacher_id",
                table: "practices",
                column: "teacher_id");

            migrationBuilder.CreateIndex(
                name: "IX_professional_modules_code_specialty_id",
                table: "professional_modules",
                columns: new[] { "code", "specialty_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_professional_modules_specialty_id",
                table: "professional_modules",
                column: "specialty_id");

            migrationBuilder.CreateIndex(
                name: "IX_specialties_code",
                table: "specialties",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_student_groups_specialty_id",
                table: "student_groups",
                column: "specialty_id");

            migrationBuilder.CreateIndex(
                name: "IX_students_group_id",
                table: "students",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_students_last_name_first_name",
                table: "students",
                columns: new[] { "last_name", "first_name" });

            migrationBuilder.CreateIndex(
                name: "IX_tasks_participant_id",
                table: "tasks",
                column: "participant_id");

            migrationBuilder.CreateIndex(
                name: "IX_tasks_practice_id",
                table: "tasks",
                column: "practice_id");

            migrationBuilder.CreateIndex(
                name: "IX_tasks_reviewed_by_user_id",
                table: "tasks",
                column: "reviewed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_tasks_status_deadline",
                table: "tasks",
                columns: new[] { "status", "deadline" });

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_teacher_id",
                table: "users",
                column: "teacher_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_document_reviews_document_versions_document_version_id",
                table: "document_reviews",
                column: "document_version_id",
                principalTable: "document_versions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_document_reviews_documents_document_id",
                table: "document_reviews",
                column: "document_id",
                principalTable: "documents",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_document_versions_documents_document_id",
                table: "document_versions",
                column: "document_id",
                principalTable: "documents",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_practice_participants_participant_id",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_users_teachers_teacher_id",
                table: "users");

            migrationBuilder.DropForeignKey(
                name: "FK_document_versions_users_reviewed_by_user_id",
                table: "document_versions");

            migrationBuilder.DropForeignKey(
                name: "FK_documents_users_reviewed_by_user_id",
                table: "documents");

            migrationBuilder.DropForeignKey(
                name: "FK_document_templates_practice_types_practice_type_id",
                table: "document_templates");

            migrationBuilder.DropForeignKey(
                name: "FK_documents_document_versions_current_version_id",
                table: "documents");

            migrationBuilder.DropTable(
                name: "assessments");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "college_settings");

            migrationBuilder.DropTable(
                name: "contract_files");

            migrationBuilder.DropTable(
                name: "contract_premises");

            migrationBuilder.DropTable(
                name: "counters");

            migrationBuilder.DropTable(
                name: "diary_entries");

            migrationBuilder.DropTable(
                name: "document_reviews");

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "participant_stages");

            migrationBuilder.DropTable(
                name: "practice_catalog");

            migrationBuilder.DropTable(
                name: "practice_contracts");

            migrationBuilder.DropTable(
                name: "practice_type_document_requirements");

            migrationBuilder.DropTable(
                name: "tasks");

            migrationBuilder.DropTable(
                name: "contracts");

            migrationBuilder.DropTable(
                name: "practice_participants");

            migrationBuilder.DropTable(
                name: "organizations");

            migrationBuilder.DropTable(
                name: "practice_stages");

            migrationBuilder.DropTable(
                name: "students");

            migrationBuilder.DropTable(
                name: "practices");

            migrationBuilder.DropTable(
                name: "curriculum_practices");

            migrationBuilder.DropTable(
                name: "student_groups");

            migrationBuilder.DropTable(
                name: "curriculum_plans");

            migrationBuilder.DropTable(
                name: "professional_modules");

            migrationBuilder.DropTable(
                name: "specialties");

            migrationBuilder.DropTable(
                name: "teachers");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "practice_types");

            migrationBuilder.DropTable(
                name: "document_versions");

            migrationBuilder.DropTable(
                name: "documents");

            migrationBuilder.DropTable(
                name: "document_templates");

            migrationBuilder.DropTable(
                name: "document_types");
        }
    }
}
