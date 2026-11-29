namespace Trubadix.Core.Projects;

public sealed record DaySchedule(
    DateOnly Date,
    DayFrameOverride? Override,
    bool Locked,
    IReadOnlyList<string> PinnedPieceIds,
    IReadOnlyList<SessionPin> Pins,
    IReadOnlyList<Placement> Placements,
    IReadOnlyList<Activity> Activities)
{
    public static DaySchedule Empty(DateOnly date) => new(date, null, false, [], [], [], []);

    public int SessionsOf(string pieceId) => this.Placements.Count(p => p.PieceId == pieceId);
}
