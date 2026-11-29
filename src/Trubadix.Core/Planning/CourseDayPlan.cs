namespace Trubadix.Core.Planning;

public sealed record CourseDayPlan(DateOnly Date, DayPlan Plan, IReadOnlyList<PinnedSlot> ReleasedPins);
