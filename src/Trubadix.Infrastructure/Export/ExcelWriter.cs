using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using ScheduleSheet = Trubadix.Core.Export.Sheet;
using SheetCell = Trubadix.Core.Export.SheetCell;

namespace Trubadix.Infrastructure.Export;

public static class ExcelWriter
{
    private const int MaxSheetName = 31;

    public static void Write(Stream stream, IReadOnlyList<ScheduleSheet> sheets)
    {
        using var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook);
        var workbookPart = document.AddWorkbookPart();
        workbookPart.Workbook = new Workbook();
        var styles = new StyleTable();
        var sheetList = workbookPart.Workbook.AppendChild(new Sheets());
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        uint sheetId = 1;
        foreach (var sheet in sheets.DefaultIfEmpty(new ScheduleSheet("Schedule", [], [])))
        {
            var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
            worksheetPart.Worksheet = BuildWorksheet(sheet, styles);
            sheetList.Append(new Sheet
            {
                Id = workbookPart.GetIdOfPart(worksheetPart),
                SheetId = sheetId++,
                Name = UniqueName(sheet.Name, names),
            });
        }

        var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
        stylesPart.Stylesheet = styles.Build();
    }

    public static void Write(string path, IReadOnlyList<ScheduleSheet> sheets)
    {
        using var stream = File.Create(path);
        Write(stream, sheets);
    }

    private static Worksheet BuildWorksheet(ScheduleSheet sheet, StyleTable styles)
    {
        var worksheet = new Worksheet();
        if (sheet.ColumnWidths.Count > 0)
        {
            var columns = new Columns();
            for (var c = 0; c < sheet.ColumnWidths.Count; c++)
            {
                columns.Append(new Column { Min = (uint)c + 1, Max = (uint)c + 1, Width = sheet.ColumnWidths[c], CustomWidth = true });
            }

            worksheet.Append(columns);
        }

        var data = new SheetData();
        for (var r = 0; r < sheet.Rows.Count; r++)
        {
            var row = new Row { RowIndex = (uint)r + 1 };
            for (var c = 0; c < sheet.Rows[r].Count; c++)
            {
                var cell = sheet.Rows[r][c];
                if (cell.Text is null && cell.Number is null && cell.Fill is null)
                {
                    continue;
                }

                row.Append(BuildCell(cell, ColumnName(c) + (r + 1).ToString(CultureInfo.InvariantCulture), styles));
            }

            data.Append(row);
        }

        worksheet.Append(data);
        return worksheet;
    }

    private static Cell BuildCell(SheetCell cell, string reference, StyleTable styles)
    {
        var result = new Cell { CellReference = reference, StyleIndex = styles.IndexOf(cell.Fill, cell.Ink, cell.Bold) };
        if (cell.Number is { } number)
        {
            result.DataType = CellValues.Number;
            result.CellValue = new CellValue(number);
        }
        else
        {
            result.DataType = CellValues.InlineString;
            result.InlineString = new InlineString(new Text(cell.Text ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve });
        }

        return result;
    }

    private static string ColumnName(int index)
    {
        var name = new System.Text.StringBuilder();
        for (var n = index + 1; n > 0; n = (n - 1) / 26)
        {
            name.Insert(0, (char)('A' + ((n - 1) % 26)));
        }

        return name.ToString();
    }

    private static string UniqueName(string name, HashSet<string> taken)
    {
        var clean = new string([.. name.Select(c => "[]:*?/\\".Contains(c, StringComparison.Ordinal) ? '_' : c)]).Trim('\'');
        if (clean.Length == 0)
        {
            clean = "Sheet";
        }

        clean = clean.Length > MaxSheetName ? clean[..MaxSheetName] : clean;
        var candidate = clean;
        var i = 1;
        while (!taken.Add(candidate))
        {
            i++;
            var suffix = " (" + i.ToString(CultureInfo.InvariantCulture) + ")";
            candidate = clean[..Math.Min(clean.Length, MaxSheetName - suffix.Length)] + suffix;
        }

        return candidate;
    }
}
