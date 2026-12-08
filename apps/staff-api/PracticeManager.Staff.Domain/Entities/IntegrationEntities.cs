namespace PracticeManager.Staff.Domain.Entities;

public class AssignmentTemplate
{
    public Guid Id { get; set; }
    public Guid? PracticeTypeId { get; set; }
    public Guid? CurriculumPracticeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string InstructorContent { get; set; } = string.Empty;
    public string Requirements { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}

public class ParticipantAssignment
{
    public Guid Id { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid TemplateId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string InstructorContent { get; set; } = string.Empty;
    public string Requirements { get; set; } = string.Empty;
    public int TemplateVersion { get; set; }
    public DateTimeOffset AssignedAt { get; set; }
    public string? CompletedTasks { get; set; }
    public string? AcquiredSkills { get; set; }
    public string? DidacticUnits { get; set; }
    public DateTimeOffset? ReportUpdatedAt { get; set; }
    public DateTimeOffset? ReportSubmittedAt { get; set; }
    public string? ReviewDecision { get; set; }
    public string? ReviewComment { get; set; }
}

public class TeacherComment
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public int? VersionNumber { get; set; }
    public Guid AuthorUserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string FullText { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class TeacherNotification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class StudentEventReceipt
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Payload { get; set; } = "{}";
    public string PayloadHash { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
