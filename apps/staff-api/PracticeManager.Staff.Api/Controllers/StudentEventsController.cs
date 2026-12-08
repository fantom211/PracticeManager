using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Services;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Authenticated service-to-service student event receiver.</summary>
[ApiController]
public sealed class StudentEventsController(StudentEventService service, IConfiguration configuration) : ControllerBase
{
    [HttpPost("api/v1/student-events")]
    [RequestSizeLimit(1048576)]
    public async Task<IActionResult> Receive(StudentChangeEvent input, CancellationToken ct)
    {
        var token = configuration["Integrations:Student:BearerToken"];
        if (string.IsNullOrWhiteSpace(token)) throw new ServiceException(503, "Интеграция не настроена: задайте сервисный токен студенческого API");
        var expected = Encoding.UTF8.GetBytes("Bearer " + token);
        var actual = Encoding.UTF8.GetBytes(Request.Headers.Authorization.ToString());
        if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return Unauthorized();
        if (!Guid.TryParse(Request.Headers["Idempotency-Key"], out var key) || key != input.EventId) throw Errors.BadRequest("Idempotency-Key должен совпадать с eventId");
        return Accepted(await service.ReceiveAsync(input, ct));
    }
}
