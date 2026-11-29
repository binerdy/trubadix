namespace Trubadix.Core.Planning;

public sealed record CoursePlanningRequest(
    int PlayerCount,
    IReadOnlyList<PlanningDay> Window,
    IReadOnlyList<CoursePieceDemand> Pieces,
    IReadOnlyList<int> SessionsFixedOutsideWindow,
    IReadOnlyList<DatedAssignment> PriorSchedule,
    IReadOnlyList<CourseGoalPreference> CourseGoals,
    IReadOnlyList<GoalPreference> DayGoals,
    SolverOptions Options);
