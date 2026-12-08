namespace PracticeManager.Staff.Application.Dtos;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record Paging(int Page = 1, int PageSize = 20, string? Search = null, string? Sort = null)
{
    public int Skip => (Math.Max(Page, 1) - 1) * Math.Min(Math.Max(PageSize, 1), 100);
    public int Take => Math.Min(Math.Max(PageSize, 1), 100);
}

public sealed record StoredFile(
    string RelativePath,
    string FileName,
    string ContentType,
    int SizeBytes,
    string Sha256,
    byte[] Content);

public sealed record TokenValuesResult(Dictionary<string, string> Values, IReadOnlyList<string> Warnings);

public sealed record RenderedDocument(byte[] Content, string FileName, string ContentType, Dictionary<string, string> Values);
