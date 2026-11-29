using System.Globalization;
using Trubadix.Core.Colours;
using Trubadix.Core.Projects;
using Trubadix.Core.Scheduling;

namespace Trubadix.Core.Export;

public static class ScheduleSheets
{
    private static readonly IReadOnlyList<int> Widths = [14, 7, 26, 20, 12, 8, 8, 28];

    public static Sheet ForDay(Project project, DateOnly date, ExportLabels labels, CultureInfo culture, IReadOnlyCollection<string>? unscheduledPieceIds = null)
    {
        var day = project.FindDay(date) ?? DaySchedule.Empty(date);
        var sessions = project.FrameFor(date).Sessions();
        var flagged = ScheduleApplier.FlaggedActivities(project, date).ToHashSet();
        var instrumentOrder = project.Instruments.Select((i, n) => (i.Id, n)).ToDictionary(x => x.Id, x => x.n, StringComparer.Ordinal);
        var instruments = project.Instruments.ToDictionary(i => i.Id, StringComparer.Ordinal);
        var numberColor = project.NumberColors.ToDictionary(c => c.Number, c => c.Color);
        var playerName = project.Players.ToDictionary(p => p.Id, p => p.Name, StringComparer.Ordinal);

        var rows = new List<IReadOnlyList<SheetCell>>
        {
            Row(SheetCell.Of(project.Name + " — " + date.ToString("D", culture), bold: true)),
            Row(),
            Row(
                SheetCell.Of(labels.Time, bold: true),
                SheetCell.Of(labels.Room, bold: true),
                SheetCell.Of(labels.Piece, bold: true),
                SheetCell.Of(labels.Player, bold: true),
                SheetCell.Of(labels.Instrument, bold: true),
                SheetCell.Of(labels.Section, bold: true),
                SheetCell.Of(labels.Position, bold: true),
                SheetCell.Of(labels.Activity, bold: true)),
        };

        for (var s = 0; s < sessions.Count; s++)
        {
            var slot = sessions[s];
            var time = slot.Start.ToString("t", culture) + "–" + slot.End.ToString("t", culture);
            var first = true;
            SheetCell Lead()
            {
                var cell = first ? SheetCell.Of($"{labels.Session} {s + 1}  {time}", bold: true) : SheetCell.Empty;
                first = false;
                return cell;
            }

            var placements = day.Placements.Where(p => p.Session == s).OrderBy(p => p.Room).ToList();
            foreach (var placement in placements)
            {
                var piece = project.FindPiece(placement.PieceId);
                var seated = project.Assignments
                    .Where(a => a.PieceId == placement.PieceId && playerName.ContainsKey(a.PlayerId))
                    .OrderBy(a => a.InstrumentId is { } i && instrumentOrder.TryGetValue(i, out var n) ? n : int.MaxValue)
                    .ThenBy(a => a.Section ?? int.MaxValue)
                    .ThenBy(a => a.Position ?? int.MaxValue)
                    .ThenBy(a => playerName[a.PlayerId], StringComparer.Create(culture, ignoreCase: true))
                    .ToList();
                var pieceCell = SheetCell.Of(piece?.Name ?? placement.PieceId, piece?.Color);
                var roomCell = SheetCell.Of(placement.Room + 1);
                if (seated.Count == 0)
                {
                    rows.Add(Row(Lead(), roomCell, pieceCell));
                    continue;
                }

                for (var k = 0; k < seated.Count; k++)
                {
                    var a = seated[k];
                    var instrument = a.InstrumentId is { } id && instruments.TryGetValue(id, out var found) ? found : null;
                    rows.Add(Row(
                        Lead(),
                        k == 0 ? roomCell : SheetCell.Empty,
                        k == 0 ? pieceCell : SheetCell.Empty,
                        SheetCell.Of(playerName[a.PlayerId]),
                        SheetCell.Of(instrument?.Code, instrument?.Color),
                        SheetCell.Of(a.Section, a.Section is { } sec ? numberColor.GetValueOrDefault(sec) : null),
                        SheetCell.Of(a.Position, a.Position is { } pos ? numberColor.GetValueOrDefault(pos) : null)));
                }
            }

            if (placements.Count == 0)
            {
                rows.Add(Row(Lead(), SheetCell.Empty, SheetCell.Of("— " + labels.NoRehearsal + " —")));
            }

            var busy = placements.SelectMany(p => project.PlayersOf(p.PieceId)).ToHashSet(StringComparer.Ordinal);
            var activities = day.Activities.Where(a => a.Session == s && !flagged.Contains(a)).ToDictionary(a => a.PlayerId, a => a.Text, StringComparer.Ordinal);
            var free = project.Players
                .Where(p => !busy.Contains(p.Id))
                .OrderBy(p => p.Name, StringComparer.Create(culture, ignoreCase: true))
                .ToList();
            for (var k = 0; k < free.Count; k++)
            {
                rows.Add(Row(
                    Lead(),
                    SheetCell.Empty,
                    k == 0 ? SheetCell.Of(labels.FreePlayers) : SheetCell.Empty,
                    SheetCell.Of(free[k].Name),
                    SheetCell.Empty,
                    SheetCell.Empty,
                    SheetCell.Empty,
                    SheetCell.Of(activities.GetValueOrDefault(free[k].Id))));
            }

            rows.Add([]);
        }

        if (unscheduledPieceIds is { Count: > 0 })
        {
            var names = unscheduledPieceIds.Select(id => project.FindPiece(id)?.Name ?? id);
            rows.Add(Row(SheetCell.Of(labels.Unscheduled, bold: true), SheetCell.Empty, SheetCell.Of(string.Join(", ", names))));
        }

        return new Sheet(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), [.. rows.Select(WithInk)], Widths);
    }

    public static IReadOnlyList<Sheet> ForCourse(Project project, ExportLabels labels, CultureInfo culture) =>
        [.. project.Days.Where(d => d.Placements.Count > 0).OrderBy(d => d.Date).Select(d => ForDay(project, d.Date, labels, culture))];

    private static List<SheetCell> Row(params SheetCell[] cells) => [.. cells];

    private static List<SheetCell> WithInk(IReadOnlyList<SheetCell> row) =>
        [.. row.Select(c => c.Fill is { } fill && Oklab.IsHex(fill) ? c with { Ink = Contrast.InkFor(fill) } : c with { Fill = null })];
}
