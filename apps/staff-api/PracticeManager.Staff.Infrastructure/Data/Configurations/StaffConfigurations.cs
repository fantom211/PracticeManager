using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PracticeManager.Staff.Domain.Entities;

namespace PracticeManager.Staff.Infrastructure.Data.Configurations;

internal sealed class AppUserConfig : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.Email, "email");
        b.Column(x => x.PasswordHash, "password_hash");
        b.Property(x => x.Role).HasConversion<string>().HasColumnName("role");
        b.Column(x => x.IsActive, "is_active");
        b.Column(x => x.TeacherId, "teacher_id");
        b.Column(x => x.DisplayName, "display_name");
        b.Column(x => x.CreatedAt, "created_at");
        b.Column(x => x.LastLoginAt, "last_login_at");
        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.TeacherId).IsUnique();
    }
}

internal sealed class ProfessionalModuleConfig : IEntityTypeConfiguration<ProfessionalModule>
{
    public void Configure(EntityTypeBuilder<ProfessionalModule> b)
    {
        b.ToTable("professional_modules");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.Code, "code");
        b.Column(x => x.Name, "name");
        b.Column(x => x.SpecialtyId, "specialty_id");
        b.Column(x => x.Description, "description");
        b.HasIndex(x => new { x.Code, x.SpecialtyId }).IsUnique();
    }
}

internal sealed class PracticeCatalogItemConfig : IEntityTypeConfiguration<PracticeCatalogItem>
{
    public void Configure(EntityTypeBuilder<PracticeCatalogItem> b)
    {
        b.ToTable("practice_catalog");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.SpecialtyId, "specialty_id");
        b.Column(x => x.ProfessionalModuleId, "professional_module_id");
        b.Column(x => x.PracticeTypeId, "practice_type_id");
        b.Column(x => x.Name, "name");
        b.Column(x => x.Semester, "semester");
        b.Column(x => x.Hours, "hours");
        b.Column(x => x.IsActive, "is_active");
    }
}

internal sealed class CurriculumPlanConfig : IEntityTypeConfiguration<CurriculumPlan>
{
    public void Configure(EntityTypeBuilder<CurriculumPlan> b)
    {
        b.ToTable("curriculum_plans");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.AcademicYear, "academic_year");
        b.Column(x => x.SpecialtyId, "specialty_id");
        b.Column(x => x.AdmissionYear, "admission_year");
        b.Property(x => x.Status).HasConversion<string>().HasColumnName("status");
        b.Column(x => x.SourceFileName, "source_file_name");
        b.Column(x => x.SourceFilePath, "source_file_path");
        b.Jsonb(x => x.ImportRowsJson, "import_rows_json");
        b.Column(x => x.Notes, "notes");
        b.Column(x => x.CreatedAt, "created_at");
        b.Column(x => x.UpdatedAt, "updated_at");
        b.Column(x => x.CreatedByUserId, "created_by_user_id");
        b.HasIndex(x => new { x.SpecialtyId, x.AdmissionYear, x.AcademicYear }).IsUnique();
        b.UseXminAsConcurrencyToken();
    }
}

internal sealed class CurriculumPracticeConfig : IEntityTypeConfiguration<CurriculumPractice>
{
    public void Configure(EntityTypeBuilder<CurriculumPractice> b)
    {
        b.ToTable("curriculum_practices");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.CurriculumPlanId, "curriculum_plan_id");
        b.Column(x => x.ProfessionalModuleId, "professional_module_id");
        b.Column(x => x.PracticeTypeId, "practice_type_id");
        b.Column(x => x.Name, "name");
        b.Column(x => x.Semester, "semester");
        b.Column(x => x.Course, "course");
        b.Column(x => x.Hours, "hours");
        b.Column(x => x.PlannedStart, "planned_start");
        b.Column(x => x.PlannedEnd, "planned_end");
        b.Column(x => x.SortOrder, "sort_order");
        b.HasIndex(x => new { x.CurriculumPlanId, x.ProfessionalModuleId, x.PracticeTypeId, x.Semester }).IsUnique();
    }
}

internal sealed class ContractConfig : IEntityTypeConfiguration<ContractEntity>
{
    public void Configure(EntityTypeBuilder<ContractEntity> b)
    {
        b.ToTable("contracts");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.OrganizationId, "organization_id");
        b.Column(x => x.Number, "number");
        b.Column(x => x.SignDate, "sign_date");
        b.Column(x => x.ValidFrom, "valid_from");
        b.Column(x => x.ValidTo, "valid_to");
        b.Property(x => x.Status).HasConversion<string>().HasColumnName("status");
        b.Column(x => x.City, "city");
        b.Column(x => x.ProgramLevel, "program_level");
        b.Column(x => x.ProgramKind, "program_kind");
        b.Column(x => x.ProgramCode, "program_code");
        b.Column(x => x.ProgramName, "program_name");
        b.Column(x => x.Qualification, "qualification");
        b.Jsonb(x => x.RenderedValuesJson, "rendered_values_json");
        b.Column(x => x.CreatedAt, "created_at");
        b.Column(x => x.UpdatedAt, "updated_at");
        b.Column(x => x.CreatedByUserId, "created_by_user_id");
        b.HasIndex(x => new { x.OrganizationId, x.Number }).IsUnique();
        b.HasIndex(x => new { x.Status, x.ValidTo });
        b.UseXminAsConcurrencyToken();
    }
}

