using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PracticeManager.Staff.Api.Configuration;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Infrastructure.Auth;

namespace PracticeManager.Staff.Api.Auth;

/// <summary>Creates short-lived HS256 access tokens for staff users.</summary>
public sealed class JwtTokenGenerator : ITokenGenerator
{
    private readonly JwtSettings _settings;
    private readonly TimeProvider _clock;

    public JwtTokenGenerator(JwtSettings settings, TimeProvider clock)
    {
        _settings = settings;
        _clock = clock;
    }

    public (string Token, DateTimeOffset ExpiresAt) Generate(AppUser user)
    {
        var issued = _clock.GetUtcNow();
        var expires = issued.AddHours(_settings.LifetimeHours);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString("D")),
            new("email", user.Email),
            new("role", user.Role.ToString()),
            new(JwtRegisteredClaimNames.Iss, _settings.Issuer),
            new(JwtRegisteredClaimNames.Aud, _settings.Audience),
            new(JwtRegisteredClaimNames.Iat, issued.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Exp, expires.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtClaimTypes.DisplayName, user.DisplayName)
        };
        if (user.TeacherId is { } teacherId) claims.Add(new Claim(JwtClaimTypes.TeacherId, teacherId.ToString("D")));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var token = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims, issued.UtcDateTime, expires.UtcDateTime,
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
