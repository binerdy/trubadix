using Trubadix.Core.Planning;

namespace Trubadix.Core.Projects;

public sealed record Project(
    string Name,
    ProjectCalendar Calendar,
    DayFrame DayTemplate,
    IReadOnlyList<GoalPreference> Goals,
    IReadOnlyList<CourseGoalPreference> CourseGoals,
    IReadOnlyList<NumberColor> NumberColors,
    IReadOnlyList<Player> Players,
    IReadOnlyList<Piece> Pieces,
    IReadOnlyList<Instrument> Instruments,
    IReadOnlyList<Assignment> Assignments,
    IReadOnlyList<DayChange> Changes,
    IReadOnlyList<DaySchedule> Days)
{
    public static Project Create(string name) => new(
        name,
        ProjectCalendar.Empty,
        DayFrame.Default,
        GoalPreference.Defaults,
        CourseGoalPreference.Defaults,
        [],
        [],
        [],
        Instrument.Defaults,
        [],
        [],
        []);

    public Piece? FindPiece(string pieceId) => this.Pieces.FirstOrDefault(p => p.Id == pieceId);

    public Player? FindPlayer(string playerId) => this.Players.FirstOrDefault(p => p.Id == playerId);

    public DaySchedule? FindDay(DateOnly date) => this.Days.FirstOrDefault(d => d.Date == date);

    public IEnumerable<string> PlayersOf(string pieceId) =>
        this.Assignments.Where(a => a.PieceId == pieceId).Select(a => a.PlayerId);

    public DayFrame FrameFor(DateOnly date) => this.FindDay(date)?.Override?.ApplyTo(this.DayTemplate) ?? this.DayTemplate;
}
