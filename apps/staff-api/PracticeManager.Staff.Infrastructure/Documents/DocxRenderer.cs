using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Options;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;
using PracticeManager.Staff.Application.Tokens;

namespace PracticeManager.Staff.Infrastructure.Documents;

public sealed class TemplateOptions
{
    public string Root { get; set; } = "templates";
}

public sealed partial class DocxRenderer : IDocumentRenderer
{
    private readonly TemplateOptions _options;

    public DocxRenderer(IOptions<TemplateOptions> options) => _options = options.Value;

    public Task<RenderedDocument> RenderContractAsync(ContractRenderData data, CancellationToken cancellationToken = default)
        => RenderAsync("contract", "contract.docx", data.Values, new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
        {
            ["component_rows"] = data.Components,
            ["premises_rows"] = data.Premises
        }, 3, true, cancellationToken);

    public Task<RenderedDocument> RenderDirectionAsync(DirectionRenderData data, CancellationToken cancellationToken = default)
        => RenderAsync("direction", "direction.docx", data.Values, new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>(), 1, false, cancellationToken);

    private async Task<RenderedDocument> RenderAsync(
        string code,
        string fileName,
        IReadOnlyDictionary<string, string> values,
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> blocks,
        int expectedSections,
        bool landscapeExpected,
        CancellationToken cancellationToken)
    {
        var templatePath = Path.Combine(_options.Root, fileName);
        if (!File.Exists(templatePath))
            throw Errors.Unprocessable($"Шаблон {fileName} не найден по пути {templatePath}");

        var manifest = TemplateManifest.Load(Path.Combine(_options.Root, code + ".json"));
        var missing = manifest.Tokens.Where(t => !values.ContainsKey(t)).ToList();
        if (missing.Count > 0)
            throw Errors.Unprocessable("Не заданы обязательные значения токенов: " + string.Join(", ", missing));

        foreach (var (blockName, items) in blocks)
        {
            if (items.Count == 0)
                throw Errors.Unprocessable($"Для блока {blockName} не передано ни одной строки");
            var required = blockName == "component_rows" ? TokenDictionary.ComponentTokens : TokenDictionary.PremiseTokens;
            if (items.Any(item => required.Any(token => !item.ContainsKey(token))))
                throw Errors.Unprocessable($"В строках блока {blockName} отсутствуют обязательные токены");
        }

        byte[] bytes;
        using (var stream = new MemoryStream())
        {
            await using (var source = File.OpenRead(templatePath))
                await source.CopyToAsync(stream, cancellationToken);
            stream.Position = 0;

            using (var document = WordprocessingDocument.Open(stream, true))
            {
                var part = document.MainDocumentPart
                           ?? throw new InvalidOperationException("В шаблоне отсутствует основной документ");
                DocxEditor.ReplaceInParts(part, values, out var unknown);
                if (unknown.Count > 0)
                    throw Errors.Unprocessable("Неизвестные токены в шаблоне: " + string.Join(", ", unknown.Distinct()));

                DocxEditor.ExpandBlocks(part, blocks);

                if (DocxEditor.HasUnresolvedTokens(part))
                    throw Errors.Unprocessable("В результате генерации документа остались незаполненные токены");
                var sections = DocxEditor.SectionCount(part);
                if (sections != expectedSections)
                    throw Errors.Unprocessable($"Ожидалось {expectedSections} секций, получено {sections}");
                if (landscapeExpected && !DocxEditor.HasLandscapeSection(part))
                    throw Errors.Unprocessable("Ландшафтная секция приложения 1 утрачена");
                document.Save();
            }

            bytes = stream.ToArray();
        }

        return new RenderedDocument(bytes, $"{code}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            values.ToDictionary(x => x.Key, x => x.Value));
    }

    public IReadOnlyList<string> ValidateTemplate(string templatePath, string documentType)
    {
        var issues = new List<string>();
        if (!File.Exists(templatePath))
        {
            issues.Add($"Файл шаблона не найден: {templatePath}");
            return issues;
        }

        using var stream = File.OpenRead(templatePath);
        using var document = WordprocessingDocument.Open(stream, false);
        var part = document.MainDocumentPart;
        if (part is null)
        {
            issues.Add("Отсутствует word/document.xml");
            return issues;
        }

        if (document.MainDocumentPart?.WordprocessingCommentsPart is not null)
            issues.Add("Шаблон содержит комментарии");

        if (part.VbaProjectPart != null) issues.Add("Шаблон содержит макросы");
        if (part.ExternalRelationships.Any()) issues.Add("Шаблон содержит внешние ссылки");
        if (documentType is not ("contract" or "direction")) return issues;

        var text = DocxEditor.TextOf(part.Document)
            + string.Concat(part.HeaderParts.Select(h => DocxEditor.TextOf(h.Header)))
            + string.Concat(part.FooterParts.Select(f => DocxEditor.TextOf(f.Footer)));

        foreach (Match match in TokenPattern().Matches(text))
        {
            var token = match.Groups[1].Value;
            if (!TokenDictionary.All.Contains(token, StringComparer.Ordinal))
                issues.Add($"Неизвестный токен: {{{{{token}}}}}");
        }

        foreach (var block in TokenDictionary.Blocks)
        {
            var open = Regex.Matches(text, "\\{\\{#" + block + "\\}\\}").Count;
            var close = Regex.Matches(text, "\\{\\{/" + block + "\\}\\}").Count;
            if (open != close) issues.Add($"Непарный блок {block}");
        }

        var expected = documentType == "contract" ? 3 : 1;
        var sections = DocxEditor.SectionCount(part);
        if (sections != expected) issues.Add($"Ожидалось секций: {expected}, фактически: {sections}");
        if (documentType == "contract" && !DocxEditor.HasLandscapeSection(part))
            issues.Add("Отсутствует ландшафтная секция приложения 1");

        return issues.Distinct().ToList();
    }

    [GeneratedRegex(@"\{\{([a-z0-9_]+)\}\}")]
    private static partial Regex TokenPattern();
}
