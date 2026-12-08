using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Dtos;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Shared query parsing and file response helpers for staff endpoints.</summary>
[ApiController]
[Authorize(Policy = "Staff")]
[Produces("application/json")]
[ProducesErrorResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails))]
public abstract class StaffControllerBase : ControllerBase
{
    protected Paging GetPaging()
    {
        var query = Request.Query;
        var page = GetInt(query, "page", 1);
        var pageSize = GetInt(query, "pageSize", 20);
        return new Paging(page, pageSize, GetString(query, "search"), GetString(query, "sort"));
    }

    protected Dictionary<string, string?> GetFilters()
        => Request.Query
            .Where(pair => !string.Equals(pair.Key, "page", StringComparison.OrdinalIgnoreCase)
                           && !string.Equals(pair.Key, "pageSize", StringComparison.OrdinalIgnoreCase)
                           && !string.Equals(pair.Key, "search", StringComparison.OrdinalIgnoreCase)
                           && !string.Equals(pair.Key, "sort", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(pair => pair.Key, pair => (string?)pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);

    protected static JsonElement ParseJson(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return JsonDocument.Parse("{}").RootElement.Clone();
        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw PracticeManager.Staff.Application.Abstractions.Errors.BadRequest("Метаданные должны быть корректным JSON-объектом");
        }
    }

    protected async Task<byte[]> ReadAsync(IFormFile file)
    {
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, HttpContext.RequestAborted);
        return stream.ToArray();
    }

    protected IActionResult Download(StoredFile file)
    {
        var fallback = new string(file.FileName.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_').ToArray());
        if (string.IsNullOrWhiteSpace(fallback)) fallback = "file.bin";
        Response.Headers.ContentDisposition = $"attachment; filename=\"{fallback}\"; filename*=UTF-8''{Uri.EscapeDataString(file.FileName)}";
        Response.ContentLength = file.Content.Length;
        return File(file.Content, file.ContentType);
    }

    private static int GetInt(IQueryCollection query, string name, int fallback)
        => query.TryGetValue(name, out var value) && int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;

    private static string? GetString(IQueryCollection query, string name)
        => query.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.ToString() : null;
}
