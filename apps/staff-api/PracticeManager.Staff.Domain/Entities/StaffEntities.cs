using PracticeManager.Staff.Domain.Enums;

namespace PracticeManager.Staff.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? TeacherId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
}

public class ProfessionalModule
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? SpecialtyId { get; set; }
    public string? Description { get; set; }
}

public class PracticeCatalogItem
{
    public Guid Id { get; set; }
    public Guid SpecialtyId { get; set; }
    public Guid? ProfessionalModuleId { get; set; }
    public Guid? PracticeTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Semester { get; set; }
    public int Hours { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CurriculumPlan
{
    public Guid Id { get; set; }
    public string AcademicYear { get; set; } = string.Empty;
    public Guid SpecialtyId { get; set; }
    public int AdmissionYear { get; set; }
    public PlanStatus Status { get; set; } = PlanStatus.draft;
    public string? SourceFileName { get; set; }
    public string? SourceFilePath { get; set; }
    public string? ImportRowsJson { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedByUserId { get; set; }
}

public class CurriculumPractice
{
    public Guid Id { get; set; }
    public Guid CurriculumPlanId { get; set; }
    public Guid? ProfessionalModuleId { get; set; }
    public Guid? PracticeTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Semester { get; set; }
    public int? Course { get; set; }
    public int Hours { get; set; }
    public DateOnly? PlannedStart { get; set; }
    public DateOnly? PlannedEnd { get; set; }
    public int SortOrder { get; set; }
}

public class ContractEntity
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateOnly? SignDate { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.draft;
    public string City { get; set; } = string.Empty;
    public string ProgramLevel { get; set; } = string.Empty;
    public string ProgramKind { get; set; } = string.Empty;
    public string ProgramCode { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public string? RenderedValuesJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedByUserId { get; set; }
}

public class ContractPremise
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class ContractFile
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public ContractFileKind Kind { get; set; }
    public int Version { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public string? Sha256 { get; set; }
    public Guid? UploadedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class PracticeContract
{
    public Guid PracticeId { get; set; }
    public Guid ContractId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class CollegeSettings
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string LegalAddress { get; set; } = string.Empty;
    public string ActualAddress { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DirectorPosition { get; set; } = string.Empty;
    public string DirectorPositionGenitive { get; set; } = string.Empty;
    public string DirectorFullName { get; set; } = string.Empty;
    public string DirectorNameGenitive { get; set; } = string.Empty;
    public string DirectorShortName { get; set; } = string.Empty;
    public string DirectorAuthority { get; set; } = string.Empty;
    public string DirectorActingForm { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string ProgramLevel { get; set; } = string.Empty;
    public string ProgramKind { get; set; } = string.Empty;
    public string? CollegeType { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class ContractParticipant
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public Guid ParticipantId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class Counter
{
    public Guid Id { get; set; }
    public string Scope { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Value { get; set; }
}

public class DocumentReview
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public Guid DocumentVersionId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public ReviewDecision Decision { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class PracticeTypeDocumentRequirement
{
    public Guid Id { get; set; }
    public Guid PracticeTypeId { get; set; }
    public Guid DocumentTypeId { get; set; }
    public bool IsRequired { get; set; } = true;
    public int Order { get; set; }
    public int? StageOrder { get; set; }
}

public class AuditLog
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? TraceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}