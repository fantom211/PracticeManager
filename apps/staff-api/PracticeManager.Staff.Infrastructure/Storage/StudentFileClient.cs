using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Infrastructure.Storage;

public sealed class StudentFileClient(HttpClient http, IConfiguration configuration) : IStudentFileClient
{
    public async Task<byte[]> DownloadAsync(string relativeUrl, CancellationToken ct)
    {
        if (!Uri.TryCreate(configuration["Integrations:Student:BaseUrl"], UriKind.Absolute, out var root)) throw new ServiceException(503, "Не настроен адрес Student API");
        if (!relativeUrl.StartsWith("/api/", StringComparison.Ordinal) || relativeUrl.Contains("..", StringComparison.Ordinal) || relativeUrl.Contains('\\')) throw Errors.BadRequest("Недопустимая ссылка на файл студента");
        var url = new Uri(root, relativeUrl);
        if (url.Authority != root.Authority || url.Scheme != root.Scheme) throw Errors.BadRequest("Файл должен находиться на настроенном Student API");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        var token = configuration["Integrations:Student:FileBearerToken"];
        if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) throw new ServiceException(502, "Student API не вернул запрошенную версию файла");
        if (response.Content.Headers.ContentLength > 10 * 1024 * 1024) throw new ServiceException(413, "Файл студента превышает 10 МБ");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var result = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (result.Length + read > 10 * 1024 * 1024) throw new ServiceException(413, "Файл студента превышает 10 МБ");
            result.Write(buffer, 0, read);
        }
        return result.ToArray();
    }
}
