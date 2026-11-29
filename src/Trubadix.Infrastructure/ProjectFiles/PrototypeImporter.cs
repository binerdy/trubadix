using System.Text.Json;
using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using static Trubadix.Infrastructure.ProjectFiles.JsonRead;

namespace Trubadix.Infrastructure.ProjectFiles;

internal static class PrototypeImporter
{
    private const string InstrumentsSetId = "instruments";

    public static Project Import(JsonElement root)
    {
        var name = OptStr(root, "name") ?? throw new ProjectFileException("Not a Rehearsal Planner project file.");
        if (!root.TryGetProperty("players", out _) || !root.TryGetProperty("pieces", out _))
        {
            throw new ProjectFileException("Not a Rehearsal Planner project file.");
        }

        var players = Arr(root, "players").Select(p => new Player(Str(p, "id"), OptStr(p, "name") ?? string.Empty)).ToList();
        var pieces = new List<Piece>();
        var assignments = new List<Assignment>();
        foreach (var p in Arr(root, "pieces"))
        {
            var pieceId = Str(p, "id");
            pieces.Add(new Piece(pieceId, OptStr(p, "name") ?? string.Empty, OptStr(p, "color") ?? string.Empty, 1, 1, null));
            var seats = Obj(p, "seats");
            foreach (var playerId in Arr(p, "playerIds").Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Distinct())
            {
                var seat = seats is { } s && s.TryGetProperty(playerId, out var value) ? value : default;
                assignments.Add(new Assignment(playerId, pieceId, OptStr(seat, "instrumentId"), OptInt(seat, "section"), OptInt(seat, "position")));
            }
        }

        return new Project(
            name,
            ProjectCalendar.Empty,
            ReadSettings(Obj(root, "settings")),
            GoalPreference.Defaults,
            CourseGoalPreference.Defaults,
            ReadNumberColors(Obj(root, "numberColors")),
            players,
            pieces,
            ReadInstruments(root),
            assignments,
            [],
            []);
    }

    private static DayFrame ReadSettings(JsonElement? settings)
    {
        var d = DayFrame.Default;
        if (settings is not { } s)
        {
            return d;
        }

        var minutes = OptInt(s, "sessionMinutes") is > 0 and var m ? m : d.MorningMinutes;
        return d with
        {
            Rooms = OptInt(s, "venues") is > 0 and var v ? v : d.Rooms,
            MorningSessions = OptInt(s, "morningSessions") is >= 0 and var ms ? ms : d.MorningSessions,
            AfternoonSessions = OptInt(s, "afternoonSessions") is >= 0 and var a ? a : d.AfternoonSessions,
            MorningMinutes = minutes,
            AfternoonMinutes = minutes,
        };
    }

    private static List<NumberColor> ReadNumberColors(JsonElement? colors)
    {
        if (colors is not { } c)
        {
            return [];
        }

        return
        [
            .. c.EnumerateObject()
                .Where(p => p.Value.ValueKind == JsonValueKind.String && p.Name.Length > 0 && p.Name.All(char.IsAsciiDigit) && int.TryParse(p.Name, out _))
                .Select(p => new NumberColor(int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture), p.Value.GetString()!))
                .OrderBy(n => n.Number),
        ];
    }

    private static List<Instrument> ReadInstruments(JsonElement root)
    {
        var set = Arr(root, "sets").FirstOrDefault(s => OptStr(s, "id") == InstrumentsSetId);
        if (set.ValueKind != JsonValueKind.Object)
        {
            return [.. Instrument.Defaults];
        }

        return
        [
            .. Arr(set, "items").Select(i =>
            {
                var label = OptStr(i, "label") ?? string.Empty;
                return new Instrument(Str(i, "id"), OptStr(i, "code") ?? string.Empty, label == "chello" ? "cello" : label, null);
            }),
        ];
    }
}
