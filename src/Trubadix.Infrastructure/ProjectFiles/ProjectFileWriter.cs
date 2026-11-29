using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Trubadix.Core.Projects;

namespace Trubadix.Infrastructure.ProjectFiles;

public static class ProjectFileWriter
{
    public const int FormatVersion = 2;

    private static readonly JsonWriterOptions Options = new()
    {
        Indented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NewLine = "\n",
    };

    public static string Write(Project project)
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, Options))
        {
            json.WriteStartObject();
            json.WriteNumber("formatVersion", FormatVersion);
            json.WriteString("name", project.Name);
            WriteCalendar(json, project.Calendar);
            json.WritePropertyName("dayTemplate");
            WriteFrame(json, project.DayTemplate);
            WriteArray(json, "goals", project.Goals, (w, g) => WriteGoal(w, JsonNames.Of(g.Goal), g.Enabled));
            WriteArray(json, "courseGoals", project.CourseGoals, (w, g) => WriteGoal(w, JsonNames.Of(g.Goal), g.Enabled));
            WriteArray(json, "numberColors", project.NumberColors.OrderBy(c => c.Number), WriteNumberColor);
            WriteArray(json, "players", project.Players.OrderBy(p => p.Id, StringComparer.Ordinal), WritePlayer);
            WriteArray(json, "pieces", project.Pieces.OrderBy(p => p.Id, StringComparer.Ordinal), WritePiece);
            WriteArray(json, "instruments", project.Instruments, WriteInstrument);
            WriteArray(
                json,
                "assignments",
                project.Assignments.OrderBy(a => a.PieceId, StringComparer.Ordinal).ThenBy(a => a.PlayerId, StringComparer.Ordinal),
                WriteAssignment);
            WriteArray(json, "changes", OrderChanges(project.Changes), WriteChange);
            WriteArray(json, "days", project.Days.OrderBy(d => d.Date), WriteDay);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    internal static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static IEnumerable<DayChange> OrderChanges(IEnumerable<DayChange> changes) =>
        changes
            .OrderBy(c => c.Date)
            .ThenBy(c => c is PlayerAbsence ? 0 : 1)
            .ThenBy(c => c is PlayerAbsence a ? a.PlayerId : ((PieceCancellation)c).PieceId, StringComparer.Ordinal);

    private static void WriteArray<T>(Utf8JsonWriter json, string name, IEnumerable<T> items, Action<Utf8JsonWriter, T> write)
    {
        json.WriteStartArray(name);
        foreach (var item in items)
        {
            write(json, item);
        }

        json.WriteEndArray();
    }

    private static void WriteCalendar(Utf8JsonWriter json, ProjectCalendar calendar)
    {
        json.WriteStartObject("calendar");
        WriteOptionalString(json, "start", calendar.Start is { } s ? Date(s) : null);
        WriteOptionalString(json, "end", calendar.End is { } e ? Date(e) : null);
        WriteArray(json, "weekdays", calendar.Weekdays.OrderBy(d => ((int)d + 6) % 7), (w, d) => w.WriteStringValue(d.ToString()[..3]));
        WriteArray(json, "excludedDates", calendar.ExcludedDates.Order(), (w, d) => w.WriteStringValue(Date(d)));
        json.WriteEndObject();
    }

    private static void WriteFrame(Utf8JsonWriter json, DayFrame frame)
    {
        json.WriteStartObject();
        json.WriteNumber("rooms", frame.Rooms);
        json.WriteString("start", Time(frame.Start));
        json.WriteNumber("morningSessions", frame.MorningSessions);
        json.WriteNumber("morningMinutes", frame.MorningMinutes);
        json.WriteNumber("lunchMinutes", frame.LunchMinutes);
        json.WriteNumber("afternoonSessions", frame.AfternoonSessions);
        json.WriteNumber("afternoonMinutes", frame.AfternoonMinutes);
        json.WriteEndObject();
    }

    private static void WriteOverride(Utf8JsonWriter json, DayFrameOverride? frame)
    {
        if (frame is null)
        {
            json.WriteNull("override");
            return;
        }

        json.WriteStartObject("override");
        WriteOptionalNumber(json, "rooms", frame.Rooms);
        WriteOptionalString(json, "start", frame.Start is { } s ? Time(s) : null);
        WriteOptionalNumber(json, "morningSessions", frame.MorningSessions);
        WriteOptionalNumber(json, "morningMinutes", frame.MorningMinutes);
        WriteOptionalNumber(json, "lunchMinutes", frame.LunchMinutes);
        WriteOptionalNumber(json, "afternoonSessions", frame.AfternoonSessions);
        WriteOptionalNumber(json, "afternoonMinutes", frame.AfternoonMinutes);
        json.WriteEndObject();
    }

    private static void WriteGoal(Utf8JsonWriter json, string goal, bool enabled)
    {
        json.WriteStartObject();
        json.WriteString("goal", goal);
        json.WriteBoolean("on", enabled);
        json.WriteEndObject();
    }

    private static void WriteNumberColor(Utf8JsonWriter json, NumberColor color)
    {
        json.WriteStartObject();
        json.WriteNumber("number", color.Number);
        json.WriteString("color", color.Color);
        json.WriteEndObject();
    }

    private static void WritePlayer(Utf8JsonWriter json, Player player)
    {
        json.WriteStartObject();
        json.WriteString("id", player.Id);
        json.WriteString("name", player.Name);
        json.WriteEndObject();
    }

    private static void WritePiece(Utf8JsonWriter json, Piece piece)
    {
        json.WriteStartObject();
        json.WriteString("id", piece.Id);
        json.WriteString("name", piece.Name);
        json.WriteString("color", piece.Color);
        json.WriteNumber("totalSessions", piece.TotalSessions);
        json.WriteNumber("maxPerDay", piece.MaxPerDay);
        WriteOptionalString(json, "concertDate", piece.ConcertDate is { } c ? Date(c) : null);
        json.WriteEndObject();
    }

    private static void WriteInstrument(Utf8JsonWriter json, Instrument instrument)
    {
        json.WriteStartObject();
        json.WriteString("id", instrument.Id);
        json.WriteString("code", instrument.Code);
        json.WriteString("label", instrument.Label);
        WriteOptionalString(json, "color", instrument.Color);
        json.WriteEndObject();
    }

    private static void WriteAssignment(Utf8JsonWriter json, Assignment assignment)
    {
        json.WriteStartObject();
        json.WriteString("playerId", assignment.PlayerId);
        json.WriteString("pieceId", assignment.PieceId);
        WriteOptionalString(json, "instrumentId", assignment.InstrumentId);
        WriteOptionalNumber(json, "section", assignment.Section);
        WriteOptionalNumber(json, "position", assignment.Position);
        json.WriteEndObject();
    }

    private static void WriteChange(Utf8JsonWriter json, DayChange change)
    {
        json.WriteStartObject();
        switch (change)
        {
            case PlayerAbsence absence:
                json.WriteString("kind", "playerAbsence");
                json.WriteString("date", Date(absence.Date));
                json.WriteString("playerId", absence.PlayerId);
                WriteArray(json, "windows", absence.Windows.OrderBy(w => w.From), WriteWindow);
                WriteOptionalString(json, "note", absence.Note);
                break;
            case PieceCancellation cancellation:
                json.WriteString("kind", "pieceCancelled");
                json.WriteString("date", Date(cancellation.Date));
                json.WriteString("pieceId", cancellation.PieceId);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(change), change.GetType().Name, "Unknown change kind.");
        }

        json.WriteEndObject();
    }

    private static void WriteWindow(Utf8JsonWriter json, TimeWindow window)
    {
        json.WriteStartObject();
        json.WriteString("from", Time(window.From));
        json.WriteString("to", Time(window.To));
        json.WriteEndObject();
    }

    private static void WriteDay(Utf8JsonWriter json, DaySchedule day)
    {
        json.WriteStartObject();
        json.WriteString("date", Date(day.Date));
        WriteOverride(json, day.Override);
        json.WriteBoolean("locked", day.Locked);
        WriteArray(json, "pinnedPieces", day.PinnedPieceIds.Order(StringComparer.Ordinal), (w, id) => w.WriteStringValue(id));
        WriteArray(
            json,
            "pins",
            day.Pins.OrderBy(p => p.Session).ThenBy(p => p.Room ?? -1).ThenBy(p => p.PieceId, StringComparer.Ordinal),
            (w, pin) =>
            {
                w.WriteStartObject();
                w.WriteString("pieceId", pin.PieceId);
                w.WriteNumber("session", pin.Session + 1);
                WriteOptionalNumber(w, "room", pin.Room + 1);
                w.WriteEndObject();
            });
        WriteArray(
            json,
            "placements",
            day.Placements.OrderBy(p => p.Session).ThenBy(p => p.Room),
            (w, placement) =>
            {
                w.WriteStartObject();
                w.WriteNumber("session", placement.Session + 1);
                w.WriteNumber("room", placement.Room + 1);
                w.WriteString("pieceId", placement.PieceId);
                w.WriteEndObject();
            });
        WriteArray(
            json,
            "activities",
            day.Activities.OrderBy(a => a.Session).ThenBy(a => a.PlayerId, StringComparer.Ordinal),
            (w, activity) =>
            {
                w.WriteStartObject();
                w.WriteNumber("session", activity.Session + 1);
                w.WriteString("playerId", activity.PlayerId);
                w.WriteString("text", activity.Text);
                w.WriteEndObject();
            });
        json.WriteEndObject();
    }

    private static void WriteOptionalString(Utf8JsonWriter json, string name, string? value)
    {
        if (value is null)
        {
            json.WriteNull(name);
        }
        else
        {
            json.WriteString(name, value);
        }
    }

    private static void WriteOptionalNumber(Utf8JsonWriter json, string name, int? value)
    {
        if (value is { } number)
        {
            json.WriteNumber(name, number);
        }
        else
        {
            json.WriteNull(name);
        }
    }
}
