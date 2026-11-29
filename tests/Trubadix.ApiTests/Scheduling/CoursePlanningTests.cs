using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using Trubadix.Core.Scheduling;

namespace Trubadix.ApiTests.Scheduling;

public sealed class CoursePlanningTests
{
    [Fact]
    public void TheWholeCourseMeetsTotalsAndDailyMaximums()
    {
        var project = CourseSample.Build();

        var (scheduled, result) = PlanCourse(project, CourseSample.Days(project), CourseSample.Monday);

        Assert.Empty(result.Shortfalls);
        Assert.False(result.Cancelled);
        foreach (var piece in scheduled.Pieces)
        {
            Assert.Equal(piece.TotalSessions, scheduled.Days.Sum(d => d.SessionsOf(piece.Id)));
            Assert.All(scheduled.Days, d => Assert.True(d.SessionsOf(piece.Id) <= piece.MaxPerDay));
        }

        AssertHardRules(scheduled);
    }

    [Fact]
    public void SpreadingKeepsAPieceOffConsecutiveDaysWhenItCan()
    {
        var project = CourseSample.Build(pieces: 4);
        project = project with { Pieces = [.. project.Pieces.Select(p => p with { TotalSessions = 2, MaxPerDay = 1 })] };

        var (scheduled, _) = PlanCourse(project, CourseSample.Days(project), CourseSample.Monday);

        foreach (var piece in scheduled.Pieces)
        {
            var dates = scheduled.Days.Where(d => d.SessionsOf(piece.Id) > 0).Select(d => d.Date).Order().ToList();
            Assert.Equal(2, dates.Count);
            Assert.True(dates[1].DayNumber - dates[0].DayNumber >= 5, $"{piece.Name}: {dates[0]} and {dates[1]}");
        }
    }

    [Fact]
    public void PastAndLockedDaysNeverChange()
    {
        var project = CourseSample.Build();
        var days = CourseSample.Days(project);
        var (scheduled, _) = PlanCourse(project, days, CourseSample.Monday);
        var past = scheduled.FindDay(days[0])!;
        var locked = scheduled.FindDay(days[5])! with { Locked = true };
        scheduled = scheduled with { Days = [.. scheduled.Days.Select(d => d.Date == locked.Date ? locked : d)] };
        scheduled = scheduled with { Pieces = [.. scheduled.Pieces.Select(p => p with { TotalSessions = p.TotalSessions + 1 })] };

        var (replanned, _) = PlanCourse(scheduled, days, days[1]);

        Assert.Equal(past.Placements, replanned.FindDay(days[0])!.Placements);
        Assert.Equal(locked.Placements, replanned.FindDay(days[5])!.Placements);
    }

    [Fact]
    public void AWeekReplanTouchesOnlyItsOwnDays()
    {
        var project = CourseSample.Build();
        var days = CourseSample.Days(project);
        var (scheduled, _) = PlanCourse(project, days, CourseSample.Monday);
        var weeks = ProjectCalendar.Weeks(days);
        var firstWeek = weeks[0].Select(d => scheduled.FindDay(d)!.Placements).ToList();
        var absent = scheduled.Players[0].Id;
        scheduled = scheduled with { Changes = [new PlayerAbsence(weeks[1][0], absent, [new TimeWindow(new TimeOnly(8, 0), new TimeOnly(18, 0))], null)] };

        var (replanned, _) = PlanCourse(scheduled, weeks[1], CourseSample.Monday);

        Assert.Equal(firstWeek, weeks[0].Select(d => replanned.FindDay(d)!.Placements));
        var mondayTwo = replanned.FindDay(weeks[1][0])!;
        Assert.DoesNotContain(mondayTwo.Placements, p => replanned.PlayersOf(p.PieceId).Contains(absent));
    }

