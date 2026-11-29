using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using Trubadix.Core.Scheduling;

namespace Trubadix.ApiTests.Scheduling;

public sealed class DaySchedulingTests
{
    private static readonly DateOnly Day = CourseSample.Monday;

    [Fact]
    public void ALockedDayIsNeverRescheduled()
    {
        var project = CourseSample.Build(pieces: 4);
        project = project with { Days = [DaySchedule.Empty(Day) with { Locked = true }] };

        Assert.Throws<LockedDayException>(() => DayRequestBuilder.Build(project, Day, AllOnce(project), repair: false, SolverOptions.Quick));
    }

    [Fact]
    public void ACancellationReleasesThePiecesLocks()
    {
        var project = CourseSample.Build(pieces: 4);
        var piece = project.Pieces[0].Id;
        project = project with
        {
            Days = [DaySchedule.Empty(Day) with { PinnedPieceIds = [piece], Pins = [new SessionPin(piece, 0, 0)] }],
            Changes = [new PieceCancellation(Day, piece)],
        };

        var context = DayRequestBuilder.Build(project, Day, AllOnce(project), repair: false, SolverOptions.Quick);

        Assert.Equal([piece], context.ReleasedLocks);
        Assert.DoesNotContain(piece, context.PieceIds);
        Assert.Empty(context.Request.Pins);
    }

    [Fact]
    public void AnAbsenceDuringTheBreakDoesNotBlockTheSession()
    {
        var project = CourseSample.Build(pieces: 2);
        var anna = project.Players[0].Id;
        project = project with
        {
            Changes = [new PlayerAbsence(Day, anna, [new TimeWindow(new TimeOnly(9, 40), new TimeOnly(9, 50)), new TimeWindow(new TimeOnly(9, 55), new TimeOnly(10, 0))], "call")],
        };

        var unavailable = new ProjectIndex(project).Unavailable(Day, project.FrameFor(Day).Sessions());

        Assert.False(unavailable[0].Contains(0));
        Assert.True(unavailable[1].Contains(0));
    }

    [Fact]
    public void PiecesWithoutPlayersAreListedNotScheduled()
    {
        var project = ProjectEditing.AddPieces(CourseSample.Build(pieces: 2), ["Empty"], () => "empty");

        var context = DayRequestBuilder.Build(project, Day, AllOnce(project), repair: false, SolverOptions.Quick);

        Assert.Equal(["empty"], context.PiecesWithoutPlayers);
    }

    [Fact]
    public void RepairingADayAfterAnAbsenceKeepsMostOfIt()
    {
        var project = CourseSample.Build(pieces: 12);
        var first = DayRequestBuilder.Build(project, Day, AllOnce(project), repair: false, SolverOptions.Quick);
        var plan = DaySolver.Solve(first.Request, TestContext.Current.CancellationToken).Suggestions[0];
        project = ScheduleApplier.ApplyDay(project, Day, plan, first.PieceIds);
        var moved = project.FindDay(Day)!.Placements[0];
        var absent = project.PlayersOf(moved.PieceId).First();
        var slot = project.FrameFor(Day).Sessions()[moved.Session];
        project = project with { Changes = [new PlayerAbsence(Day, absent, [new TimeWindow(slot.Start, slot.End)], null)] };

        var repair = DayRequestBuilder.Build(project, Day, new Dictionary<string, int>(), repair: true, SolverOptions.Quick);
        var repaired = DaySolver.Solve(repair.Request, TestContext.Current.CancellationToken).Suggestions[0];

        Assert.Equal(plan.Placements.Count, repaired.Placements.Count);
        Assert.InRange(repaired.ChangedAssignments, 1, 3);
    }

    [Fact]
    public void OwedSessionsAreProposedOnLaterDaysWithinTheDailyMaximum()
    {
        var project = CourseSample.Build(pieces: 3);
        var piece = project.Pieces[0] with { TotalSessions = 3, MaxPerDay = 1 };
        var days = CourseSample.Days(project);
        project = project with
        {
            Pieces = [piece, .. project.Pieces.Skip(1).Select(p => p with { TotalSessions = 0 })],
            Days = [DaySchedule.Empty(days[1]) with { Locked = true }],
        };

        var proposals = OwedRehearsals.Propose(project, days[0]);

        Assert.Equal(3, proposals.Count);
        Assert.Equal(proposals.Count, proposals.Select(p => p.Date).Distinct().Count());
        Assert.All(proposals, p => Assert.True(p.Date > days[1]));
    }

    [Fact]
    public void ActivitiesOfPlayersWhoBecameBusyAreFlagged()
    {
        var project = CourseSample.Build(pieces: 1);
        var piece = project.Pieces[0].Id;
        var player = project.PlayersOf(piece).First();
        var free = project.Players.First(p => !project.PlayersOf(piece).Contains(p.Id)).Id;
        project = project with
        {
            Days = [DaySchedule.Empty(Day) with { Placements = [new Placement(0, 0, piece)], Activities = [new Activity(0, player, "self study"), new Activity(0, free, "coaching")] }],
        };

        var flagged = ScheduleApplier.FlaggedActivities(project, Day);

        Assert.Equal(player, Assert.Single(flagged).PlayerId);
    }

    private static Dictionary<string, int> AllOnce(Project project) => project.Pieces.ToDictionary(p => p.Id, _ => 1);
}
