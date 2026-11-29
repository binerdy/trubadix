namespace Trubadix.Core.Planning;

public sealed record GoalPreference(PlanningGoal Goal, bool Enabled)
{
    public static IReadOnlyList<GoalPreference> Defaults { get; } =
    [
        new(PlanningGoal.FewestWaitingGaps, true),
        new(PlanningGoal.FewestSessionsUsed, true),
        new(PlanningGoal.FewestIdleSessions, false),
        new(PlanningGoal.PreferBackToBackRepeats, false),
        new(PlanningGoal.MinimalChangesFromPrior, false),
    ];
}
