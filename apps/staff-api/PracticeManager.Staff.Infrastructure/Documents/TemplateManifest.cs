using System.Text.Json;

namespace PracticeManager.Staff.Infrastructure.Documents;

public sealed class TemplateManifest
{
    public string Code { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public List<string> Tokens { get; set; } = new();
    public List<string> Blocks { get; set; } = new();
    public int Sections { get; set; } = 1;
    public string Sha256 { get; set; } = string.Empty;

    public static TemplateManifest Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<TemplateManifest>(json)
               ?? throw new InvalidOperationException($"Не удалось прочитать манифест шаблона: {path}");
    }
}
