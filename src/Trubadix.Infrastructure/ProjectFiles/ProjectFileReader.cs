using System.Globalization;
using System.Text.Json;
using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using static Trubadix.Infrastructure.ProjectFiles.JsonRead;

namespace Trubadix.Infrastructure.ProjectFiles;

public static class ProjectFileReader
{
    private static readonly JsonDocumentOptions DocumentOptions = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

    public static LoadResult Read(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, DocumentOptions);
        }
        catch (JsonException ex)
        {
            throw new ProjectFileException("The file is not valid JSON.", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new ProjectFileException("The file does not contain a project.");
            }

            var version = OptInt(root, "formatVersion") ?? 1;
            return version switch
            {
                1 => Finish(PrototypeImporter.Import(root), imported: true),
                ProjectFileWriter.FormatVersion => Finish(ReadVersion2(root), imported: false),
                _ => throw new ProjectFileException(
                    string.Create(CultureInfo.InvariantCulture, $"The file was saved by a newer Trubadix (format {version}).")),
            };
        }
    }

    private static LoadResult Finish(Project project, bool imported)
    {
        var (clean, issues) = ProjectFileValidator.Clean(project);
        return new LoadResult(clean, issues, imported);
    }

    private static Project ReadVersion2(JsonElement root)
    {
        var name = OptStr(root, "name") ?? throw new ProjectFileException("The project has no name.");
        return new Project(
            name,
            ReadCalendar(Obj(root, "calendar")),
            ReadFrame(Obj(root, "dayTemplate")),
            ReadGoals(root),
            ReadCourseGoals(root),
            [.. Arr(root, "numberColors").Select(ReadNumberColor).OfType<NumberColor>()],
            [.. Arr(root, "players").Select(p => new Player(Str(p, "id"), OptStr(p, "name") ?? string.Empty))],
            [.. Arr(root, "pieces").Select(ReadPiece)],
            [.. Arr(root, "instruments").Select(ReadInstrument)],
            [.. Arr(root, "assignments").Select(ReadAssignment)],
            [.. Arr(root, "changes").Select(ReadChange).OfType<DayChange>()],
            [.. Arr(root, "days").Select(ReadDay).OfType<DaySchedule>()]);
    }

    private static ProjectCalendar ReadCalendar(JsonElement? calendar)
    {
        if (calendar is not { } c)
        {
            return ProjectCalendar.Empty;
        }

        var weekdays = Arr(c, "weekdays")
            .Where(e => e.ValueKind == JsonValueKind.String)
            .Select(e => ParseWeekday(e.GetString()))
            .OfType<DayOfWeek>()
            .Distinct()
            .ToList();
        var excluded = Arr(c, "excludedDates")
            .Where(e => e.ValueKind == JsonValueKind.String)
            .Select(e => DateOnly.TryParseExact(e.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateOnly?)null)
            .OfType<DateOnly>()
            .ToList();
        return new ProjectCalendar(OptDate(c, "start"), OptDate(c, "end"), weekdays, excluded);
    }

    private static DayOfWeek? ParseWeekday(string? text) =>
        Enum.GetValues<DayOfWeek>().Select(d => (DayOfWeek?)d).FirstOrDefault(d => d!.Value.ToString()[..3] == text);

    private static DayFrame ReadFrame(JsonElement? frame)
    {
        var d = DayFrame.Default;
        if (frame is not { } f)
        {
            return d;
        }

        return new DayFrame(
            Positive(Number(f, "rooms", d.Rooms), d.Rooms),
            OptTime(f, "start") ?? d.Start,
            NonNegative(Number(f, "morningSessions", d.MorningSessions), d.MorningSessions),
            Positive(Number(f, "morningMinutes", d.MorningMinutes), d.MorningMinutes),
            NonNegative(Number(f, "lunchMinutes", d.LunchMinutes), d.LunchMinutes),
            NonNegative(Number(f, "afternoonSessions", d.AfternoonSessions), d.AfternoonSessions),
            Positive(Number(f, "afternoonMinutes", d.AfternoonMinutes), d.AfternoonMinutes));
    }

    private static DayFrameOverride? ReadOverride(JsonElement? frame) =>
        frame is { } f
            ? new DayFrameOverride(
                OptInt(f, "rooms"),
                OptTime(f, "start"),
                OptInt(f, "morningSessions"),
                OptInt(f, "morningMinutes"),
                OptInt(f, "lunchMinutes"),
                OptInt(f, "afternoonSessions"),
                OptInt(f, "afternoonMinutes"))
            : null;

    private static List<GoalPreference> ReadGoals(JsonElement root)
    {
        var read = Arr(root, "goals")
            .Select(g => JsonNames.PlanningGoalFrom(OptStr(g, "goal")) is { } goal ? new GoalPreference(goal, Bool(g, "on")) : null)
            .OfType<GoalPreference>()
            .DistinctBy(g => g.Goal)
            .ToList();
        read.AddRange(GoalPreference.Defaults.Where(d => read.All(r => r.Goal != d.Goal)).Select(d => d with { Enabled = false }));
        return read;
    }

    private static List<CourseGoalPreference> ReadCourseGoals(JsonElement root)
    {
        var read = Arr(root, "courseGoals")
            .Select(g => JsonNames.CourseGoalFrom(OptStr(g, "goal")) is { } goal ? new CourseGoalPreference(goal, Bool(g, "on")) : null)
            .OfType<CourseGoalPreference>()
            .DistinctBy(g => g.Goal)
            .ToList();
        read.AddRange(CourseGoalPreference.Defaults.Where(d => read.All(r => r.Goal != d.Goal)).Select(d => d with { Enabled = false }));
        return read;
    }

    private static NumberColor? ReadNumberColor(JsonElement element) =>
        OptInt(element, "number") is { } number && OptStr(element, "color") is { } color ? new NumberColor(number, color) : null;

    private static Piece ReadPiece(JsonElement p) => new(
        Str(p, "id"),
        OptStr(p, "name") ?? string.Empty,
        OptStr(p, "color") ?? string.Empty,
        Positive(Number(p, "totalSessions", 1), 1),
        Positive(Number(p, "maxPerDay", 1), 1),
        OptDate(p, "concertDate"));

    private static Instrument ReadInstrument(JsonElement i) =>
        new(Str(i, "id"), OptStr(i, "code") ?? string.Empty, OptStr(i, "label") ?? string.Empty, OptStr(i, "color"));

    private static Assignment ReadAssignment(JsonElement a) =>
        new(Str(a, "playerId"), Str(a, "pieceId"), OptStr(a, "instrumentId"), OptInt(a, "section"), OptInt(a, "position"));

    private static DayChange? ReadChange(JsonElement c)
    {
        if (OptDate(c, "date") is not { } date)
        {
            return null;
        }

        return OptStr(c, "kind") switch
        {
            "playerAbsence" => new PlayerAbsence(
                date,
                Str(c, "playerId"),
                [.. Arr(c, "windows").Select(w => OptTime(w, "from") is { } f && OptTime(w, "to") is { } t && f < t ? new TimeWindow(f, t) : null).OfType<TimeWindow>()],
                OptStr(c, "note")),
            "pieceCancelled" => new PieceCancellation(date, Str(c, "pieceId")),
            _ => null,
        };
    }

    private static DaySchedule? ReadDay(JsonElement d)
    {
        if (OptDate(d, "date") is not { } date)
        {
            return null;
        }

        return new DaySchedule(
            date,
            ReadOverride(Obj(d, "override")),
            Bool(d, "locked"),
            [.. Arr(d, "pinnedPieces").Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!)],
            [.. Arr(d, "pins").Select(p => new SessionPin(Str(p, "pieceId"), Number(p, "session", 1) - 1, OptInt(p, "room") - 1))],
            [.. Arr(d, "placements").Select(p => new Placement(Number(p, "session", 1) - 1, Number(p, "room", 1) - 1, Str(p, "pieceId")))],
            [.. Arr(d, "activities").Select(a => new Activity(Number(a, "session", 1) - 1, Str(a, "playerId"), OptStr(a, "text") ?? string.Empty))]);
    }

    private static int Positive(int value, int fallback) => value > 0 ? value : fallback;

    private static int NonNegative(int value, int fallback) => value >= 0 ? value : fallback;
}
