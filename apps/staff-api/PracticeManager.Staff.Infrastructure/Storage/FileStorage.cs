using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;

namespace PracticeManager.Staff.Infrastructure.Storage;

public sealed class StorageOptions
{
    public string Root { get; set; } = "storage";
}

public sealed class FileStorage : IFileStorage
{
    private readonly StorageOptions _options;

    public FileStorage(IOptions<StorageOptions> options) => _options = options.Value;

    public async Task<StoredFile> SaveAsync(byte[] content, string relativeFolder, string originalFileName, string contentType, CancellationToken cancellationToken = default)
    {
        if (relativeFolder.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(relativeFolder))
            throw Errors.BadRequest("Недопустимый путь хранения файла");

        var extension = Path.GetExtension(originalFileName);
        if (extension.Length < 2 || extension.Length > 8 || !extension[1..].All(char.IsAsciiLetterOrDigit))
            throw Errors.BadRequest("Недопустимое расширение файла");

        var name = Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
        var relativePath = Path.Combine(relativeFolder, name).Replace('\\', '/');
        var fullPath = FullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, content, cancellationToken);
        return new StoredFile(relativePath, originalFileName, contentType, content.Length,
            Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant(), content);
    }

    public async Task<StoredFile> SaveExactAsync(byte[] content, string relativePath, string originalFileName, string contentType, CancellationToken cancellationToken = default)
    {
        if (relativePath.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
            throw Errors.BadRequest("Недопустимый путь хранения файла");
        var normalized = relativePath.Replace('\\', '/');
        var fullPath = FullPath(normalized);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, content, cancellationToken);
        return new StoredFile(normalized, originalFileName, contentType, content.Length,
            Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant(), content);
    }

    public Task<byte[]> ReadAsync(string relativePath, CancellationToken cancellationToken = default)
        => File.ReadAllBytesAsync(FullPath(relativePath), cancellationToken);

    public Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default)
        => Task.FromResult(File.Exists(FullPath(relativePath)));

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        if (File.Exists(FullPath(relativePath))) File.Delete(FullPath(relativePath));
        return Task.CompletedTask;
    }

    public string FullPath(string relativePath)
    {
        if (relativePath.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
            throw Errors.BadRequest("Недопустимый путь файла");
        return Path.GetFullPath(Path.Combine(_options.Root, relativePath));
    }
}
