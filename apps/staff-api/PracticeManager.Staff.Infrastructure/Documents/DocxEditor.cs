using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace PracticeManager.Staff.Infrastructure.Documents;

/// <summary>In-place OpenXML editing: tokens may be split across runs; section layout is never rebuilt.</summary>
public static partial class DocxEditor
{
    [GeneratedRegex(@"\{\{([a-z0-9_]+)\}\}")]
    private static partial Regex TokenPattern();

    public static string TextOf(OpenXmlElement element)
    {
        var sb = new StringBuilder();
        foreach (var text in element.Descendants<Text>()) sb.Append(text.Text);
        return sb.ToString();
    }

    public static void SetText(Paragraph paragraph, string value)
    {
        var texts = paragraph.Descendants<Text>().ToList();
        if (texts.Count == 0)
        {
            paragraph.Append(new Run(new Text(value) { Space = SpaceProcessingModeValues.Preserve }));
            return;
        }

        texts[0].Text = value;
        texts[0].Space = SpaceProcessingModeValues.Preserve;
        foreach (var text in texts.Skip(1)) text.Text = string.Empty;
    }

    /// <summary>Replaces all tokens in the element; returns names that had no value.</summary>
    public static IReadOnlyList<string> ReplaceTokens(OpenXmlElement root, IReadOnlyDictionary<string, string> values)
    {
        var unknown = new HashSet<string>(StringComparer.Ordinal);
        var paragraphs = root is Paragraph rootParagraph
            ? root.Descendants<Paragraph>().Prepend(rootParagraph)
            : root.Descendants<Paragraph>();
        foreach (var paragraph in paragraphs)
        {
            var texts = paragraph.Descendants<Text>().ToList();
            if (texts.Count == 0) continue;

            var builder = new StringBuilder();
            var spans = new List<(Text Node, int Start, int Length)>();
            foreach (var text in texts)
            {
                var value = text.Text ?? string.Empty;
                spans.Add((text, builder.Length, value.Length));
                builder.Append(value);
            }

            var content = builder.ToString();
            foreach (Match match in TokenPattern().Matches(content).Cast<Match>().OrderByDescending(m => m.Index))
            {
                var name = match.Groups[1].Value;
                if (!values.TryGetValue(name, out var replacement))
                {
                    unknown.Add(name);
                    continue;
                }

                var start = match.Index;
                var end = start + match.Length;
                foreach (var (node, nodeStart, nodeLength) in spans)
                {
                    if (nodeLength == 0 || nodeStart >= end || nodeStart + nodeLength <= start) continue;
                    var localStart = Math.Max(start - nodeStart, 0);
                    var localEnd = Math.Min(end - nodeStart, nodeLength);
                    var old = node.Text ?? string.Empty;
                    var updated = old[..localStart] + replacement + old[localEnd..];
                    node.Text = updated;
                    node.Space = updated.StartsWith(' ') || updated.EndsWith(' ')
                        ? SpaceProcessingModeValues.Preserve
                        : null;
                }
            }
        }

        return unknown.ToList();
    }

    public static void ReplaceInParts(
        MainDocumentPart part,
        IReadOnlyDictionary<string, string> values,
        out IReadOnlyList<string> unknown)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        found.UnionWith(ReplaceTokens(part.Document, values));
        foreach (var header in part.HeaderParts) found.UnionWith(ReplaceTokens(header.Header, values));
        foreach (var footer in part.FooterParts) found.UnionWith(ReplaceTokens(footer.Footer, values));
        unknown = found.ToList();
    }

    public static void ExpandBlocks(
        MainDocumentPart part,
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> blocks)
    {
        foreach (var table in part.Document.Descendants<Table>().ToList())
        {
            var rows = table.Elements<TableRow>().ToList();
            foreach (var (name, items) in blocks)
            {
                var start = rows.FirstOrDefault(r => TextOf(r).Trim() == "{{#" + name + "}}");
                if (start is null) continue;
                var startIndex = rows.IndexOf(start);
                var end = rows.Skip(startIndex + 1).FirstOrDefault(r => TextOf(r).Trim() == "{{/" + name + "}}")
                          ?? throw new InvalidOperationException($"Не найден маркер завершения блока {name}");
                var endIndex = rows.IndexOf(end);
                var templateRows = rows.Skip(startIndex + 1).Take(endIndex - startIndex - 1).ToList();
                if (templateRows.Count == 0) throw new InvalidOperationException($"Пустой блок {name}");

                foreach (var item in items)
                {
                    foreach (var templateRow in templateRows)
                    {
                        var clone = (TableRow)templateRow.CloneNode(true);
                        ReplaceTokens(clone, item);
                        table.InsertBefore(clone, end);
                    }
                }

                foreach (var templateRow in templateRows) table.RemoveChild(templateRow);
                table.RemoveChild(start);
                table.RemoveChild(end);
                rows.Remove(start);
                rows.Remove(end);
                foreach (var templateRow in templateRows) rows.Remove(templateRow);
            }
        }
    }

    public static int SectionCount(MainDocumentPart part)
        => part.Document.Descendants<SectionProperties>().Count();

    public static bool HasLandscapeSection(MainDocumentPart part)
        => part.Document.Descendants<SectionProperties>().Any(section =>
        {
            var size = section.GetFirstChild<PageSize>();
            return size?.Orient?.Value == PageOrientationValues.Landscape
                   || (size?.Width is { } width && size.Height is { } height && width.Value > height.Value);
        });

    public static bool HasUnresolvedTokens(MainDocumentPart part)
    {
        var text = TextOf(part.Document)
                   + string.Concat(part.HeaderParts.Select(h => TextOf(h.Header)))
                   + string.Concat(part.FooterParts.Select(f => TextOf(f.Footer)));
        return text.Contains("{{", StringComparison.Ordinal);
    }
}
