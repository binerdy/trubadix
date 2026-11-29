using System.Diagnostics;
using Trubadix.Core.Planning;

namespace Trubadix.ApiTests.Planning;

public sealed class DaySolverTests
{
    [Fact]
    public void EverySuggestionKeepsTheHardRules()
    {
        var fixture = DayFixture.Realistic();
        fixture.Absent(3, 0, 1, 2);
        fixture.Absent(10, 6);

        var result = fixture.Solve();

        Assert.NotEmpty(result.Suggestions);
        foreach (var plan in result.Suggestions)
        {
            AssertHardRules(fixture, plan);
        }
    }

    [Fact]
    public void AFullDayUsesEveryRoomItCan()
    {
        var best = DayFixture.Realistic().Solve().Suggestions[0];

        Assert.Equal(28, best.Placements.Count);
    }

    [Fact]
    public void ConflictFreePiecesRehearseTogether()
    {
        var fixture = new DayFixture(9);
        fixture.Add([0, 1, 2]);
        fixture.Add([3, 4, 5]);
        fixture.Add([6, 7, 8]);

        var best = fixture.Solve().Suggestions[0];

        Assert.True(best.Complete);
        Assert.Equal(1, best.SessionsUsed);
        Assert.Equal(0, best.WaitingGaps);
    }

    [Fact]
    public void WaitingGapsAreAvoidedWhenPossible()
    {
        var fixture = new DayFixture(4, sessions: 4, rooms: 1);
        fixture.Add([0, 1]);
        fixture.Add([0, 2]);
        fixture.Add([3]);

        var best = fixture.Solve().Suggestions[0];

        Assert.Equal(0, best.WaitingGaps);
    }

    [Fact]
    public void AnOverbookedPlayerIsNamed()
    {
        var fixture = new DayFixture(10);
        for (var i = 0; i < 9; i++)
        {
            fixture.Add([0, i + 1]);
        }

        var result = fixture.Solve();

        Assert.Equal(2, result.Suggestions[0].Unplaced.Count);
        var bottleneck = Assert.Single(result.Bottlenecks, b => b.Kind == BottleneckKind.PlayerOverbooked);
        Assert.Equal(new PlayerIndex(0), bottleneck.Player);
        Assert.Equal(9, bottleneck.Needed);
        Assert.Equal(7, bottleneck.Available);
    }

    [Fact]
    public void RoomCapacityIsNamed()
    {
        var fixture = new DayFixture(40, sessions: 2, rooms: 2);
        for (var i = 0; i < 5; i++)
        {
            fixture.Add([i]);
        }

        var result = fixture.Solve();

        Assert.Single(result.Suggestions[0].Unplaced);
        Assert.Contains(result.Bottlenecks, b => b is { Kind: BottleneckKind.RoomCapacity, Needed: 5, Available: 4 });
    }

    [Fact]
    public void AbsentPlayersAreNeverScheduled()
    {
        var fixture = new DayFixture(3);
        fixture.Add([0, 1]);
        fixture.Absent(0, 0, 1, 2, 3, 4, 5);

        var best = fixture.Solve().Suggestions[0];

        Assert.Equal(6, best.Placements.Single().Session.Value);
    }

    [Fact]
    public void APieceNobodyCanAttendIsReported()
    {
        var fixture = new DayFixture(2, sessions: 2);
        fixture.Add([0]);
        fixture.Absent(0, 0, 1);

        var result = fixture.Solve();

        Assert.Contains(result.Bottlenecks, b => b.Kind == BottleneckKind.PieceUnavailable && b.Piece == new PieceIndex(0));
    }

    [Fact]
    public void PinsNeverMove()
    {
        var fixture = DayFixture.Realistic();
        fixture.Pins.Add(new PinnedSlot(new PieceIndex(0), new SessionIndex(6), new RoomIndex(3)));

        foreach (var plan in fixture.Solve().Suggestions)
        {
            var pinned = Assert.Single(plan.Placements, p => p.Pinned);
            Assert.Equal((0, 6, 3), (pinned.Piece.Value, pinned.Session.Value, pinned.Room.Value));
        }
    }

    [Fact]
    public void AnAbsenceReleasesTheAffectedPin()
    {
        var fixture = new DayFixture(3);
        fixture.Add([0, 1]);
        fixture.Pins.Add(new PinnedSlot(new PieceIndex(0), new SessionIndex(2), null));
        fixture.Absent(1, 2);

        var result = fixture.Solve();

        Assert.Single(result.ReleasedPins);
        var placement = result.Suggestions[0].Placements.Single();
        Assert.False(placement.Pinned);
        Assert.NotEqual(2, placement.Session.Value);
    }

    [Fact]
    public void RepairChangesAsLittleAsPossible()
    {
        var fixture = DayFixture.Realistic();
        var fresh = fixture.Solve().Suggestions[0];
        fixture.Prior.AddRange(fresh.Placements.Select(p => new PriorAssignment(p.Piece, p.Session, p.Room)));
        var moved = fresh.Placements[0];
        var absentee = fixture.Pieces[moved.Piece.Value].PlayerMask.Bits().First();
        fixture.Absent(absentee, moved.Session.Value);

        var repaired = fixture.Solve().Suggestions[0];

        AssertHardRules(fixture, repaired);
        Assert.Equal(fresh.Placements.Count, repaired.Placements.Count);
        Assert.InRange(repaired.ChangedAssignments, 1, 3);
    }

