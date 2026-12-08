namespace PracticeManager.Api.Services.ExternalApis;

internal sealed record StaffBindings(Guid LocalStudentId, Guid StudentId, bool AllowUnmappedFixtures,
    Dictionary<Guid, StaffParticipantBinding> Participants, Dictionary<Guid, Guid> Documents);
internal sealed record StaffParticipantBinding(Guid ParticipantId, int[]? PlannedHours, int[]? CompletedHours);
internal sealed record StaffStudent(Guid Id, string LastName, string FirstName, string? MiddleName,
    string? FullNameDative, string? FullNameGenitive, string? StudentNumber, string? Phone, string? Email, Guid GroupId);
internal sealed record StaffGroup(Guid Id, string Name, Guid SpecialtyId, int AdmissionYear, int GraduationYear);
internal sealed record StaffSpecialty(Guid Id, string Code, string Name);
internal sealed record StaffPractice(Guid Id, Guid GroupId, Guid? TeacherId, Guid? PracticeTypeId,
    Guid? CurriculumPracticeId, string Name, string Status, int? Course, int? Hours, DateOnly StartDate, DateOnly EndDate);
internal sealed record StaffPracticeDetail(StaffPractice Practice, List<StaffStage> Stages);
internal sealed record StaffStage(Guid Id, int Order, string Name, DateOnly? PlannedStart, DateOnly? PlannedEnd);
internal sealed record StaffStageProgress(Guid Id, Guid StageId, string Status);
internal sealed record StaffCurrentStage(Guid Id);
internal sealed record StaffStudentRef(Guid Id);
internal sealed record StaffOrganizationRef(Guid Id);
internal sealed record StaffSupervisor(string? FullName, string? Position, string? Phone);
internal sealed record StaffParticipant(Guid Id, Guid PracticeId, StaffStudentRef Student,
    StaffOrganizationRef? Organization, StaffSupervisor ExternalSupervisor, List<StaffStageProgress> Stages,
    StaffCurrentStage? CurrentStage, StaffAssessment? Assessment);
internal sealed record StaffOrganization(string Name, string? ActualAddress, string? LegalAddress,
    string? Phone, string? Email, string? Inn, string? ContactPerson);
internal sealed record StaffOrganizationDetail(StaffOrganization Organization);
internal sealed record StaffTeacher(Guid Id, string LastName, string FirstName, string? MiddleName, string? Position, string? Phone);
internal sealed record StaffPracticeType(string Name);
internal sealed record StaffPlan(Guid Id);
internal sealed record StaffCurriculumRow(Guid Id, Guid ProfessionalModuleId, int Course, int Semester);
internal sealed record StaffModule(string Code, string Name);
internal sealed record StaffTask(Guid Id, string Title, string? Description, DateOnly? Deadline,
    string Status, string? TeacherComment, bool IsGroup);
internal sealed record StaffAssessment(string? Grade, string Result, string? Comment, DateTimeOffset? AssessedAt);
internal sealed record StaffDocument(Guid Id, Guid ParticipantId, string Status, Guid? CurrentVersionId);
internal sealed record StaffVersion(Guid Id, int VersionNumber, string? Sha256);
internal sealed record StaffReview(Guid Id, Guid DocumentId, Guid DocumentVersionId, string Decision,
    string? Comment, DateTimeOffset CreatedAt);
internal sealed record StaffDocumentDetail(StaffDocument Document, List<StaffVersion> Versions, List<StaffReview> Reviews);
