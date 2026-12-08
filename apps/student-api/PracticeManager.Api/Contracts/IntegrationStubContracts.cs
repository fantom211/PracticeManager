namespace PracticeManager.Api.Contracts;

public record AcademicStageInput(Guid Id, int Order, string Name, int Course, int Semester,
    DateOnly? PlannedStart, DateOnly? PlannedEnd, int PlannedHours);
public record AcademicPlanInput(DateOnly StartDate, DateOnly EndDate, int Hours,
    List<AcademicStageInput> Stages);
public record TeacherStageInput(Guid StageId, string Status, int CompletedHours);
public record TeacherProgressInput(string Status, Guid? CurrentStageId, List<TeacherStageInput> Stages);
public record TeacherReviewInput(int VersionNumber, string Decision, string AuthorName, string? Comment);
