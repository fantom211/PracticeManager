using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Extensions;
using PracticeManager.Staff.Api.Extensions;
using PracticeManager.Staff.Api.Filters;
using PracticeManager.Staff.Infrastructure.Data;
using Serilog;
using Swashbuckle.AspNetCore.Swagger;

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .AddEnvironmentVariables()
        .Build())
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/staff-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    ResolvePath(builder.Configuration, "Storage:Root", builder.Environment.ContentRootPath, "storage");
    ResolvePath(builder.Configuration, "Templates:Root", builder.Environment.ContentRootPath, "templates");
    builder.Host.UseSerilog();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddProblemDetails();
    builder.Services.AddStaffServices(builder.Configuration);
    builder.Services.AddStaffWeb(builder.Configuration);

    var app = builder.Build();
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnostics, context) =>
        {
            diagnostics.Set("UserId", context.User.FindFirst("sub")?.Value ?? "anonymous");
            diagnostics.Set("TraceId", context.TraceIdentifier);
        };
    });
    app.UseStaffPipeline();

    app.MapGet("/health", () => Results.Text("ok", "text/plain"))
        .WithName("Health");
    app.MapGet("/ready", async (AppDbContext db, IConfiguration configuration) =>
    {
        if (!await db.Database.CanConnectAsync()) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        var root = configuration.GetValue("Storage:Root", "storage") ?? "storage";
        var fullRoot = Path.GetFullPath(root, Directory.GetCurrentDirectory());
        if (!Directory.Exists(fullRoot)) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        var probe = Path.Combine(fullRoot, $".ready-{Guid.NewGuid():N}");
        try
        {
            await File.WriteAllTextAsync(probe, "ok");
        }
        catch (IOException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        finally
        {
            if (File.Exists(probe)) File.Delete(probe);
        }
        return Results.Ok(new { status = "ready" });
    }).WithName("Ready");

    app.MapGet("/openapi.json", (ISwaggerProvider provider) =>
    {
        using var writer = new StringWriter();
        provider.GetSwagger("v1").SerializeAsV3(new Microsoft.OpenApi.Writers.OpenApiJsonWriter(writer));
        return Results.Content(writer.ToString(), "application/json");
    }).WithName("OpenApi");

    using (var scope = app.Services.CreateScope())
    {
        if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }

    Log.Information("Staff API запущена");
    await app.RunAsync();
    return 0;
}
catch (Exception exception)
{
    Log.Fatal(exception, "Ошибка запуска Staff API");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program
{
    private static void ResolvePath(IConfiguration configuration, string key, string contentRoot, string fallback)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value)) value = fallback;
        configuration[key] = Path.IsPathRooted(value) ? value : Path.GetFullPath(value, contentRoot);
    }
}
