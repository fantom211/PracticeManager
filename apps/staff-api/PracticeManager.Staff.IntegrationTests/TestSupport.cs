using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PracticeManager.Staff.IntegrationTests;

/// <summary>Deterministic identifiers and small payload builders shared by the integration tests.</summary>
internal static class TestData
{
    /// <summary>Builds the seeded GUID format 00000000-0000-0000-0000-&lt;12 digit suffix&gt;.</summary>
    public static Guid Sid(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    public static string SidText(int n) => Sid(n).ToString("D");

    /// <summary>Multipart body with a single file field named "file".</summary>
    public static MultipartFormDataContent FileForm(byte[] content, string fileName, string contentType)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        form.Add(file, "file", fileName);
        return form;
    }

    /// <summary>
    /// Curriculum preview upload that targets a fresh plan (admission year and academic year do not
    /// match the seeded plan), so import tests never replace the rows used by other tests.
    /// </summary>
    public static MultipartFormDataContent CurriculumPreviewForm(byte[] xlsx)
    {
        var form = FileForm(xlsx, "curriculum-import.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(new StringContent("2025"), "admissionYear");
        form.Add(new StringContent("2027/2028"), "academicYear");
        return form;
    }

    /// <summary>A minimal but structurally valid DOCX (ZIP) package accepted by the upload guard.</summary>
    public static byte[] MinimalDocx()
    {
        const string contentTypes =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "</Types>";

        const string documentXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
            "<w:body><w:p><w:r><w:t>Интеграционный тест</w:t></w:r></w:p></w:body>" +
            "</w:document>";

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(archive, "[Content_Types].xml", contentTypes);
            WriteEntry(archive, "word/document.xml", documentXml);
        }

        return stream.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string name, string text)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(text);
    }
}

/// <summary>HTTP helpers that attach a bearer token to every API request.</summary>
public abstract class StaffApiTestBase
{
    protected StaffApiTestBase(StaffApiFixture fixture) => Fixture = fixture;

    protected StaffApiFixture Fixture { get; }

    protected string AdminToken => Fixture.AdminToken;

    protected string TeacherToken => Fixture.TeacherToken;

    protected string Teacher2Token => Fixture.Teacher2Token;

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (content is not null) request.Content = content;
        return await Fixture.Client.SendAsync(request);
    }

    protected Task<HttpResponseMessage> GetAsync(string path, string? token = null)
        => SendAsync(HttpMethod.Get, path, token ?? AdminToken);

    protected Task<HttpResponseMessage> PostJsonAsync(string path, object payload, string? token = null)
        => SendAsync(HttpMethod.Post, path, token ?? AdminToken, StaffApiFixture.JsonContent(payload));

    protected Task<HttpResponseMessage> PatchJsonAsync(string path, object payload, string? token = null)
        => SendAsync(HttpMethod.Patch, path, token ?? AdminToken, StaffApiFixture.JsonContent(payload));

    protected Task<HttpResponseMessage> PutJsonAsync(string path, object payload, string? token = null)
        => SendAsync(HttpMethod.Put, path, token ?? AdminToken, StaffApiFixture.JsonContent(payload));

    protected Task<HttpResponseMessage> PostFormAsync(string path, MultipartFormDataContent form, string? token = null)
        => SendAsync(HttpMethod.Post, path, token ?? AdminToken, form);

    protected static async Task<JsonDocument> JsonAsync(HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync());

    protected static async Task<string[]> ProblemErrorKeysAsync(HttpResponseMessage response)
    {
        using var document = await JsonAsync(response);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("errors", out var errors)
            || errors.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        return errors.EnumerateObject().Select(property => property.Name).ToArray();
    }

    protected static async Task<int> TotalAsync(HttpResponseMessage response)
    {
        using var document = await JsonAsync(response);
        return document.RootElement.GetProperty("total").GetInt32();
    }

    protected static bool HasZipSignature(byte[] bytes)
        => bytes.Length >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04;
}