    [Fact]
    public void RepairWithoutChangesKeepsTheSchedule()
    {
        var fixture = DayFixture.Realistic();
        var fresh = fixture.Solve().Suggestions[0];
        fixture.Prior.AddRange(fresh.Placements.Select(p => new PriorAssignment(p.Piece, p.Session, p.Room)));

        var repaired = fixture.Solve().Suggestions[0];

        Assert.Equal(0, repaired.ChangedAssignments);
    }

    [Fact]
    public void MultiSessionPiecesGetSeparateSessionsAndCanBeBackToBack()
    {
        var fixture = new DayFixture(4);
        fixture.Add([0, 1], sessionsNeeded: 2);
        fixture.Add([2, 3]);
        fixture.Goals.Insert(0, new GoalPreference(PlanningGoal.PreferBackToBackRepeats, true));

        var best = fixture.Solve().Suggestions[0];

        var sessions = best.Placements.Where(p => p.Piece.Value == 0).Select(p => p.Session.Value).Order().ToArray();
        Assert.Equal(2, sessions.Length);
        Assert.Equal(sessions[0] + 1, sessions[1]);
    }

    [Fact]
    public void SuggestionsAreGenuinelyDifferent()
    {
        var result = DayFixture.Realistic().Solve();

        var signatures = result.Suggestions
            .Select(s => string.Join('|', s.Placements.GroupBy(p => p.Session).Select(g => string.Join(',', g.Select(p => p.Piece.Value).Order())).Order(StringComparer.Ordinal)))
            .ToList();
        Assert.Equal(signatures.Count, signatures.Distinct(StringComparer.Ordinal).Count());
        Assert.True(result.Suggestions.Zip(result.Suggestions.Skip(1)).All(p => p.First.Cost <= p.Second.Cost));
    }

    [Fact]
    public void SameRequestGivesTheSameSchedule()
    {
        var first = DayFixture.Realistic().Solve();
        var second = DayFixture.Realistic().Solve();

        Assert.Equal(first.Suggestions.Count, second.Suggestions.Count);
        Assert.All(first.Suggestions.Zip(second.Suggestions), pair => Assert.Equal(pair.First.Placements, pair.Second.Placements));
    }

    [Fact]
    public void FreeRoomsSuggestFurtherPieces()
    {
        var fixture = new DayFixture(6, sessions: 2, rooms: 3);
        fixture.Add([0, 1]);
        fixture.AddCandidate([2, 3]);
        fixture.AddCandidate([0, 4]);

        var best = fixture.Solve().Suggestions[0];

        var addition = Assert.Single(best.Additions);
        Assert.Equal(0, addition.Candidate.Value);
    }

    [Fact]
    public void ARealisticDayIsScheduledWithinTwoSeconds()
    {
        var fixture = DayFixture.Realistic();
        DaySolver.Solve(fixture.Request(), TestContext.Current.CancellationToken);

        var watch = Stopwatch.StartNew();
        var result = DaySolver.Solve(fixture.Request(), TestContext.Current.CancellationToken);
        watch.Stop();

        Assert.NotEmpty(result.Suggestions);
        TestContext.Current.SendDiagnosticMessage($"Realistic day: {watch.Elapsed.TotalMilliseconds:F0} ms");
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"took {watch.Elapsed}");
    }

    [Fact]
    public void InvalidRequestsAreRejected()
    {
        var fixture = new DayFixture(2);
        fixture.Pieces.Add(new PieceDemand(new PieceIndex(0), "x", 2, 1, BitSet.Of(2, 0)));
        Assert.Throws<ArgumentException>(fixture.Request);

        var empty = new DayFixture(2);
        empty.Pieces.Add(new PieceDemand(new PieceIndex(0), "x", 1, 1, new BitSet(2)));
        Assert.Throws<ArgumentException>(empty.Request);
    }

    [Theory]
    [InlineData(0b0UL, 0, 0)]
    [InlineData(0b1UL, 0, 6)]
    [InlineData(0b1011UL, 1, 4)]
    [InlineData(0b1000001UL, 5, 5)]
    public void GapsAreCountedBetweenRehearsalsOnly(ulong bits, int gaps, int idle)
    {
        var expected = (gaps, idle);
        var actual = DayCostProbe.Gaps(bits, 7);

        Assert.Equal(expected, actual);
    }

    private static void AssertHardRules(DayFixture fixture, DayPlan plan)
    {
        foreach (var session in plan.Placements.GroupBy(p => p.Session.Value))
        {
            Assert.True(session.Count() <= fixture.Rooms);
            Assert.Equal(session.Count(), session.Select(p => p.Room).Distinct().Count());
            var players = new BitSet(fixture.Players);
            foreach (var placement in session)
            {
                var mask = fixture.Pieces[placement.Piece.Value].PlayerMask;
                Assert.False(players.Intersects(mask), "player in two rooms at once");
                Assert.False(fixture.Unavailable[session.Key].Intersects(mask), "absent player scheduled");
                players.UnionWith(mask);
            }
        }

        foreach (var piece in fixture.Pieces)
        {
            Assert.Equal(piece.SessionsNeeded, plan.Placements.Count(p => p.Piece == piece.Piece) + plan.Unplaced.Count(u => u == piece.Piece));
        }
    }
}
