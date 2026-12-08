namespace PracticeManager.Staff.Application.Abstractions;

public interface IStudentFileClient
{
    Task<byte[]> DownloadAsync(string relativeUrl, CancellationToken ct);
}
