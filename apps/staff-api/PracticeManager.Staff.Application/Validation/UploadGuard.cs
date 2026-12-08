namespace PracticeManager.Staff.Application.Validation;

/// <summary>Extension, size and magic-byte validation for uploaded files.</summary>
public static class UploadGuard
{
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] PdfSignature = [0x25, 0x50, 0x44, 0x46, 0x2D];

    public static string Validate(byte[] content, string fileName, string[] allowedExtensions, int maxBytes)
    {
        if (content.Length == 0) throw Errors.UnsupportedMedia("Файл пуст");
        if (content.Length > maxBytes) throw Errors.PayloadTooLarge($"Файл не должен превышать {maxBytes / 1024 / 1024} МБ");
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
            throw Errors.UnsupportedMedia("Допустимые расширения: " + string.Join(", ", allowedExtensions));
        var expected = extension is ".docx" or ".xlsx" ? ZipSignature : PdfSignature;
        if (content.Length < expected.Length || !content.AsSpan(0, expected.Length).SequenceEqual(expected))
            throw Errors.UnsupportedMedia("Содержимое файла не соответствует расширению");
        return extension;
    }
}
