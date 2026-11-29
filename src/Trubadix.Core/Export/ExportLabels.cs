namespace Trubadix.Core.Export;

public sealed record ExportLabels(
    string Time,
    string Room,
    string Piece,
    string Player,
    string Instrument,
    string Section,
    string Position,
    string Activity,
    string Session,
    string FreePlayers,
    string NoRehearsal,
    string Unscheduled)
{
    public static ExportLabels English { get; } = new(
        "Time",
        "Room",
        "Piece",
        "Player",
        "Instrument",
        "Section",
        "Position",
        "Activity",
        "Session",
        "Free players",
        "No rehearsal",
        "Unscheduled pieces");
}
