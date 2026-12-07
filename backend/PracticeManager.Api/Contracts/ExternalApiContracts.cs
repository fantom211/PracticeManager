namespace PracticeManager.Api.Contracts;

public record AcademicProfile(Guid Id, string LastName, string FirstName, string? MiddleName,
    string FullNameDative, string FullNameGenitive, string StudentNumber, string? Phone, string? Email,
    Guid GroupId, string GroupName, int AdmissionYear, int GraduationYear,
    Guid SpecialtyId, string SpecialtyCode, string SpecialtyName);
public record AcademicPracticePlan(Guid ParticipantId, Guid PracticeId, string Name, string TypeName,
    string ModuleCode, string ModuleName, DateOnly StartDate, DateOnly EndDate, int Hours,
    List<AcademicStageInput> Stages);
public record AcademicStudentSnapshot(Guid StudentId, AcademicProfile Profile, List<AcademicPracticePlan> Practices);

public record TeacherDocumentState(Guid Id, int? VersionNumber, string Status, string PrintStatus, DateOnly? DueDate,
    List<TeacherCommentDto> Comments);
public record ExternalTeacherProfile(Guid Id, string LastName, string FirstName, string? MiddleName,
    string? Position, string? Phone);
public record TeacherParticipantState(Guid ParticipantId, string Status, Guid? CurrentStageId,
    List<TeacherStageInput> Stages, OrganizationDetails Organization, ExternalTeacherProfile CollegeSupervisor,
    SupervisorInfo OrganizationSupervisor, AssignmentDto? Assignment, AssessmentInfo? Assessment,
    List<TaskItem> Tasks, List<TeacherDocumentState> Documents);
public record TeacherStudentSnapshot(Guid StudentId, List<TeacherParticipantState> Participants);

public record StudentChangeEvent(Guid EventId, Guid StudentId, string Kind, string Resource,
    DateTimeOffset OccurredAt, System.Text.Json.JsonElement Payload);
