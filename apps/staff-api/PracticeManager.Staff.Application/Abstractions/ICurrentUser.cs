namespace PracticeManager.Staff.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
    string Email { get; }
    string Role { get; }
    Guid? TeacherId { get; }
    string DisplayName { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    string? TraceId { get; }
    bool IsAdmin { get; }
}
