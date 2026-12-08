using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Infrastructure.Auth;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;
    private string Claim(string type) => Principal?.FindFirst(type)?.Value ?? string.Empty;
    private string Claim(params string[] types) => types.Select(Claim).FirstOrDefault(v => v.Length > 0) ?? string.Empty;

    public Guid? UserId => Guid.TryParse(Claim(JwtClaimTypes.Subject, ClaimTypes.NameIdentifier), out var id) ? id : null;
    public string Email => Claim("email", ClaimTypes.Email);
    public string Role => Claim("role", ClaimTypes.Role);
    public Guid? TeacherId => Guid.TryParse(Claim(JwtClaimTypes.TeacherId), out var id) ? id : null;
    public string DisplayName => Claim(JwtClaimTypes.DisplayName);
    public string? IpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => _accessor.HttpContext?.Request.Headers.UserAgent.ToString();
    public string? TraceId => _accessor.HttpContext?.TraceIdentifier;
    public bool IsAdmin => string.Equals(Role, "admin", StringComparison.OrdinalIgnoreCase);
}

public static class JwtClaimTypes
{
    public const string Subject = "sub";
    public const string TeacherId = "teacherId";
    public const string DisplayName = "displayName";
}

/// <summary>System identity used during seeding and background jobs.</summary>
public sealed class SystemUser : ICurrentUser
{
    public Guid? UserId => null;
    public string Email => "system@local";
    public string Role => "admin";
    public Guid? TeacherId => null;
    public string DisplayName => "Система";
    public string? IpAddress => null;
    public string? UserAgent => null;
    public string? TraceId => null;
    public bool IsAdmin => true;
}
