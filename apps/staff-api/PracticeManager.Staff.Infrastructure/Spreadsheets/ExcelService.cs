using ClosedXML.Excel;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;

namespace PracticeManager.Staff.Infrastructure.Spreadsheets;

public sealed class ExcelService : IExcelService
{
    private static readonly string[] Headers =
    [
        "№", "Профессиональный модуль", "Вид практики", "Наименование практики", "Семестр", "Курс", "Часы",
        "Дата начала", "Дата окончания"
    ];

    public byte[] CreateCurriculumTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Практики");
        for (var i = 0; i < Headers.Length; i++) sheet.Cell(2, i + 1).Value = Headers[i];
        sheet.Cell(2, 1).Value = "№";
        sheet.Cell(3, 1).Value = 1;
        sheet.Cell(3, 2).Value = "ПМ.02 Разработка и сопровождение информационных систем";
        sheet.Cell(3, 3).Value = "Производственная практика";
        sheet.Cell(3, 4).Value = "Производственная практика";
        sheet.Cell(3, 5).Value = 6;
        sheet.Cell(3, 6).Value = 3;
        sheet.Cell(3, 7).Value = 144;
        sheet.Cell(3, 8).Value = new DateTime(2027, 3, 1);
        sheet.Cell(3, 9).Value = new DateTime(2027, 3, 14);

