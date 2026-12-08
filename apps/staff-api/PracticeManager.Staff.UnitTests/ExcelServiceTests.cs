using ClosedXML.Excel;
using FluentAssertions;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Infrastructure.Spreadsheets;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class ExcelServiceTests
{
    private static readonly string[] Modules = ["ПМ.01", "ПМ.02"];
    private static readonly string[] PracticeTypes = ["Учебная практика", "Производственная практика"];

    private readonly ExcelService _service = new();

    [Fact]
    public void CreateCurriculumTemplate_ContainsHeadersReferenceSheetAndDateCells()
    {
        using var workbook = new XLWorkbook(new MemoryStream(_service.CreateCurriculumTemplate()));

        workbook.Worksheets.Select(w => w.Name).Should().Contain(["Практики", "Справочники"]);
        var sheet = workbook.Worksheet("Практики");
        sheet.Cell(2, 8).GetString().Should().Be("Дата начала");
        sheet.Cell(3, 8).DataType.Should().Be(XLDataType.DateTime);
        sheet.Cell(3, 8).GetDateTime().Date.Should().Be(new DateTime(2027, 3, 1));
        sheet.Cell(3, 9).GetDateTime().Date.Should().Be(new DateTime(2027, 3, 14));
        workbook.Worksheet("Справочники").Cell(5, 1).GetString().Should().Contain("dd.MM.yyyy");
    }

    [Fact]
    public void Preview_ParsesExcelDatesAndBothTextFormats()
    {
        using var source = new XLWorkbook();
        var sheet = source.AddWorksheet("Практики");
        AddRow(sheet, 3, "ПМ.01", "Учебная практика", "Практика А", new DateTime(2027, 3, 1), new DateTime(2027, 3, 14));
        AddRow(sheet, 4, "ПМ.01", "Учебная практика", "Практика B", "14.03.2027", "2027-03-20");

        using var stream = new MemoryStream();
        source.SaveAs(stream);
        stream.Position = 0;

        var preview = _service.Preview(stream, Modules, PracticeTypes);

        preview.Errors.Should().Be(0);
        preview.Rows.Should().HaveCount(2);
        preview.Rows[0].PlannedStart.Should().Be(new DateOnly(2027, 3, 1));
        preview.Rows[0].PlannedEnd.Should().Be(new DateOnly(2027, 3, 14));
        preview.Rows[1].PlannedStart.Should().Be(new DateOnly(2027, 3, 14));
        preview.Rows[1].PlannedEnd.Should().Be(new DateOnly(2027, 3, 20));
    }

    [Fact]
    public void Preview_ReportsInvalidDatesReversedPeriodDuplicatesAndYearWarning()
    {
        using var source = new XLWorkbook();
        var sheet = source.AddWorksheet("Практики");
        AddRow(sheet, 3, "ПМ.01", "Учебная практика", "Практика А", new DateTime(2027, 3, 1), new DateTime(2027, 3, 14));
        AddRow(sheet, 4, "ПМ.01", "Учебная практика", "Практика А", "01.03.2027", "14.03.2027");
        AddRow(sheet, 5, "ПМ.01", "Учебная практика", "Практика B", "31.02.2027", null);
        AddRow(sheet, 6, "ПМ.01", "Учебная практика", "Практика C", new DateTime(2027, 4, 1), "01.03.2027");
        AddRow(sheet, 7, "ПМ.01", "Учебная практика", "Практика D", new DateTime(2026, 9, 1), new DateTime(2026, 9, 14));

        using var stream = new MemoryStream();
        source.SaveAs(stream);
        stream.Position = 0;

        var preview = _service.Preview(stream, Modules, PracticeTypes);

        preview.Rows.First(r => r.RowNumber == 3).Errors.Should().Contain(e => e.Contains("Дублируется строка 4"));
        preview.Rows.First(r => r.RowNumber == 4).Errors.Should().Contain(e => e.Contains("Дублируется строка 3"));
        preview.Rows.First(r => r.RowNumber == 5).Errors.Should().Contain(e => e.Contains("Некорректная дата"));
        preview.Rows.First(r => r.RowNumber == 5).PlannedStart.Should().BeNull();
        preview.Rows.First(r => r.RowNumber == 6).Errors.Should().Contain("Дата начала позже даты окончания");
        preview.Rows.First(r => r.RowNumber == 7).Warnings.Should().Contain("Дата начала вне учебного года 2026/2027");
        preview.Warnings.Should().Be(1);
    }

    [Fact]
    public void Preview_RejectsWorkbookWithoutPracticeSheet()
    {
        using var source = new XLWorkbook();
        source.AddWorksheet("Другое");
        using var stream = new MemoryStream();
        source.SaveAs(stream);
        stream.Position = 0;

        var act = () => _service.Preview(stream, Modules, PracticeTypes);

        act.Should().Throw<ServiceException>().Where(e => e.StatusCode == 422);
    }

    [Fact]
    public void Export_WritesHeadersTypedValuesAutofilterAndFooter()
    {
        IReadOnlyList<string> headers = ["Название", "Дата", "Часы", "Сумма"];
        IReadOnlyList<IReadOnlyList<object?>> rows =
        [
            ["Практика А", new DateOnly(2027, 3, 1), 144, 12.5m]
        ];

        var bytes = _service.Export(headers, rows, "Отчёт по практикам", "Итого");

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        var sheet = workbook.Worksheet(1);
        sheet.Name.Should().Be("Отчёт по практикам");
        sheet.Cell(1, 1).GetString().Should().Be("Название");
        sheet.Cell(1, 1).Style.Font.Bold.Should().BeTrue();
        sheet.AutoFilter.IsEnabled.Should().BeTrue();
        sheet.AutoFilter.Range.RangeAddress.FirstAddress.RowNumber.Should().Be(1);
        sheet.AutoFilter.Range.RangeAddress.LastAddress.RowNumber.Should().Be(2);
        sheet.Cell(2, 1).GetString().Should().Be("Практика А");
        sheet.Cell(2, 2).DataType.Should().Be(XLDataType.DateTime);
        sheet.Cell(2, 2).Style.DateFormat.Format.Should().Be("dd.MM.yyyy");
        sheet.Cell(2, 2).GetDateTime().Date.Should().Be(new DateTime(2027, 3, 1));
        sheet.Cell(2, 3).GetValue<int>().Should().Be(144);
        sheet.Cell(2, 4).GetValue<decimal>().Should().Be(12.5m);
        sheet.Cell(4, 1).GetString().Should().Be("Итого");
    }

    private static void AddRow(IXLWorksheet sheet, int row, string module, string type, string name,
        object? start, object? end)
    {
        sheet.Cell(row, 1).Value = row - 2;
        sheet.Cell(row, 2).Value = module;
        sheet.Cell(row, 3).Value = type;
        sheet.Cell(row, 4).Value = name;
        sheet.Cell(row, 5).Value = 6;
        sheet.Cell(row, 6).Value = 3;
        sheet.Cell(row, 7).Value = 144;
        SetCell(sheet.Cell(row, 8), start);
        SetCell(sheet.Cell(row, 9), end);
    }

    private static void SetCell(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null: break;
            case DateTime date: cell.Value = date; break;
            case string text: cell.Value = text; break;
            default: cell.Value = value.ToString() ?? string.Empty; break;
        }
    }
}
