namespace PracticeManager.Api.Domain.Enums;

public enum DocumentStatus
{
    NotUploaded,
    Draft,
    Submitted,
    Returned,
    Accepted
}

public enum ParticipantStatus
{
    Assigned,
    NotStarted,
    InProgress,
    Completed,
    Failed
}

public enum TaskStatus
{
    Assigned,
    InProgress,
    Submitted,
    Accepted,
    Returned
}

public enum StageStatus
{
    NotStarted,
    InProgress,
    Completed
}

public enum AssessmentResult
{
    NotAssessed,
    Passed,
    Failed
}

public enum DocumentSource
{
    Generated,
    Uploaded,
    Seed
}

/// <summary>
/// Physical/printing workflow. This is intentionally independent from <see cref="DocumentStatus"/>:
/// a document can be accepted electronically while its printed copy is still pending, or vice versa.
/// Only staff endpoints may move this status to Accepted/Returned.
/// </summary>
public enum PrintStatus
{
    NotSubmitted,
    Submitted,
    Accepted,
    Returned
}
