namespace Trubadix.Core.Planning;

public sealed record DayPlan(
    IReadOnlyList<PlacedUnit> Placements,
    IReadOnlyList<PieceIndex> Unplaced,
    ScheduleCost Cost,
    int WaitingGaps,
    int SessionsUsed,
    int ChangedAssignments,
    IReadOnlyList<Addition> Additions)
{
    public bool Complete => this.Unplaced.Count == 0;
}
