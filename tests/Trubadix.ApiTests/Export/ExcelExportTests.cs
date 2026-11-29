using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Trubadix.Core.Export;
using Trubadix.Core.Projects;
using Trubadix.Infrastructure.Export;

namespace Trubadix.ApiTests.Export;

public sealed class ExcelExportTests
{
    private static readonly DateOnly Day = new(2027, 7, 5);

    [Fact]
    public void ADayExportsRoomsSeatsFreePlayersAndColours()
    {
        var (project, mozart, anna, ben, clara) = Project();

        var cells = Export(project);

        var us = CultureInfo.GetCultureInfo("en-US");
        Assert.Equal("Summer — " + Day.ToString("D", us), cells["A1"].Text);
        Assert.Equal($"Session 1  {new TimeOnly(9, 0).ToString("t", us)}–{new TimeOnly(9, 50).ToString("t", us)}", cells["A4"].Text);
        Assert.Equal("Mozart", cells["C4"].Text);
        Assert.Equal(mozart.Color.TrimStart('#').ToUpperInvariant(), cells["C4"].Fill);
        Assert.Equal(["Ben", "Anna"], [cells["D4"].Text, cells["D5"].Text]);
        Assert.Equal("FCD5D5", cells["F4"].Fill);
        Assert.Equal("Free players", cells["C6"].Text);
        Assert.Equal(clara, cells["D6"].Text);
        Assert.Equal("coaching", cells["H6"].Text);
        Assert.DoesNotContain(cells.Values, c => c.Text == "self study");
        Assert.NotNull(anna);
        Assert.NotNull(ben);
    }

    [Fact]
    public void SheetNamesAreUniqueAndShortEnough()
    {
        var sheets = new[]
        {
            new Trubadix.Core.Export.Sheet("a very long sheet name that excel would refuse", [], []),
            new Trubadix.Core.Export.Sheet("a very long sheet name that excel would refuse", [], []),
            new Trubadix.Core.Export.Sheet("bad:/name", [], []),
        };
        using var stream = new MemoryStream();

        ExcelWriter.Write(stream, sheets);

        stream.Position = 0;
        using var document = SpreadsheetDocument.Open(stream, false);
        var names = document.WorkbookPart!.Workbook!.Sheets!.Elements<DocumentFormat.OpenXml.Spreadsheet.Sheet>().Select(s => s.Name!.Value!).ToList();
        Assert.Equal(3, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(names, n => Assert.True(n.Length <= 31));
        Assert.Equal("bad__name", names[2]);
    }

    private static (Project Project, Piece Mozart, string Anna, string Ben, string Clara) Project()
    {
        var ids = new Samples.Ids();
        var project = Trubadix.Core.Projects.Project.Create("Summer") with { NumberColors = [new NumberColor(1, "#fcd5d5")] };
        project = ProjectEditing.AddPlayers(project, ["Anna", "Ben", "Clara"], ids.Next);
        project = ProjectEditing.AddPieces(project, ["Mozart"], ids.Next);
        var (anna, ben, clara) = (project.Players[0].Id, project.Players[1].Id, project.Players[2].Id);
        var mozart = project.Pieces[0];
        project = ProjectEditing.Assign(project, anna, mozart.Id);
        project = ProjectEditing.Assign(project, ben, mozart.Id);
        project = ProjectEditing.SetSeat(project, anna, mozart.Id, "vla", 1, 1).Project;
        project = ProjectEditing.SetSeat(project, ben, mozart.Id, "vl", 1, 1).Project;
        project = project with
        {
            Days =
            [
                DaySchedule.Empty(Day) with
                {
                    Placements = [new Placement(0, 0, mozart.Id)],
                    Activities = [new Activity(0, anna, "self study"), new Activity(0, clara, "coaching")],
                },
            ],
        };
        return (project, mozart, anna, ben, "Clara");
    }

    private static Dictionary<string, (string? Text, string? Fill)> Export(Project project)
    {
        var sheet = ScheduleSheets.ForDay(project, Day, ExportLabels.English, CultureInfo.GetCultureInfo("en-US"));
        using var stream = new MemoryStream();
        ExcelWriter.Write(stream, [sheet]);
        stream.Position = 0;
        using var document = SpreadsheetDocument.Open(stream, false);
        var workbook = document.WorkbookPart!;
        var formats = workbook.WorkbookStylesPart!.Stylesheet!.CellFormats!.Elements<CellFormat>().ToList();
        var fills = workbook.WorkbookStylesPart.Stylesheet.Fills!.Elements<Fill>().ToList();
        var worksheet = workbook.WorksheetParts.Single().Worksheet!;
        return worksheet.Descendants<Cell>().ToDictionary(
            c => c.CellReference!.Value!,
            c =>
            {
                var text = c.InlineString?.InnerText ?? c.CellValue?.Text;
                var format = formats[(int)(c.StyleIndex?.Value ?? 0)];
                var fill = format.ApplyFill?.Value == true
                    ? fills[(int)format.FillId!.Value].PatternFill!.ForegroundColor!.Rgb!.Value![2..]
                    : null;
                return (text, fill);
            });
    }
}
