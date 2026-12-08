using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class AuthTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task ValidLogin_ReturnsToken_AndMeReturnsProfile()
    {
        using var adminLogin = await SendAsync(HttpMethod.Post, "/api/v1/auth/login", null,
            StaffApiFixture.JsonContent(new { email = "admin@example.com", password = "Admin123!" }));
        adminLogin.StatusCode.Should().Be(HttpStatusCode.OK);
        string adminToken;
        using (var document = await JsonAsync(adminLogin))
        {
            adminToken = document.RootElement.GetProperty("accessToken").GetString()!;
            adminToken.Should().NotBeNullOrWhiteSpace();
            document.RootElement.GetProperty("tokenType").GetString().Should().Be("Bearer");
        }

        using var adminMe = await GetAsync("/api/v1/auth/me", adminToken);
        adminMe.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(adminMe))
        {
            document.RootElement.GetProperty("id").GetString().Should().Be(TestData.SidText(101));
            document.RootElement.GetProperty("role").GetString().Should().Be("admin");
        }

        using var teacherLogin = await SendAsync(HttpMethod.Post, "/api/v1/auth/login", null,
            StaffApiFixture.JsonContent(new { email = "teacher@example.com", password = "Teacher123!" }));
        teacherLogin.StatusCode.Should().Be(HttpStatusCode.OK);
        string teacherToken;
        using (var document = await JsonAsync(teacherLogin))
            teacherToken = document.RootElement.GetProperty("accessToken").GetString()!;

        using var teacherMe = await GetAsync("/api/v1/auth/me", teacherToken);
        teacherMe.StatusCode.Should().Be(HttpStatusCode.OK);
        using var teacherDocument = await JsonAsync(teacherMe);
        teacherDocument.RootElement.GetProperty("role").GetString().Should().Be("teacher");
        teacherDocument.RootElement.GetProperty("teacherId").GetString().Should().Be(TestData.SidText(21));
    }

    [Fact]
    public async Task InvalidCredentials_AndMissingOrMalformedToken_AreUnauthorized()
    {
        using var wrongPassword = await SendAsync(HttpMethod.Post, "/api/v1/auth/login", null,
            StaffApiFixture.JsonContent(new { email = "admin@example.com", password = "WrongPassword!" }));
        wrongPassword.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        using var unknownEmail = await SendAsync(HttpMethod.Post, "/api/v1/auth/login", null,
            StaffApiFixture.JsonContent(new { email = "nobody@example.com", password = "Admin123!" }));
        unknownEmail.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        using var noToken = await SendAsync(HttpMethod.Get, "/api/v1/auth/me", null);
        noToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var malformed = await SendAsync(HttpMethod.Get, "/api/v1/auth/me", "not-a-jwt");
        malformed.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ExpiredToken_IsRejected()
    {
        using var response = await GetAsync("/api/v1/auth/me", ExpiredAdminToken());
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private string ExpiredAdminToken()
    {
        var configuration = Fixture.Factory.Services.GetRequiredService<IConfiguration>();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"]!,
            audience: configuration["Jwt:Audience"]!,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, TestData.SidText(101)),
                new Claim(JwtRegisteredClaimNames.Email, "admin@example.com"),
                new Claim("role", "admin")
            ],
            notBefore: DateTime.UtcNow.AddDays(-2),
            expires: DateTime.UtcNow.AddDays(-1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
