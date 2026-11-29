using Trubadix.Core.Planning;

namespace Trubadix.ApiTests.Planning;

internal sealed class DayFixture
{
    public DayFixture(int players, int sessions = 7, int rooms = 4)
    {
        this.Players = players;
        this.Sessions = sessions;
        this.Rooms = rooms;
        this.Unavailable = [.. Enumerable.Range(0, sessions).Select(_ => new BitSet(players))];
    }

    public int Players { get; }

    public int Sessions { get; }

    public int Rooms { get; }

    public List<PieceDemand> Pieces { get; } = [];

    public List<PieceDemand> Candidates { get; } = [];

    public List<BitSet> Unavailable { get; }

    public List<PinnedSlot> Pins { get; } = [];

    public List<PriorAssignment> Prior { get; } = [];

    public List<GoalPreference> Goals { get; } = [.. GoalPreference.Defaults];

    public SolverOptions Options { get; set; } = SolverOptions.Default;

    public static DayFixture Realistic(int seed = 7)
    {
        var fixture = new DayFixture(60);
        var random = new Lcg(seed);
        for (var p = 0; p < 30; p++)
        {
            var size = random.Next(3, 9);
            fixture.Add([.. Enumerable.Range(0, 60).OrderBy(_ => random.Next()).Take(size)]);
        }

        return fixture;
    }

    public int Add(int[] players, int sessionsNeeded = 1, int maxPerDay = 0)
    {
        var index = this.Pieces.Count;
        this.Pieces.Add(new PieceDemand(new PieceIndex(index), "p" + index, sessionsNeeded, Math.Max(maxPerDay, sessionsNeeded), BitSet.Of(this.Players, players)));
        return index;
    }

    public void AddCandidate(int[] players) =>
        this.Candidates.Add(new PieceDemand(new PieceIndex(this.Candidates.Count), "c" + this.Candidates.Count, 1, 1, BitSet.Of(this.Players, players)));

    public void Absent(int player, params int[] sessions)
    {
        foreach (var s in sessions)
        {
            this.Unavailable[s].Set(player);
        }
    }

    public DayPlanningRequest Request() => new(
        this.Sessions,
        this.Rooms,
        [.. Enumerable.Repeat(50, this.Sessions)],
        this.Players,
        this.Pieces,
        this.Unavailable,
        this.Pins,
        this.Prior,
        this.Goals,
        this.Candidates,
        this.Options);

    public DayPlanningResult Solve() => DaySolver.Solve(this.Request());
}
