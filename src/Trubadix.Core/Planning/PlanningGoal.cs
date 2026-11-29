namespace Trubadix.Core.Planning;

public enum PlanningGoal
{
    FewestWaitingGaps,
    FewestIdleSessions,
    FewestSessionsUsed,
    MinimalChangesFromPrior,
    PreferBackToBackRepeats,
}
