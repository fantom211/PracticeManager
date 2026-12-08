using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.Extensions.Options;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Infrastructure.Storage;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class FileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "staff-storage-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FileStorage _storage;

    public FileStorageTests()
    {
        Directory.CreateDirectory(_root);
        _storage = new FileStorage(Options.Create(new StorageOptions { Root = _root }));
    }

    [Fact]
    public async Task SaveAsync_StoresContentAndComputesSha256()
    {
        var content = "document body"u8.ToArray();

        var stored = await _storage.SaveAsync(content, "documents/test", "report.docx", "application/msword");

        stored.RelativePath.Should().StartWith("documents/test/");
        stored.RelativePath.Should().EndWith(".docx");
        stored.Sha256.Should().Be(Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant());
        stored.SizeBytes.Should().Be(content.Length);
        (await _storage.ReadAsync(stored.RelativePath)).Should().Equal(content);
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/absolute")]
    [InlineData("nested/../../escape")]
    public async Task SaveAsync_RejectsUnsafeRelativeFolder(string folder)
    {
        var act = () => _storage.SaveAsync("x"u8.ToArray(), folder, "file.docx", "application/msword");

        await act.Should().ThrowAsync<ServiceException>().Where(e => e.StatusCode == 400);
    }

    [Theory]
    [InlineData("file.with.toolongextension")]
    [InlineData("file.x-y")]
    public async Task SaveAsync_RejectsInvalidExtension(string fileName)
    {
        var act = () => _storage.SaveAsync("x"u8.ToArray(), "documents", fileName, "application/msword");

        await act.Should().ThrowAsync<ServiceException>().Where(e => e.StatusCode == 400);
    }

    [Fact]
    public async Task SaveExactAsync_RejectsTraversal()
    {
        var act = () => _storage.SaveExactAsync("x"u8.ToArray(), "documents/../../secret.docx", "file.docx", "application/msword");

        await act.Should().ThrowAsync<ServiceException>().Where(e => e.StatusCode == 400);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
