using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Api.Auth;
using PracticeManager.Staff.Api.Configuration;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Auth;
using PracticeManager.Staff.Application.Services;
using PracticeManager.Staff.Infrastructure.Audit;
using PracticeManager.Staff.Infrastructure.Auth;
using PracticeManager.Staff.Infrastructure.Data;
using PracticeManager.Staff.Infrastructure.Documents;
using PracticeManager.Staff.Infrastructure.Spreadsheets;
using PracticeManager.Staff.Infrastructure.Storage;

namespace PracticeManager.Staff.Api.Extensions;

/// <summary>Composition root for application and infrastructure services.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStaffServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);

        var jwt = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        if (jwt.Key.Length < 32) throw new InvalidOperationException("Jwt:Key must contain at least 32 characters");
        services.AddSingleton(jwt);
        services.Configure<StorageOptions>(options => options.Root = configuration.GetSection(StorageSettings.SectionName).GetValue(nameof(StorageSettings.Root), "storage") ?? "storage");
        services.Configure<TemplateOptions>(options => options.Root = configuration.GetSection(TemplateSettings.SectionName).GetValue(nameof(TemplateSettings.Root), "templates") ?? "templates");

        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")
                ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured"),
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory"))
            .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<DemoDataSeeder>();

        services.AddScoped<AuditInterceptor>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<PasswordHasher<PracticeManager.Staff.Domain.Entities.AppUser>>();
        services.AddSingleton<PasswordService>();
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IExcelService, ExcelService>();
        services.AddSingleton<IFileStorage, FileStorage>();
        services.AddSingleton<IDocumentRenderer, DocxRenderer>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<TeachingWorkspaceService>();
        services.AddScoped<AcademicPlanningService>();
        services.AddScoped<StudentEventService>();
        services.AddHttpClient<IStudentFileClient, StudentFileClient>(client => client.Timeout = TimeSpan.FromSeconds(10))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<IReferenceService, ReferenceService>();
        services.AddScoped<ICurriculumService, CurriculumService>();
        services.AddScoped<IPracticeService, PracticeService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IContractService, ContractService>();
        services.AddScoped<IDocumentTemplateService, DocumentTemplateService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IAssessmentService, AssessmentService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditService, AuditService>();
        return services;
    }
}