        var header = sheet.Range(2, 1, 2, Headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#305496");
        header.Style.Alignment.WrapText = true;
        sheet.Range(2, 1, 3, Headers.Length).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        sheet.Range(3, 8, 3, 9).Style.DateFormat.Format = "dd.MM.yyyy";
        sheet.SheetView.FreezeRows(3);
        for (var i = 1; i <= Headers.Length; i++) sheet.Column(i).Width = 24;

        var reference = workbook.AddWorksheet("Справочники");
        reference.Cell(1, 1).Value = "Вид практики";
        reference.Cell(1, 2).Value = "Профессиональный модуль";
        reference.Cell(2, 1).Value = "Учебная практика";
        reference.Cell(3, 1).Value = "Производственная практика";
        reference.Cell(4, 1).Value = "Преддипломная практика";
        reference.Cell(2, 2).Value = "ПМ.01 Разработка программных модулей";
        reference.Cell(3, 2).Value = "ПМ.02 Разработка и сопровождение информационных систем";
        reference.Cell(5, 1).Value = "Даты можно указывать как дату Excel или текстом dd.MM.yyyy / yyyy-MM-dd.";
        reference.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public CurriculumImportPreview Preview(Stream file, IReadOnlyList<string> modules, IReadOnlyList<string> practiceTypes)
    {
        using var workbook = new XLWorkbook(file);
        var sheet = workbook.Worksheets.FirstOrDefault(w => w.Name == "Практики")
                    ?? throw Errors.Unprocessable("В файле отсутствует лист «Практики»");

        var rows = new List<CurriculumImportRow>();
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 2;
        for (var rowNumber = 3; rowNumber <= lastRow; rowNumber++)
        {
            var row = sheet.Row(rowNumber);
            if (row.Cells().All(c => c.GetString().Length == 0)) continue;

            var errors = new List<string>();
            var warnings = new List<string>();
            var moduleText = cell(row, 2);
            var typeText = cell(row, 3);
            var name = cell(row, 4);

            if (string.IsNullOrWhiteSpace(name)) errors.Add("Не указано наименование практики");
            var module = Resolve(moduleText, modules);
            if (module is null && moduleText.Length > 0)
                errors.Add($"Неизвестный профессиональный модуль «{moduleText}». Допустимо: {string.Join(", ", modules)}");
            var practiceType = Resolve(typeText, practiceTypes);
            if (practiceType is null && typeText.Length > 0)
                errors.Add($"Неизвестный вид практики «{typeText}». Допустимо: {string.Join(", ", practiceTypes)}");

            var semester = ParseInt(cell(row, 5), "Семестр", 1, 8, errors);
            var course = ParseInt(cell(row, 6), "Курс", 1, 4, errors);
            var hours = ParseInt(cell(row, 7), "Часы", 1, 2000, errors);
            var start = ParseDate(row.Cell(8), errors);
            var end = ParseDate(row.Cell(9), errors);
            if (start is { } s && end is { } e && s > e) errors.Add("Дата начала позже даты окончания");
            if (start is { } startValue && startValue.Year != 2027) warnings.Add("Дата начала вне учебного года 2026/2027");

            if (name.Length > 0)
            {
                var key = $"{moduleText}|{typeText}|{name}";
                if (seen.TryGetValue(key, out var previous))
                {
                    errors.Add($"Дублируется строка {previous}");
                    rows.First(r => r.RowNumber == previous).Errors.Add($"Дублируется строка {rowNumber}");
                }
                else seen[key] = rowNumber;
            }

            rows.Add(new CurriculumImportRow(rowNumber, module ?? moduleText, practiceType ?? typeText, name,
                semester, course, hours, start, end, errors, warnings));
        }

        return new CurriculumImportPreview(Guid.Empty, rows, rows.Count(r => r.Errors.Count > 0),
            rows.Sum(r => r.Warnings.Count));
    }

    public byte[] Export(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows, string sheetName, string footer)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet(sheetName.Length > 31 ? sheetName[..31] : sheetName);
        for (var column = 0; column < headers.Count; column++) sheet.Cell(1, column + 1).Value = headers[column];

        var header = sheet.Range(1, 1, 1, Math.Max(headers.Count, 1));
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#305496");
        header.Style.Alignment.WrapText = true;
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        for (var r = 0; r < rows.Count; r++)
        {
            for (var c = 0; c < headers.Count; c++)
            {
                var value = c < rows[r].Count ? rows[r][c] : null;
                var cell = sheet.Cell(r + 2, c + 1);
                switch (value)
                {
                    case null: break;
                    case DateOnly date: cell.Value = date.ToDateTime(TimeOnly.MinValue); cell.Style.DateFormat.Format = "dd.MM.yyyy"; break;
                    case DateTime dt: cell.Value = dt; cell.Style.DateFormat.Format = "dd.MM.yyyy"; break;
                    case DateTimeOffset dto: cell.Value = dto.DateTime; cell.Style.DateFormat.Format = "dd.MM.yyyy"; break;
                    case int number: cell.Value = number; cell.Style.NumberFormat.Format = "# ##0"; break;
                    case decimal dec: cell.Value = dec; cell.Style.NumberFormat.Format = "# ##0,00"; break;
                    default: cell.Value = value.ToString() ?? string.Empty; break;
                }
            }
        }

        sheet.SheetView.FreezeRows(1);
        var dataRange = sheet.Range(1, 1, rows.Count + 1, Math.Max(headers.Count, 1));
        dataRange.SetAutoFilter();
        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        sheet.Cell(rows.Count + 3, 1).Value = footer;
        for (var c = 1; c <= headers.Count; c++)
        {
            var width = Math.Min(60, Math.Max(12,
                headers[c - 1].Length + 2));
            sheet.Column(c).Width = width;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string cell(IXLRow row, int index) => row.Cell(index).GetString().Trim();

    private static string? Resolve(string value, IReadOnlyList<string> options)
        => options.FirstOrDefault(o => string.Equals(o.Trim(), value, StringComparison.OrdinalIgnoreCase));

    private static int? ParseInt(string text, string field, int min, int max, List<string> errors)
    {
        if (text.Length == 0) return null;
        if (!int.TryParse(text, out var value) || value < min || value > max)
        {
            errors.Add($"Некорректное значение «{text}» для поля «{field}» (допустимо {min}–{max})");
            return null;
        }
        return value;
    }

    private static DateOnly? ParseDate(IXLCell cell, List<string> errors)
    {
        if (cell.GetString().Length == 0 && cell.DataType == XLDataType.Blank) return null;
        if (cell.DataType == XLDataType.DateTime) return DateOnly.FromDateTime(cell.GetDateTime());
        var text = cell.GetString().Trim();
        if (text.Length == 0) return null;
        if (DateOnly.TryParseExact(text, ["dd.MM.yyyy", "yyyy-MM-dd"], null,
                System.Globalization.DateTimeStyles.None, out var date)) return date;
        errors.Add($"Некорректная дата «{text}» (ожидается dd.MM.yyyy или yyyy-MM-dd)");
        return null;
    }
}
