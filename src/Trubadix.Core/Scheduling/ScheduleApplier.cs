using Trubadix.Core.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.Core.Scheduling;

public static class ScheduleApplier
{
    public static Project ApplyDay(Project project, DateOnly date, DayPlan plan, IReadOnlyList<string> pieceIds)
    {
        var placements = plan.Placements
            .Select(p => new Placement(p.Session.Value, p.Room.Value, pieceIds[p.Piece.Value]))
            .ToList();
        return SetPlacements(project, date, placements);
    }

    public static Project ApplyCourse(Project project, CoursePlanningResult result, IReadOnlyList<string> pieceIds) =>
        result.Days.Aggregate(project, (current, day) => ApplyDay(current, day.Date, day.Plan, pieceIds));

    public static Project AcceptProposal(Project project, OwedProposal proposal)
    {
        var day = project.FindDay(proposal.Date) ?? DaySchedule.Empty(proposal.Date);
        return SetPlacements(project, proposal.Date, [.. day.Placements, new Placement(proposal.Session, proposal.Room, proposal.PieceId)]);
    }

    public static IReadOnlyList<Activity> FlaggedActivities(Project project, DateOnly date)
    {
        var day = project.FindDay(date);
        if (day is null)
        {
            return [];
        }

        var busy = day.Placements
            .SelectMany(p => project.PlayersOf(p.PieceId).Select(player => (p.Session, Player: player)))
            .ToHashSet();
        return [.. day.Activities.Where(a => busy.Contains((a.Session, a.PlayerId)))];
    }

    private static Project SetPlacements(Project project, DateOnly date, List<Placement> placements)
    {
        var existing = project.FindDay(date);
        var updated = (existing ?? DaySchedule.Empty(date)) with { Placements = placements };
        var days = existing is null
            ? [.. project.Days, updated]
            : project.Days.Select(d => d.Date == date ? updated : d).ToList();
        return project with { Days = days };
    }
}
