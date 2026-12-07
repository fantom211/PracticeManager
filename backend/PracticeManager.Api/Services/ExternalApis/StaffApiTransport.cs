using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace PracticeManager.Api.Services.ExternalApis;

public sealed class StaffAccessToken(IHttpClientFactory clients, IConfiguration configuration)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private string? token;
    private DateTimeOffset expiresAt;

    public async Task<string> GetAsync(CancellationToken ct)
    {
        var section = configuration.GetSection("ExternalApis:Staff");
        if (!string.IsNullOrWhiteSpace(section["BearerToken"])) return section["BearerToken"]!;
        await gate.WaitAsync(ct);
        try
        {
            if (token != null && expiresAt > DateTimeOffset.UtcNow.AddMinutes(1)) return token;
            if (string.IsNullOrWhiteSpace(section["Email"]) || string.IsNullOrWhiteSpace(section["Password"]))
                throw new ExternalApiException("Для Staff API нужны BearerToken или Email/Password в ExternalApis:Staff.");
            using var http = clients.CreateClient("StaffApi");
            using var response = await http.PostAsJsonAsync("api/v1/auth/login",
                new { email = section["Email"], password = section["Password"] }, ct);
            if (!response.IsSuccessStatusCode)
                throw new ExternalApiException($"Staff API: авторизация завершилась HTTP {(int)response.StatusCode}.");
            var login = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: ct)
                ?? throw new ExternalApiException("Staff API вернул пустой ответ авторизации.");
            if (string.IsNullOrWhiteSpace(login.AccessToken)) throw new ExternalApiException("Staff API не вернул токен.");
            token = login.AccessToken;
            expiresAt = login.ExpiresAt;
            return token;
        }
        finally { gate.Release(); }
    }

    public void Invalidate() { token = null; }
    private sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);
}

public sealed class StaffApiTransport(IHttpClientFactory clients, StaffAccessToken tokens)
{
    public async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var http = clients.CreateClient("StaffApi");
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetAsync(ct));
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
            {
                tokens.Invalidate();
                continue;
            }
            if (!response.IsSuccessStatusCode)
                throw new ExternalApiException($"Staff API {path}: HTTP {(int)response.StatusCode}. Ошибка не подменяется заглушкой.");
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct)
                ?? throw new ExternalApiException($"Staff API {path}: пустой ответ.");
        }
        throw new ExternalApiException("Staff API отклонил авторизацию.");
    }

    public async Task<List<T>> GetAllAsync<T>(string path, CancellationToken ct)
    {
        var result = new List<T>();
        for (var page = 1; page <= 10000; page++)
        {
            var separator = path.Contains('?') ? '&' : '?';
            var response = await GetAsync<StaffPage<T>>($"{path}{separator}page={page}&pageSize=100", ct);
            if (response.Items == null || response.Page != page || response.Total < 0)
                throw new ExternalApiException("Некорректная пагинация Staff API.");
            result.AddRange(response.Items);
            if (result.Count >= response.Total) return result;
            if (response.Items.Count == 0) throw new ExternalApiException("Staff API вернул неполную страницу.");
        }
        throw new ExternalApiException("Превышен лимит страниц Staff API.");
    }

    private sealed record StaffPage<T>(List<T> Items, int Page, int Total);
}
