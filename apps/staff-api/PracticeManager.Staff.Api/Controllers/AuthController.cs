using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Authentication endpoints.</summary>
public sealed class AuthController : StaffControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Authenticates a staff user and returns a short-lived bearer token.</summary>
    [HttpPost("api/v1/auth/login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [ProducesResponseType(typeof(LoginResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        var email = Required(body, "email");
        var password = Required(body, "password");
        var result = await _auth.LoginAsync(email, password, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns the authenticated user profile.</summary>
    [HttpGet("api/v1/auth/me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken) => Ok(await _auth.GetMeAsync(cancellationToken));

    /// <summary>Changes the authenticated user's password.</summary>
    [HttpPost("api/v1/auth/change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword([FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        await _auth.ChangePasswordAsync(Required(body, "currentPassword"), Required(body, "newPassword"), cancellationToken);
        return NoContent();
    }

    private static string Required(JsonElement body, string name)
        => body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : throw Errors.BadRequest($"Обязательное поле {name} отсутствует");
}
