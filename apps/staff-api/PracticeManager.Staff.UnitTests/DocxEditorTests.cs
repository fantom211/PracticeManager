using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using FluentAssertions;
using PracticeManager.Staff.Infrastructure.Documents;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class DocxEditorTests
{
    private static readonly Dictionary<string, string> Values = new(StringComparer.Ordinal)
    {
        ["student_name"] = "Петрову Сергею",
        ["college_short_name"] = "Техникум",
        ["college_phone"] = "123-45-67"
    };

    [Fact]
    public void TextOf_ConcatenatesAllTextRuns()
    {
        var paragraph = Runs("Привет ", "{{student_name}}");

        DocxEditor.TextOf(paragraph).Should().Be("Привет {{student_name}}");
    }

    [Fact]
    public void SetText_KeepsFirstRunAndClearsTheRest()
    {
        var paragraph = Runs("а", "б", "в");

        DocxEditor.SetText(paragraph, "новый текст");

        DocxEditor.TextOf(paragraph).Should().Be("новый текст");
        paragraph.Descendants<Text>().First().Space?.Value.Should().Be(SpaceProcessingModeValues.Preserve);
    }

    [Fact]
    public void SetText_AppendsRunToEmptyParagraph()
    {
        var paragraph = new Paragraph();

        DocxEditor.SetText(paragraph, "текст");

        DocxEditor.TextOf(paragraph).Should().Be("текст");
        paragraph.Descendants<Text>().Should().ContainSingle();
    }

    [Fact]
    public void ReplaceTokens_ReplacesKnownTokensAndReportsUnknownOnes()
    {
        var paragraph = Runs("Заявление {{student_name}} от {{unknown_token}}");

        var unknown = DocxEditor.ReplaceTokens(paragraph, Values);

        DocxEditor.TextOf(paragraph).Should().Be("Заявление Петрову Сергею от {{unknown_token}}");
        unknown.Should().Equal("unknown_token");
    }

    [Fact]
    public void ReplaceInParts_ProcessesDocumentHeaderAndFooter()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart()!;
        part.Document = new Document(new Body(new Paragraph(new Run(new Text("{{college_short_name}}")))));
        var header = part.AddNewPart<HeaderPart>();
        header.Header = new Header(new Paragraph(new Run(new Text("{{college_phone}}"))));
        var footer = part.AddNewPart<FooterPart>();
        footer.Footer = new Footer(new Paragraph(new Run(new Text("{{unknown_token}}"))));

        DocxEditor.ReplaceInParts(part, Values, out var unknown);

        DocxEditor.TextOf(part.Document).Should().Be("Техникум");
        DocxEditor.TextOf(header.Header).Should().Be("123-45-67");
        unknown.Should().Equal("unknown_token");
    }

    [Fact]
    public void ExpandBlocks_ClonesTemplateRowsForEachItem()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart()!;
        var table = new Table(
            MarkerRow("{{#component_rows}}"),
            new TableRow(new Paragraph(new Run(new Text("{{component_name}} — {{component_period}}")))),
            MarkerRow("{{/component_rows}}"),
            MarkerRow("Итого"));
        part.Document = new Document(new Body(table));
        var items = new List<IReadOnlyDictionary<string, string>>
        {
            new Dictionary<string, string> { ["component_name"] = "Практика А", ["component_period"] = "01.03.2027" },
            new Dictionary<string, string> { ["component_name"] = "Практика B", ["component_period"] = "14.03.2027" }
        };

        DocxEditor.ExpandBlocks(part, new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
        {
            ["component_rows"] = items
        });

        var rows = table.Elements<TableRow>().ToList();
        rows.Should().HaveCount(3);
        DocxEditor.TextOf(rows[0]).Should().Be("Практика А — 01.03.2027");
        DocxEditor.TextOf(rows[1]).Should().Be("Практика B — 14.03.2027");
        DocxEditor.TextOf(rows[2]).Should().Be("Итого");
    }

    [Fact]
    public void ExpandBlocks_ThrowsWhenClosingMarkerIsMissing()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart()!;
        var table = new Table(
            MarkerRow("{{#component_rows}}"),
            new TableRow(new Paragraph(new Run(new Text("{{component_name}}")))));
        part.Document = new Document(new Body(table));

        var act = () => DocxEditor.ExpandBlocks(part,
            new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
            {
                ["component_rows"] = [new Dictionary<string, string> { ["component_name"] = "Практика А" }]
            });

        act.Should().Throw<InvalidOperationException>().WithMessage("*Не найден маркер завершения*");
    }

    [Fact]
    public void SectionInspection_CountsSectionsAndDetectsLandscapeOrientation()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart()!;
        var body = new Body(
            new Paragraph(new ParagraphProperties(Section(Portrait()))),
            new Paragraph(new ParagraphProperties(Section(Landscape()))),
            new SectionProperties(Portrait()));
        part.Document = new Document(body);

        DocxEditor.SectionCount(part).Should().Be(3);
        DocxEditor.HasLandscapeSection(part).Should().BeTrue();
    }

    [Fact]
    public void HasLandscapeSection_IsFalseForPortraitOnlyDocument()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart()!;
        part.Document = new Document(new Body(new SectionProperties(Portrait())));

        DocxEditor.HasLandscapeSection(part).Should().BeFalse();
    }

    [Fact]
    public void HasUnresolvedTokens_DetectsTokensInBodyAndHeaders()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var part = document.AddMainDocumentPart()!;
        part.Document = new Document(new Body(new Paragraph(new Run(new Text("{{student_name}}")))));
        var header = part.AddNewPart<HeaderPart>();
        header.Header = new Header(new Paragraph(new Run(new Text("{{college_phone}}"))));

        DocxEditor.HasUnresolvedTokens(part).Should().BeTrue();

        DocxEditor.ReplaceInParts(part, Values, out _);

        DocxEditor.HasUnresolvedTokens(part).Should().BeFalse();
    }

    private static Paragraph Runs(params string[] texts)
        => new(texts.Select(text => new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve })));

    private static TableRow MarkerRow(string text) => new(new Paragraph(new Run(new Text(text))));

    private static SectionProperties Section(PageSize size) => new(size);

    private static PageSize Portrait() => new() { Width = 11906U, Height = 16838U };

    private static PageSize Landscape()
        => new() { Width = 16838U, Height = 11906U, Orient = PageOrientationValues.Landscape };
}
