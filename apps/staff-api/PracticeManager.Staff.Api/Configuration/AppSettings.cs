namespace PracticeManager.Staff.Api.Configuration;

/// <summary>Application configuration sections validated at startup.</summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "practice-portal-staff";
    public string Audience { get; set; } = "practice-portal";
    public int LifetimeHours { get; set; } = 8;
}

public sealed class StorageSettings
{
    public const string SectionName = "Storage";

    public string Root { get; set; } = "storage";
}

public sealed class TemplateSettings
{
    public const string SectionName = "Templates";

    public string Root { get; set; } = "templates";
}
