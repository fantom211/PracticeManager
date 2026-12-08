using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Api.Filters;

/// <summary>Maps service and infrastructure exceptions to RFC 7807 problem responses.</summary>
public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail, errors) = exception switch
        {
            ServiceException service => (service.StatusCode, Title(service.StatusCode), service.Message, service.Errors),
            DbUpdateConcurrencyException => (409, "Конфликт ConcurrentUpdate", "Данные были изменены другим пользователем. Повторите операцию.", null),
            BadHttpRequestException bad => (400, "Некорректный запрос", bad.Message, null),
            _ => (500, "Внутренняя ошибка сервера", "Обратитесь к администратору системы.", null)
        };

        if (status >= 500) _logger.LogError(exception, "Unhandled API error");

        var problem = new ProblemDetails
        {
            Type = $"urn:problem:status-{status}",
            Title = title,
            Status = status,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        if (errors is not null) problem.Extensions["errors"] = errors;

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json; charset=utf-8";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken: cancellationToken);
        return true;
    }

    private static string Title(int status) => status switch
    {
        400 => "Некорректный запрос",
        403 => "Доступ запрещён",
        404 => "Не найдено",
        409 => "Конфликт",
        413 => "Файл слишком большой",
        415 => "Неподдерживаемый тип файла",
        422 => "Нарушение бизнес-правила",
        429 => "Слишком много запросов",
        _ => "Ошибка"
    };
}
