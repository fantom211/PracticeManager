namespace PracticeManager.Api.Contracts;

public record InternshipSummary(
    Guid ParticipantId,
    string PracticeName,
    string PracticeType,
    string PracticeCode,
    string PracticeKind,
    int PracticeIndex,
    Guid? ModuleId,
    string ModuleCode,
    string ModuleName,
    DateOnly DateStart,
    DateOnly DateEnd,
    string Organization,
    string Status,
    string StatusLabel,
    int ProgressPercent,
    int StagesTotal,
    int StagesCompleted,
    int StagesInProgress,
    int StagesProblem,
    int DocumentsTotal,
    int DocumentsAccepted,
    int DocumentsOutstanding,
    string? CurrentStage,
    string? Grade,
    string? ResultLabel
);

public record InternshipModuleGroup(
    Guid? ModuleId,
    string Code,
    string Name,
    int Order,
    bool Completed,
    int StagesTotal,
    int StagesCompleted,
    List<InternshipSummary> Internships
);

public record InternshipsResponse(
    List<InternshipModuleGroup> Modules,
    List<InternshipSummary> Ungrouped
);

public record StageDocumentDto(
    Guid Id,
    string Name,
    string TypeCode,
    string TypeName,
    string ElectronicStatus,
    string ElectronicStatusLabel,
    string PrintStatus,
    string PrintStatusLabel,
    bool IsRequired,
    DateOnly? DueDate,
    DateTimeOffset? UpdatedAt,
    string? TeacherComment,
    bool CanGenerate,
    bool CanUpload,
    bool CanSubmit
);

public record InternshipStageDto(
    Guid Id,
    int Order,
    int Course,
    int Semester,
    string Name,
    string? Description,
    DateOnly? PlannedStart,
    DateOnly? PlannedEnd,
    int PlannedHours,
    int CompletedHours,
    string Status,
    string StatusLabel,
    bool IsOverdue,
    bool HasProblems,
    List<StageDocumentDto> Documents
);

public record OrganizationDetails(
    string Name,
    string? Address,
    string? Phone,
    string? Email,
    string? Inn,
    string? ContactPerson
);

public record SupervisorInfo(string FullName, string? Position, string? Phone);

public record AssignmentDto(
    Guid Id,
    string Title,
    string InstructorContent,
    string Requirements,
    int TemplateVersion,
    DateTimeOffset AssignedAt,
    string? CompletedTasks,
    string? AcquiredSkills,
    string? DidacticUnits,
    DateTimeOffset? ReportUpdatedAt,
    DateTimeOffset? ReportSubmittedAt,
    bool CanEditReport
);

public record InternshipDetailResponse(
    Guid ParticipantId,
    string PracticeName,
    string PracticeType,
    string PracticeCode,
    string PracticeKind,
    int PracticeIndex,
    Guid? ModuleId,
    string ModuleCode,
    string ModuleName,
    string SpecialtyCode,
    string SpecialtyName,
    DateOnly DateStart,
    DateOnly DateEnd,
    OrganizationDetails Organization,
    SupervisorInfo CollegeSupervisor,
    SupervisorInfo OrganizationSupervisor,
    string Status,
    string StatusLabel,
    int ProgressPercent,
    int StagesTotal,
    int StagesCompleted,
    int StagesInProgress,
    int StagesProblem,
    int PlannedHours,
    int CompletedHours,
    int DocumentsTotal,
    int DocumentsAccepted,
    int DocumentsOutstanding,
    InternshipStageDto? CurrentStage,
    List<InternshipStageDto> Stages,
    List<StageDocumentDto> OtherDocuments,
    AssignmentDto? Assignment,
    AssessmentInfo? Assessment
);

public record UpdateAssignmentReportRequest(
    string? CompletedTasks,
    string? AcquiredSkills,
    string? DidacticUnits
);

public record DeadlineDto(
    DateOnly Date,
    string Title,
    int DaysLeft,
    Guid ParticipantId,
    string PracticeName,
    string Kind
);

public record ProblemStageDto(
    Guid ParticipantId,
    string PracticeName,
    Guid StageId,
    string StageName,
    string DocumentName,
    string Reason,
    DateOnly? PlannedEnd
);

public record DashboardInternshipDto(
    Guid ParticipantId,
    string PracticeName,
    string ModuleCode,
    string ModuleName,
    string Organization,
    DateOnly DateStart,
    DateOnly DateEnd,
    int PlannedHours,
    int CompletedHours,
    string Status,
    string StatusLabel,
    int ProgressPercent,
    string? CurrentStage,
    int StagesCompleted,
    int StagesTotal,
    int DocumentsAccepted,
    int DocumentsSubmitted,
    int DocumentsTotal,
    int OutstandingCount,
    DeadlineDto? NextDeadline,
    List<ProblemStageDto> ProblemStages,
    string? Grade,
    string? ResultLabel
);

public record DashboardResponse(
    List<DashboardInternshipDto> Active,
    List<DashboardInternshipDto> History,
    List<DeadlineDto> UpcomingDeadlines,
    List<NotificationDto> Notifications,
    List<ProblemStageDto> ProblemStages,
    int OutstandingCount,
    int UnreadNotifications,
    ProgressOverallDto Overall
);

public record ProgressOverallDto(
    int InternshipsTotal,
    int InternshipsCompleted,
    int StagesTotal,
    int StagesCompleted,
    int StagesInProgress,
    int StagesProblem,
    int DocumentsTotal,
    int DocumentsAccepted,
    int DocumentsSubmitted,
    int DocumentsReturned,
    int DocumentsOutstanding,
    int PlannedHours,
    int CompletedHours,
    int ProgressPercent
);

public record ProgressInternshipDto(
    Guid ParticipantId,
    string PracticeName,
    string ModuleCode,
    string ModuleName,
    string Status,
    string StatusLabel,
    int ProgressPercent,
    int StagesTotal,
    int StagesCompleted,
    int StagesInProgress,
    int StagesProblem,
    int DocumentsTotal,
    int DocumentsAccepted,
    int DocumentsOutstanding,
    int PlannedHours,
    int CompletedHours,
    string? Grade,
    string? ResultLabel,
    DateOnly DateStart,
    DateOnly DateEnd
);

public record ProgressResponse(
    ProgressOverallDto Overall,
    List<ProgressInternshipDto> Internships
);

public record OutstandingItemDto(
    Guid ParticipantId,
    string PracticeName,
    string ModuleCode,
    Guid? DocumentId,
    string DocumentName,
    string TypeCode,
    string TypeName,
    Guid? StageId,
    string? StageName,
    string Reason,
    string ElectronicStatus,
    string ElectronicStatusLabel,
    string PrintStatus,
    string PrintStatusLabel,
    bool IsRequired
);

public record OutstandingResponse(List<OutstandingItemDto> Items);

public record AssignmentListItem(
    Guid ParticipantId,
    string PracticeName,
    string ModuleCode,
    string ModuleName,
    string Organization,
    DateOnly DateStart,
    DateOnly DateEnd,
    Guid AssignmentId,
    string Title,
    int TemplateVersion,
    DateTimeOffset AssignedAt,
    string Status,
    string StatusLabel,
    bool HasReport,
    DateTimeOffset? ReportUpdatedAt,
    DateTimeOffset? ReportSubmittedAt,
    bool CanEditReport
);

public record AssignmentsResponse(List<AssignmentListItem> Items);
