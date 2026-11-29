namespace Trubadix.Core.Planning;

public sealed record CoursePlanningResult(
    IReadOnlyList<CourseDayPlan> Days,
    IReadOnlyList<Shortfall> Shortfalls,
    bool Cancelled);
