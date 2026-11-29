namespace Trubadix.Core.Planning;

public sealed record DayPlanningResult(
    IReadOnlyList<DayPlan> Suggestions,
    IReadOnlyList<Bottleneck> Bottlenecks,
    IReadOnlyList<PinnedSlot> ReleasedPins);
