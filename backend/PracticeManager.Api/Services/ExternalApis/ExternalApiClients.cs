using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PracticeManager.Api.Contracts;

namespace PracticeManager.Api.Services.ExternalApis;

public sealed class ExternalApiException(string message, Exception? inner = null) : Exception(message, inner);

public sealed class AcademicApiClient(HttpClient http)
{
    public Task<AcademicStudentSnapshot> GetStudentAsync(Guid id, CancellationToken ct) =>
        ExternalApiHttp.GetAsync<AcademicStudentSnapshot>(http, $"api/v1/students/{id}/academic-snapshot", ct);
}

public sealed class TeacherApiClient(HttpClient http)
{
    public Task<TeacherStudentSnapshot> GetStudentAsync(Guid id, CancellationToken ct) =>
        ExternalApiHttp.GetAsync<TeacherStudentSnapshot>(http, $"api/v1/students/{id}/teaching-snapshot", ct);

    public async Task PublishAsync(StudentChangeEvent change, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/student-events")
                { Content = JsonContent.Create(change) };
            request.Headers.Add("Idempotency-Key", change.EventId.ToString());
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                throw new ExternalApiException($"Teacher API: отправка события завершилась HTTP {(int)response.StatusCode}.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new ExternalApiException("Teacher API: не удалось отправить событие.", ex);
        }
    }
}

internal static class ExternalApiHttp
{
    public static async Task<T> GetAsync<T>(HttpClient http, string path, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync(path, ct);
            if (!response.IsSuccessStatusCode)
                throw new ExternalApiException($"Внешний API {http.BaseAddress?.Host}: HTTP {(int)response.StatusCode}.");
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct)
                ?? throw new ExternalApiException("Внешний API вернул пустой ответ.");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new ExternalApiException("Не удалось прочитать данные внешнего API.", ex);
        }
    }

    public static void Configure(HttpClient http, IConfiguration config, string name)
    {
        var section = config.GetSection($"ExternalApis:{name}");
        var mode = section["Mode"] ?? "Stub";
        if (mode is not ("Stub" or "Http" or "Staff")) throw new InvalidOperationException($"Unknown {name} API mode: {mode}");
        var address = mode is "Stub" or "Staff" ? $"http://{name.ToLowerInvariant()}.adapter/" : section["BaseUrl"];
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            throw new InvalidOperationException($"ExternalApis:{name}:BaseUrl must be an HTTP(S) URL.");
        http.BaseAddress = new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
        http.Timeout = TimeSpan.FromSeconds(mode == "Staff" ? 60 : 10);
        var token = section["BearerToken"];
        if (mode == "Http" && !string.IsNullOrWhiteSpace(token))
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
