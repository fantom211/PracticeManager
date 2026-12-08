using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using PracticeManager.Staff.Infrastructure.Data;
using PracticeManager.Staff.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

public sealed class StaffApiFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string? _localDatabase;

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;
    public string StorageRoot { get; private set; } = null!;
    public string TemplatesRoot { get; private set; } = null!;
    public string AdminToken { get; private set; } = null!;
    public string TeacherToken { get; private set; } = null!;
    public string Teacher2Token { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var connectionString = await CreateDatabaseAsync();
        StorageRoot = Path.Combine(Path.GetTempPath(), "staff-api-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(StorageRoot);
        TemplatesRoot = Path.Combine(FindRepositoryRoot(), "templates");

        await using (var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options))
            await context.Database.MigrateAsync();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = connectionString,
                    ["Storage:Root"] = StorageRoot,
                    ["Templates:Root"] = TemplatesRoot,
                    ["Integrations:Student:BearerToken"] = "integration-test-service-token",
                    ["Serilog:MinimumLevel:Default"] = "Warning"
                })).ConfigureTestServices(services =>
                {
                    services.RemoveAll<IStudentFileClient>();
                    services.AddSingleton<IStudentFileClient, TestStudentFileClient>();
                }));

        Client = Factory.CreateClient();
        using var response = await Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        AdminToken = await LoginAsync("admin@example.com", "Admin123!");
        TeacherToken = await LoginAsync("teacher@example.com", "Teacher123!");
        Teacher2Token = await LoginAsync("smirnova@example.com", "Teacher123!");
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        using var body = JsonContent(new { email, password });
        using var response = await Client.PostAsync("/api/v1/auth/login", body);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("accessToken").GetString()!;
    }

    internal static StringContent JsonContent(object payload)
        => new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

    public async Task DisposeAsync()
    {
        Client.Dispose();
        Factory.Dispose();
        if (Directory.Exists(StorageRoot)) Directory.Delete(StorageRoot, recursive: true);

        if (_container is not null)
        {
            await _container.DisposeAsync();
            return;
        }

        if (_localDatabase is null) return;
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(LocalAdminConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_localDatabase}\"", connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<string> CreateDatabaseAsync()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("STAFF_TEST_FORCE_LOCAL"), "1", StringComparison.Ordinal))
        {
            try
            {
                _container = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
                await _container.StartAsync();
                return _container.GetConnectionString();
            }
            catch
            {
                if (_container is not null) await _container.DisposeAsync();
                _container = null;
            }
        }

        _localDatabase = "staff_tests_" + Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(LocalAdminConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{_localDatabase}\"", connection);
        await command.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(LocalAdminConnectionString()) { Database = _localDatabase }.ConnectionString;
    }

    private static string LocalAdminConnectionString()
    {
        var host = Environment.GetEnvironmentVariable("STAFF_TEST_DB_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("STAFF_TEST_DB_PORT") ?? "5432";
        var user = Environment.GetEnvironmentVariable("STAFF_TEST_DB_USER") ?? "postgres";
        var password = Environment.GetEnvironmentVariable("STAFF_TEST_DB_PASSWORD") ?? "postgres";
        return $"Host={host};Port={port};Username={user};Password={password};Database=postgres";
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "templates", "curriculum-import.xlsx"))) return directory.FullName;
        }

        throw new DirectoryNotFoundException("Не найден каталог templates с шаблоном импорта");
    }
}

internal sealed class TestStudentFileClient : IStudentFileClient
{
    public Task<byte[]> DownloadAsync(string relativeUrl, CancellationToken ct) => Task.FromResult(TestData.MinimalDocx());
}
