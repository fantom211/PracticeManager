using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using FluentAssertions;
using Microsoft.Extensions.Options;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Tokens;
using PracticeManager.Staff.Infrastructure.Documents;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class DocxRendererTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "staff-docx-tests-" + Guid.NewGuid().ToString("N"));

    public DocxRendererTests() => Directory.CreateDirectory(_root);

    [Fact]
    public void TemplateManifest_LoadReadsAllFields()
    {
        var path = WriteContractManifest(_root);

        var manifest = TemplateManifest.Load(path);

        manifest.Code.Should().Be("contract");
        manifest.DocumentType.Should().Be("contract");
        manifest.Version.Should().Be(2);
        manifest.Sections.Should().Be(3);
        manifest.Tokens.Should().Contain("contract_number");
        manifest.Blocks.Should().Equal("component_rows", "premises_rows");
    }

    [Fact]
    public void ValidateTemplate_AcceptsValidContractTemplate()
    {
        var path = CreateContractTemplate(_root);

        Renderer().ValidateTemplate(path, "contract").Should().BeEmpty();
    }

    [Fact]
    public void ValidateTemplate_ReportsMissingFile()
    {
        var issues = Renderer().ValidateTemplate(Path.Combine(_root, "missing.docx"), "contract");

        issues.Should().ContainSingle().Which.Should().Contain("Файл шаблона не найден");
    }

    [Fact]
    public void ValidateTemplate_DetectsUnknownTokensAndUnpairedBlocks()
    {
        var root = Path.Combine(_root, "unknown");
        Directory.CreateDirectory(root);
        var path = CreateContractTemplate(root, includeUnknownToken: true);

        var issues = Renderer().ValidateTemplate(path, "contract");

        issues.Should().Contain("Неизвестный токен: {{bogus_token}}");
    }

    [Fact]
    public void ValidateTemplate_DetectsUnpairedBlockAndComments()
    {
        var root = Path.Combine(_root, "unpaired");
        Directory.CreateDirectory(root);
        var path = CreateContractTemplate(root, unpairedBlock: true, withComments: true);

        var issues = Renderer().ValidateTemplate(path, "contract");

        issues.Should().Contain("Непарный блок component_rows");
        issues.Should().Contain("Шаблон содержит комментарии");
    }

    [Fact]
    public void ValidateTemplate_ChecksExpectedSectionCount()
    {
        var path = CreateContractTemplate(_root);

        var issues = Renderer().ValidateTemplate(path, "direction");

        issues.Should().Contain("Ожидалось секций: 1, фактически: 3");
    }

    [Fact]
    public async Task RenderContractAsync_ReplacesTokensAndExpandsBlocks()
    {
        CreateContractTemplate(_root);

        var rendered = await Renderer().RenderContractAsync(new ContractRenderData(
            ContractValues(), Components(), Premises()));

        using var stream = new MemoryStream(rendered.Content);
        using var document = WordprocessingDocument.Open(stream, false);
        var part = document.MainDocumentPart!;
        var text = DocxEditor.TextOf(part.Document) + DocxEditor.TextOf(part.HeaderParts.First().Header);
        text.Should().Contain("Договор 12/2026 от 1 марта 2026 г.");
        text.Should().Contain("ИНН 3906123455");
        text.Should().Contain("Техникум");
        text.Should().Contain("Практика А — 01.03.2027");
        text.Should().Contain("Помещение 1 — ул. Центральная, 1");
        text.Should().NotContain("{{");
        rendered.ContentType.Should().Be("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        rendered.FileName.Should().EndWith(".docx");
        rendered.Values["contract_number"].Should().Be("12/2026");
    }

    [Fact]
    public async Task RenderContractAsync_RejectsMissingManifestValues()
    {
        CreateContractTemplate(_root);
        var values = ContractValues();
        values.Remove("organization_inn");

        var act = () => Renderer().RenderContractAsync(new ContractRenderData(values, Components(), Premises()));

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task RenderContractAsync_RejectsEmptyBlock()
    {
        CreateContractTemplate(_root);

        var act = () => Renderer().RenderContractAsync(new ContractRenderData(ContractValues(), [], Premises()));

        (await act.Should().ThrowAsync<ServiceException>()).Which.Message.Should().Contain("component_rows");
    }

    [Fact]
    public async Task RenderContractAsync_RejectsUnknownTemplateToken()
    {
        var root = Path.Combine(_root, "unknown");
        Directory.CreateDirectory(root);
        CreateContractTemplate(root, includeUnknownToken: true);

        var act = () => new DocxRenderer(Options.Create(new TemplateOptions { Root = root }))
            .RenderContractAsync(new ContractRenderData(ContractValues(), Components(), Premises()));

        (await act.Should().ThrowAsync<ServiceException>()).Which.Message.Should().Contain("bogus_token");
    }

    [Fact]
    public async Task RenderDirectionAsync_RendersSingleSectionTemplate()
    {
        var root = Path.Combine(_root, "direction");
        Directory.CreateDirectory(root);
        CreateDirectionTemplate(root);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["direction_number"] = "3/2026",
            ["student_dative_full_name"] = "Петрову Сергею"
        };

        var rendered = await new DocxRenderer(Options.Create(new TemplateOptions { Root = root }))
            .RenderDirectionAsync(new DirectionRenderData(values));

        using var stream = new MemoryStream(rendered.Content);
        using var document = WordprocessingDocument.Open(stream, false);
        DocxEditor.TextOf(document.MainDocumentPart!.Document).Should().Be("Направление 3/2026 для Петрову Сергею");
    }

    [Fact]
    public async Task RenderDirectionAsync_RejectsMissingTemplateFile()
    {
        var act = () => Renderer().RenderDirectionAsync(new DirectionRenderData(new Dictionary<string, string>()));

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(422);
    }

    private DocxRenderer Renderer() => new(Options.Create(new TemplateOptions { Root = _root }));

    private static string CreateContractTemplate(string root, bool includeUnknownToken = false,
        bool unpairedBlock = false, bool withComments = false)
    {
        var path = Path.Combine(root, "contract.docx");
        using (var stream = File.Create(path))
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var part = document.AddMainDocumentPart()!;
            var body = new Body(
                new Paragraph(new Run(new Text("Договор {{contract_number}} от {{contract_date_long}}"))),
                new Paragraph(new Run(new Text("ИНН {{organization_inn}}"))),
                new Paragraph(new ParagraphProperties(SectionProperties(Portrait()))));
            if (includeUnknownToken)
                body.Append(new Paragraph(new Run(new Text("{{bogus_token}}"))));
            body.Append(BlockTable(unpairedBlock));
            body.Append(new Paragraph(new ParagraphProperties(SectionProperties(Landscape()))));
            body.Append(SectionProperties(Portrait()));
            part.Document = new Document(body);

            var header = part.AddNewPart<HeaderPart>();
            header.Header = new Header(new Paragraph(new Run(new Text("{{college_short_name}}"))));
            if (withComments) part.AddNewPart<WordprocessingCommentsPart>().Comments = new Comments();
        }

        WriteContractManifest(root);
        return path;
    }

    private static void CreateDirectionTemplate(string root)
    {
        var path = Path.Combine(root, "direction.docx");
        using (var stream = File.Create(path))
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var part = document.AddMainDocumentPart()!;
            part.Document = new Document(new Body(
                new Paragraph(new Run(new Text("Направление {{direction_number}} для {{student_dative_full_name}}"))),
                SectionProperties(Portrait())));
        }

        File.WriteAllText(Path.Combine(root, "direction.json"), JsonSerializer.Serialize(new TemplateManifest
        {
            Code = "direction",
            DocumentType = "direction",
            Tokens = ["direction_number", "student_dative_full_name"],
            Sections = 1
        }));
    }

    private static string WriteContractManifest(string root)
    {
        var path = Path.Combine(root, "contract.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new TemplateManifest
        {
            Code = "contract",
            DocumentType = "contract",
            Version = 2,
            Tokens =
            [
                "contract_number", "contract_date_long", "organization_inn", "college_short_name",
                "component_name", "component_period", "premises_name"
            ],
            Blocks = ["component_rows", "premises_rows"],
            Sections = 3,
            Sha256 = "test"
        }));
        return path;
    }

    private static Table BlockTable(bool unpaired)
    {
        var table = new Table(
            Row("{{#component_rows}}"),
            Row("{{component_name}} — {{component_period}}"),
            Row("{{/component_rows}}"),
            Row("{{#premises_rows}}"),
            Row("{{premises_name}} — {{premises_address}}"),
            Row("{{/premises_rows}}"));
        if (unpaired)
        {
            table.RemoveChild(table.Elements<TableRow>().ElementAt(2));
        }

        return table;
    }

    private static TableRow Row(string text) => new(new TableCell(new Paragraph(new Run(new Text(text)))));

    private static SectionProperties SectionProperties(PageSize size) => new(size);

    private static PageSize Portrait() => new() { Width = 11906U, Height = 16838U };

    private static PageSize Landscape()
        => new() { Width = 16838U, Height = 11906U, Orient = PageOrientationValues.Landscape };

    private static Dictionary<string, string> ContractValues()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var token in TokenDictionary.All) values[token] = "заполнено";
        values["contract_number"] = "12/2026";
        values["contract_date_long"] = "1 марта 2026 г.";
        values["organization_inn"] = "3906123455";
        values["college_short_name"] = "Техникум";
        values["component_name"] = "Практика А";
        values["component_period"] = "01.03.2027";
        values["premises_name"] = "Помещение 1";
        values["premises_address"] = "ул. Центральная, 1";
        return values;
    }

    private static List<Dictionary<string, string>> Components()
    {
        var item = TokenDictionary.ComponentTokens.ToDictionary(token => token, token => "component-" + token,
            StringComparer.Ordinal);
        item["component_name"] = "Практика А";
        item["component_period"] = "01.03.2027";
        return [item];
    }

    private static List<Dictionary<string, string>> Premises()
        => [new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["premises_name"] = "Помещение 1",
            ["premises_address"] = "ул. Центральная, 1"
        }];

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
