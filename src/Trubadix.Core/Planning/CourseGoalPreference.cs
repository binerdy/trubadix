namespace Trubadix.Core.Planning;

public sealed record CourseGoalPreference(CourseGoal Goal, bool Enabled)
{
    public static IReadOnlyList<CourseGoalPreference> Defaults { get; } =
    [
        new(CourseGoal.SpreadEvenly, true),
        new(CourseGoal.EvenPlayerLoad, true),
        new(CourseGoal.DenserBeforeConcert, false),
        new(CourseGoal.MinimalChangesFromPrior, true),
    ];
}
