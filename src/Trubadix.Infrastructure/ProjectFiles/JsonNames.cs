using Trubadix.Core.Planning;

namespace Trubadix.Infrastructure.ProjectFiles;

internal static class JsonNames
{
    public static string Of(PlanningGoal goal) => goal switch
    {
        PlanningGoal.FewestWaitingGaps => "fewestWaitingGaps",
        PlanningGoal.FewestIdleSessions => "fewestIdleSessions",
        PlanningGoal.FewestSessionsUsed => "fewestSessionsUsed",
        PlanningGoal.MinimalChangesFromPrior => "minimalChangesFromPrior",
        PlanningGoal.PreferBackToBackRepeats => "preferBackToBackRepeats",
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal, null),
    };

    public static string Of(CourseGoal goal) => goal switch
    {
        CourseGoal.SpreadEvenly => "spreadEvenly",
        CourseGoal.DenserBeforeConcert => "denserBeforeConcert",
        CourseGoal.EvenPlayerLoad => "evenPlayerLoad",
        CourseGoal.MinimalChangesFromPrior => "minimalChangesFromPrior",
        _ => throw new ArgumentOutOfRangeException(nameof(goal), goal, null),
    };

    public static PlanningGoal? PlanningGoalFrom(string? name) =>
        Enum.GetValues<PlanningGoal>().Select(g => (PlanningGoal?)g).FirstOrDefault(g => Of(g!.Value) == name);

    public static CourseGoal? CourseGoalFrom(string? name) =>
        Enum.GetValues<CourseGoal>().Select(g => (CourseGoal?)g).FirstOrDefault(g => Of(g!.Value) == name);
}
