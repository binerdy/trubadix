namespace Trubadix.Core.Planning;

internal sealed class DaySearch
{
    private const int ExhaustivePermutationLimit = 8;

    private readonly DayModel model;
    private readonly DayState state;
    private readonly SplitMix random;
    private readonly double[] unitJitter;
    private readonly double[] sessionJitter;
    private readonly int budget;
    private readonly bool collapseEmptySessions;
    private readonly int upperBound;
    private double shuffleChance;
    private int steps;
    private bool aborted;
    private int[] best;
    private int bestPlaced = -1;

    public DaySearch(DayModel model, int seed)
    {
        this.model = model;
        this.state = new DayState(model);
        this.random = new SplitMix(seed);
        this.unitJitter = [.. Enumerable.Range(0, model.Units).Select(_ => this.random.NextDouble())];
        this.sessionJitter = [.. Enumerable.Range(0, model.Sessions).Select(_ => this.random.NextDouble())];
        this.budget = model.Request.Options.MaxBacktrackStepsPerSeed;
        this.collapseEmptySessions = model.FixedSession.Count(f => !f) <= ExhaustivePermutationLimit;
        this.upperBound = Math.Min(model.Units, model.Sessions * model.Rooms);
        this.best = this.state.Snapshot();
    }

    public int[] Run(bool firstSeed)
    {
        // Later seeds sometimes ignore the fullest-session-first order, otherwise every seed builds the same grouping.
        this.shuffleChance = firstSeed ? 0 : 0.35;
        foreach (var u in Enumerable.Range(0, this.model.Units).Where(this.model.IsPinned))
        {
            this.state.Place(u, this.model.PinnedSession[u]);
        }

        if (this.model.Request.IsRepair)
        {
            this.PlacePrior(firstSeed);
        }

        var free = Enumerable.Range(0, this.model.Units).Where(u => this.state.UnitSession[u] < 0).ToList();
        if (!this.Search(free))
        {
            this.state.Load(this.best);
            this.FillGreedily();
        }

        return this.state.Snapshot();
    }

    private void PlacePrior(bool keepAll)
    {
        var withPrior = Enumerable.Range(0, this.model.Units).Where(u => !this.model.IsPinned(u) && this.model.PriorSession[u] >= 0).ToList();
        var unfreeze = new HashSet<int>();
        if (!keepAll && withPrior.Count > 0)
        {
            var share = 0.15 + (this.random.NextDouble() * 0.15);
            var count = Math.Max(1, (int)Math.Round(withPrior.Count * share));
            foreach (var u in withPrior.OrderBy(_ => this.random.NextULong()).Take(count))
            {
                unfreeze.Add(u);
            }
        }

        foreach (var u in withPrior.Where(u => !unfreeze.Contains(u)))
        {
            var s = this.model.PriorSession[u];
            if (this.state.Fits(u, s))
            {
                this.state.Place(u, s);
            }
        }
    }

    private bool Search(List<int> free)
    {
        if (++this.steps > this.budget)
        {
            this.aborted = true;
            return false;
        }

        var unit = -1;
        var options = int.MaxValue;
        foreach (var u in free)
        {
            if (this.state.UnitSession[u] >= 0)
            {
                continue;
            }

            var legal = 0;
            for (var s = 0; s < this.model.Sessions; s++)
            {
                if (this.state.Fits(u, s))
                {
                    legal++;
                }
            }

            if (unit < 0 || legal < options || (legal == options && this.Prefer(u, unit)))
            {
                unit = u;
                options = legal;
            }
        }

        if (unit < 0)
        {
            return true;
        }

        if (options == 0)
        {
            this.RecordPartial();
            return false;
        }

        foreach (var s in this.OrderedSessions(unit))
        {
            this.state.Place(unit, s);
            if (this.Search(free))
            {
                return true;
            }

            this.state.Remove(unit);
            if (this.aborted)
            {
                return false;
            }
        }

        this.RecordPartial();
        return false;
    }

    private bool Prefer(int a, int b)
    {
        var pa = this.model.UnitPiece[a];
        var pb = this.model.UnitPiece[b];
        if (this.model.ConflictDegree[pa] != this.model.ConflictDegree[pb])
        {
            return this.model.ConflictDegree[pa] > this.model.ConflictDegree[pb];
        }

        if (this.model.PiecePlayers[pa].Length != this.model.PiecePlayers[pb].Length)
        {
            return this.model.PiecePlayers[pa].Length > this.model.PiecePlayers[pb].Length;
        }

        return this.unitJitter[a] < this.unitJitter[b];
    }

    private int CompareUnits(int x, int y)
    {
        if (this.Prefer(x, y))
        {
            return -1;
        }

        return this.Prefer(y, x) ? 1 : 0;
    }

    private List<int> OrderedSessions(int unit)
    {
        var occupied = new List<int>();
        var empty = new List<int>();
        var seenClasses = new HashSet<long>();
        for (var s = 0; s < this.model.Sessions; s++)
        {
            if (!this.state.Fits(unit, s))
            {
                continue;
            }

            if (this.state.SessionCount[s] > 0)
            {
                occupied.Add(s);
            }
            else if (!this.collapseEmptySessions || this.model.FixedSession[s] || seenClasses.Add(this.model.SessionClass[s]))
            {
                empty.Add(s);
            }
        }

        occupied.Sort((a, b) => this.state.SessionCount[b] != this.state.SessionCount[a]
            ? this.state.SessionCount[b].CompareTo(this.state.SessionCount[a])
            : this.sessionJitter[a].CompareTo(this.sessionJitter[b]));
        empty.Sort((a, b) => this.sessionJitter[a].CompareTo(this.sessionJitter[b]));
        occupied.AddRange(empty);
        if (this.shuffleChance > 0 && this.random.NextDouble() < this.shuffleChance)
        {
            for (var i = occupied.Count - 1; i > 0; i--)
            {
                var j = this.random.Next(i + 1);
                (occupied[i], occupied[j]) = (occupied[j], occupied[i]);
            }
        }

        return occupied;
    }

    private void RecordPartial()
    {
        if (this.state.Placed > this.bestPlaced)
        {
            this.bestPlaced = this.state.Placed;
            this.best = this.state.Snapshot();
            if (this.bestPlaced >= this.upperBound)
            {
                this.aborted = true;
            }
        }
    }

    private void FillGreedily()
    {
        var free = Enumerable.Range(0, this.model.Units).Where(u => this.state.UnitSession[u] < 0).ToList();
        free.Sort(this.CompareUnits);
        foreach (var u in free)
        {
            var target = -1;
            for (var s = 0; s < this.model.Sessions; s++)
            {
                if (this.state.Fits(u, s) && (target < 0 || this.state.SessionCount[s] > this.state.SessionCount[target]))
                {
                    target = s;
                }
            }

            if (target >= 0)
            {
                this.state.Place(u, target);
            }
        }
    }
}