    [Fact]
    public void NothingIsScheduledAfterAConcert()
    {
        var project = CourseSample.Build(pieces: 6);
        var concert = CourseSample.Monday.AddDays(3);
        project = project with { Pieces = [project.Pieces[0] with { ConcertDate = concert, TotalSessions = 3 }, .. project.Pieces.Skip(1)] };

        var (scheduled, _) = PlanCourse(project, CourseSample.Days(project), CourseSample.Monday);

        Assert.DoesNotContain(scheduled.Days, d => d.Date > concert && d.SessionsOf(project.Pieces[0].Id) > 0);
        Assert.Equal(3, scheduled.Days.Sum(d => d.SessionsOf(project.Pieces[0].Id)));
    }

    [Fact]
    public void AConcertBeforeTheWindowIsReported()
    {
        var project = CourseSample.Build(pieces: 3);
        project = project with { Pieces = [project.Pieces[0] with { ConcertDate = CourseSample.Monday.AddDays(-1) }, .. project.Pieces.Skip(1)] };

        var (_, result) = PlanCourse(project, CourseSample.Days(project), CourseSample.Monday);

        var shortfall = Assert.Single(result.Shortfalls);
        Assert.Equal(BottleneckKind.ConcertPassed, shortfall.Reason!.Kind);
    }

    [Fact]
    public void AnOverbookedPlayerIsNamedAsTheShortfallReason()
    {
        var project = CourseSample.Build(pieces: 2);
        var anna = project.Players[0].Id;
        project = project with
        {
            Pieces = [.. project.Pieces.Select(p => p with { TotalSessions = 40, MaxPerDay = 7 })],
            Assignments = [.. project.Assignments, .. project.Pieces.Select(p => new Assignment(anna, p.Id, null, null, null))],
        };

        var (_, result) = PlanCourse(project, CourseSample.Days(project), CourseSample.Monday);

        Assert.NotEmpty(result.Shortfalls);
        Assert.All(result.Shortfalls, s => Assert.Equal(BottleneckKind.PlayerOverbooked, s.Reason!.Kind));
    }

    [Fact]
    public void ProgressIsReportedForEveryDayCheckAndCancellingKeepsTheBestSoFar()
    {
        var project = CourseSample.Build();
        var context = CourseRequestBuilder.Build(project, [.. CourseSample.Days(project)], CourseSample.Monday, SolverOptions.Default);
        using var cancel = new CancellationTokenSource();
        var reports = new List<CoursePlanningProgress>();
        var progress = new SynchronousProgress(p =>
        {
            reports.Add(p);
            if (reports.Count == 3)
            {
                cancel.Cancel();
            }
        });

        var result = CoursePlanner.Plan(context.Request, progress, cancel.Token);

        Assert.True(result.Cancelled);
        Assert.Equal(3, reports.Count);
        Assert.Equal([1, 2, 3], reports.Select(r => r.DayChecksDone));
        Assert.Equal(3, result.Days.Count);
    }

    private static (Project Project, CoursePlanningResult Result) PlanCourse(Project project, IReadOnlyCollection<DateOnly> window, DateOnly today)
    {
        var context = CourseRequestBuilder.Build(project, window, today, SolverOptions.Quick);
        var result = CoursePlanner.Plan(context.Request, null, TestContext.Current.CancellationToken);
        return (ScheduleApplier.ApplyCourse(project, result, context.PieceIds), result);
    }

    private static void AssertHardRules(Project project)
    {
        var index = new ProjectIndex(project);
        foreach (var day in project.Days)
        {
            var frame = project.FrameFor(day.Date);
            foreach (var session in day.Placements.GroupBy(p => p.Session))
            {
                Assert.True(session.Count() <= frame.Rooms);
                Assert.Equal(session.Count(), session.Select(p => p.Room).Distinct().Count());
                var players = new BitSet(index.PlayerCount);
                foreach (var placement in session)
                {
                    var mask = index.MaskOf(placement.PieceId);
                    Assert.False(players.Intersects(mask));
                    players.UnionWith(mask);
                }
            }
        }
    }

    private sealed class SynchronousProgress(Action<CoursePlanningProgress> report) : IProgress<CoursePlanningProgress>
    {
        public void Report(CoursePlanningProgress value) => report(value);
    }
}