internal sealed class ContractPremiseConfig : IEntityTypeConfiguration<ContractPremise>
{
    public void Configure(EntityTypeBuilder<ContractPremise> b)
    {
        b.ToTable("contract_premises");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.ContractId, "contract_id");
        b.Column(x => x.Name, "name");
        b.Column(x => x.Address, "address");
        b.Column(x => x.SortOrder, "sort_order");
        b.HasIndex(x => x.ContractId);
    }
}

internal sealed class ContractFileConfig : IEntityTypeConfiguration<ContractFile>
{
    public void Configure(EntityTypeBuilder<ContractFile> b)
    {
        b.ToTable("contract_files");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.ContractId, "contract_id");
        b.Property(x => x.Kind).HasConversion<string>().HasColumnName("kind");
        b.Column(x => x.Version, "version");
        b.Column(x => x.FileName, "file_name");
        b.Column(x => x.FilePath, "file_path");
        b.Column(x => x.ContentType, "content_type");
        b.Column(x => x.SizeBytes, "size_bytes");
        b.Column(x => x.Sha256, "sha256");
        b.Column(x => x.UploadedByUserId, "uploaded_by_user_id");
        b.Column(x => x.CreatedAt, "created_at");
        b.HasIndex(x => new { x.ContractId, x.Kind, x.Version }).IsUnique();
    }
}

internal sealed class PracticeContractConfig : IEntityTypeConfiguration<PracticeContract>
{
    public void Configure(EntityTypeBuilder<PracticeContract> b)
    {
        b.ToTable("practice_contracts");
        b.HasKey(x => new { x.PracticeId, x.ContractId });
        b.Column(x => x.PracticeId, "practice_id");
        b.Column(x => x.ContractId, "contract_id");
        b.Column(x => x.CreatedAt, "created_at");
        b.HasIndex(x => x.ContractId);
    }
}

internal sealed class CollegeSettingsConfig : IEntityTypeConfiguration<CollegeSettings>
{
    public void Configure(EntityTypeBuilder<CollegeSettings> b)
    {
        b.ToTable("college_settings");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.FullName, "full_name");
        b.Column(x => x.ShortName, "short_name");
        b.Column(x => x.LegalAddress, "legal_address");
        b.Column(x => x.ActualAddress, "actual_address");
        b.Column(x => x.Phone, "phone");
        b.Column(x => x.Email, "email");
        b.Column(x => x.DirectorPosition, "director_position");
        b.Column(x => x.DirectorPositionGenitive, "director_position_genitive");
        b.Column(x => x.DirectorFullName, "director_full_name");
        b.Column(x => x.DirectorNameGenitive, "director_name_genitive");
        b.Column(x => x.DirectorShortName, "director_short_name");
        b.Column(x => x.DirectorAuthority, "director_authority");
        b.Column(x => x.DirectorActingForm, "director_acting_form");
        b.Column(x => x.City, "city");
        b.Column(x => x.ProgramLevel, "program_level");
        b.Column(x => x.ProgramKind, "program_kind");
        b.Column(x => x.CollegeType, "college_type");
        b.Column(x => x.UpdatedAt, "updated_at");
    }
}

internal sealed class CounterConfig : IEntityTypeConfiguration<Counter>
{
    public void Configure(EntityTypeBuilder<Counter> b)
    {
        b.ToTable("counters");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.Scope, "scope");
        b.Column(x => x.Year, "year");
        b.Column(x => x.Value, "value");
        b.HasIndex(x => new { x.Scope, x.Year }).IsUnique();
    }
}

internal sealed class DocumentReviewConfig : IEntityTypeConfiguration<DocumentReview>
{
    public void Configure(EntityTypeBuilder<DocumentReview> b)
    {
        b.ToTable("document_reviews");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.DocumentId, "document_id");
        b.Column(x => x.DocumentVersionId, "document_version_id");
        b.Column(x => x.ReviewerUserId, "reviewer_user_id");
        b.Property(x => x.Decision).HasConversion<string>().HasColumnName("decision");
        b.Column(x => x.Comment, "comment");
        b.Column(x => x.CreatedAt, "created_at");
        b.HasIndex(x => x.DocumentId);
    }
}

internal sealed class PracticeTypeDocumentRequirementConfig : IEntityTypeConfiguration<PracticeTypeDocumentRequirement>
{
    public void Configure(EntityTypeBuilder<PracticeTypeDocumentRequirement> b)
    {
        b.ToTable("practice_type_document_requirements");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.PracticeTypeId, "practice_type_id");
        b.Column(x => x.DocumentTypeId, "document_type_id");
        b.Column(x => x.IsRequired, "is_required");
        b.HasIndex(x => new { x.PracticeTypeId, x.DocumentTypeId }).IsUnique();
    }
}

internal sealed class AuditLogConfig : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.HasKey(x => x.Id);
        b.Column(x => x.Id, "id");
        b.Column(x => x.UserId, "user_id");
        b.Column(x => x.UserEmail, "user_email");
        b.Column(x => x.Role, "role");
        b.Column(x => x.Action, "action");
        b.Column(x => x.EntityType, "entity_type");
        b.Column(x => x.EntityId, "entity_id");
        b.Jsonb(x => x.OldValuesJson, "old_values_json");
        b.Jsonb(x => x.NewValuesJson, "new_values_json");
        b.Column(x => x.IpAddress, "ip_address");
        b.Column(x => x.UserAgent, "user_agent");
        b.Column(x => x.TraceId, "trace_id");
        b.Column(x => x.CreatedAt, "created_at");
        b.HasIndex(x => x.CreatedAt);
        b.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}
