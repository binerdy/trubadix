namespace Trubadix.Core.Planning;

internal sealed class DayPolish
{
    private const int ExhaustivePermutationLimit = 8;

    private readonly DayModel model;
    private readonly DayCost cost;
    private readonly DayState state;

    public DayPolish(DayModel model)
    {
        this.model = model;
        this.cost = new DayCost(model);
        this.state = new DayState(model);
    }

    public DayCost.Evaluation Evaluate(int[] unitSession) => this.cost.Evaluate(unitSession);

    public int[] Improve(int[] start)
    {
        var current = this.model.OrderMatters ? this.BestSessionOrder(start) : (int[])start.Clone();
        return this.LocalSearch(current);
    }

    private int[] BestSessionOrder(int[] start)
    {
        var movable = Enumerable.Range(0, this.model.Sessions).Where(s => !this.model.FixedSession[s]).ToArray();
        if (movable.Length < 2)
        {
            return (int[])start.Clone();
        }

        return movable.Length <= ExhaustivePermutationLimit
            ? this.ExhaustiveOrder(start, movable)
            : this.SwapOrder(start, movable);
    }

    private int[] ExhaustiveOrder(int[] start, int[] movable)
    {
        var bestAssignment = (int[])start.Clone();
        var bestCost = this.cost.Evaluate(bestAssignment).Cost;
        var target = (int[])movable.Clone();
        var counters = new int[movable.Length];
        var i = 0;
        while (i < movable.Length)
        {
            if (counters[i] < i)
            {
                var swap = i % 2 == 0 ? 0 : counters[i];
                (target[swap], target[i]) = (target[i], target[swap]);
                if (this.TryRemap(start, movable, target, out var candidate))
                {
                    var c = this.cost.Evaluate(candidate).Cost;
                    if (c < bestCost)
                    {
                        bestCost = c;
                        bestAssignment = candidate;
                    }
                }

                counters[i]++;
                i = 0;
            }
            else
            {
                counters[i] = 0;
                i++;
            }
        }

        return bestAssignment;
    }

    private int[] SwapOrder(int[] start, int[] movable)
    {
        var target = (int[])movable.Clone();
        var bestAssignment = (int[])start.Clone();
        var bestCost = this.cost.Evaluate(bestAssignment).Cost;
        var improved = true;
        while (improved)
        {
            improved = false;
            for (var a = 0; a < target.Length; a++)
            {
                for (var b = a + 1; b < target.Length; b++)
                {
                    (target[a], target[b]) = (target[b], target[a]);
                    if (this.TryRemap(start, movable, target, out var candidate) && this.cost.Evaluate(candidate).Cost is var c && c < bestCost)
                    {
                        bestCost = c;
                        bestAssignment = candidate;
                        improved = true;
                    }
                    else
                    {
                        (target[a], target[b]) = (target[b], target[a]);
                    }
                }
            }
        }

        return bestAssignment;
    }

    private bool TryRemap(int[] start, int[] movable, int[] target, out int[] remapped)
    {
        var map = Enumerable.Range(0, this.model.Sessions).ToArray();
        for (var k = 0; k < movable.Length; k++)
        {
            map[movable[k]] = target[k];
        }

        remapped = new int[start.Length];
        for (var u = 0; u < start.Length; u++)
        {
            var s = start[u];
            if (s < 0)
            {
                remapped[u] = -1;
                continue;
            }

            var t = map[s];
            if (this.model.Blocked[this.model.UnitPiece[u]][t])
            {
                return false;
            }

            remapped[u] = t;
        }

        return true;
    }

    private int[] LocalSearch(int[] start)
    {
        this.state.Load(start);
        var currentCost = this.cost.Evaluate(this.state.UnitSession).Cost;
        var movable = Enumerable.Range(0, this.model.Units).Where(u => !this.model.IsPinned(u)).ToArray();
        for (var sweep = 0; sweep < this.model.Request.Options.LocalSearchIterations; sweep++)
        {
            var improved = false;
            foreach (var u in movable)
            {
                improved |= this.TryMoves(u, ref currentCost);
            }

            foreach (var u in movable.Where(u => this.state.UnitSession[u] < 0).ToArray())
            {
                improved |= this.TryEject(u, movable, ref currentCost);
            }

            for (var a = 0; a < movable.Length; a++)
            {
                for (var b = a + 1; b < movable.Length; b++)
                {
                    improved |= this.TrySwap(movable[a], movable[b], ref currentCost);
                }
            }

            if (!improved)
            {
                break;
            }
        }

        return this.state.Snapshot();
    }

    private bool TryMoves(int unit, ref ScheduleCost currentCost)
    {
        var improved = false;
        for (var s = 0; s < this.model.Sessions; s++)
        {
            var from = this.state.UnitSession[unit];
            if (s == from)
            {
                continue;
            }

            this.state.Remove(unit);
            if (!this.state.Fits(unit, s))
            {
                this.Restore(unit, from);
                continue;
            }

            this.state.Place(unit, s);
            var c = this.cost.Evaluate(this.state.UnitSession).Cost;
            if (c < currentCost)
            {
                currentCost = c;
                improved = true;
            }
            else
            {
                this.state.Remove(unit);
                this.Restore(unit, from);
            }
        }

        return improved;
    }

    private bool TrySwap(int a, int b, ref ScheduleCost currentCost)
    {
        var sa = this.state.UnitSession[a];
        var sb = this.state.UnitSession[b];
        if (sa == sb || sa < 0 || sb < 0 || this.model.UnitPiece[a] == this.model.UnitPiece[b])
        {
            return false;
        }

        this.state.Remove(a);
        this.state.Remove(b);
        if (this.state.Fits(a, sb))
        {
            this.state.Place(a, sb);
            if (this.state.Fits(b, sa))
            {
                this.state.Place(b, sa);
                var c = this.cost.Evaluate(this.state.UnitSession).Cost;
                if (c < currentCost)
                {
                    currentCost = c;
                    return true;
                }

                this.state.Remove(b);
            }

            this.state.Remove(a);
        }

        this.state.Place(a, sa);
        this.state.Place(b, sb);
        return false;
    }

    private bool TryEject(int unplaced, int[] movable, ref ScheduleCost currentCost)
    {
        foreach (var v in movable)
        {
            var sv = this.state.UnitSession[v];
            if (sv < 0)
            {
                continue;
            }

            for (var target = 0; target < this.model.Sessions; target++)
            {
                if (target == sv)
                {
                    continue;
                }

                this.state.Remove(v);
                if (this.state.Fits(unplaced, sv))
                {
                    this.state.Place(unplaced, sv);
                    if (this.state.Fits(v, target))
                    {
                        this.state.Place(v, target);
                        var c = this.cost.Evaluate(this.state.UnitSession).Cost;
                        if (c < currentCost)
                        {
                            currentCost = c;
                            return true;
                        }

                        this.state.Remove(v);
                    }

                    this.state.Remove(unplaced);
                }

                this.state.Place(v, sv);
            }
        }

        return false;
    }

    private void Restore(int unit, int session)
    {
        if (session >= 0)
        {
            this.state.Place(unit, session);
        }
    }
}
