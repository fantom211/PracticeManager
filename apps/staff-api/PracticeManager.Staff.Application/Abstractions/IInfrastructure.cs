using PracticeManager.Staff.Application.Dtos;

namespace PracticeManager.Staff.Application.Abstractions;

public interface IFileStorage
{
    /// <summary>Saves bytes under Storage:Root using a generated on-disk name.</summary>
    Task<StoredFile> SaveAsync(byte[] content, string relativeFolder, string originalFileName, string contentType, CancellationToken cancellationToken = default);
    Task<StoredFile> SaveExactAsync(byte[] content, string relativePath, string originalFileName, string contentType, CancellationToken cancellationToken = default);
    Task<byte[]> ReadAsync(string relativePath, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
    string FullPath(string relativePath);
}

public interface IDocumentRenderer
{
    Task<RenderedDocument> RenderContractAsync(ContractRenderData data, CancellationToken cancellationToken = default);
    Task<RenderedDocument> RenderDirectionAsync(DirectionRenderData data, CancellationToken cancellationToken = default);
    IReadOnlyList<string> ValidateTemplate(string templatePath, string documentType);
}

public sealed record ContractRenderData(
    Dictionary<string, string> Values,
    IReadOnlyList<Dictionary<string, string>> Components,
    IReadOnlyList<Dictionary<string, string>> Premises);

public sealed record DirectionRenderData(Dictionary<string, string> Values);

public interface IExcelService
{
    byte[] CreateCurriculumTemplate();
    CurriculumImportPreview Preview(Stream file, IReadOnlyList<string> modules, IReadOnlyList<string> practiceTypes);
    byte[] Export(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows, string sheetName, string footer);
}

public sealed record CurriculumImportRow(
    int RowNumber,
    string ProfessionalModule,
    string PracticeType,
    string Name,
    int? Semester,
    int? Course,
    int? Hours,
    DateOnly? PlannedStart,
    DateOnly? PlannedEnd,
    List<string> Errors,
    List<string> Warnings);

public sealed record CurriculumImportPreview(
    Guid PlanId,
    IReadOnlyList<CurriculumImportRow> Rows,
    int Errors,
    int Warnings);
