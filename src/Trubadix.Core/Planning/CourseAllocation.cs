namespace Trubadix.Core.Planning;

internal sealed class CourseAllocation
{
    private const int MaxSweeps = 50;
    private const double Scale = 1000;

    private readonly CoursePlanningRequest request;
    private readonly int[][] priorCount;
    private readonly int[][] fixedCount;
    private readonly int[][] playerAvailable;
    private readonly int[][] piecePlayers;
    private readonly int[] concertIndex;
    private readonly List<CourseGoal> goals;

    public CourseAllocation(CoursePlanningRequest request)
    {
        this.request = request;
        var days = request.Window.Count;
        var pieces = request.Pieces.Count;
        this.X = [.. Enumerable.Range(0, pieces).Select(_ => new int[days])];
        this.Lower = [.. Enumerable.Range(0, pieces).Select(_ => new int[days])];
        this.Upper = [.. Enumerable.Range(0, pieces).Select(_ => new int[days])];
        this.priorCount = [.. Enumerable.Range(0, pieces).Select(_ => new int[days])];
        this.fixedCount = [.. Enumerable.Range(0, pieces).Select(p => request.Window.Select(d => d.IsFixed ? d.FixedSessions[p] : 0).ToArray())];
        this.piecePlayers = [.. request.Pieces.Select(p => p.PlayerMask.Bits().ToArray())];
        this.playerAvailable = [.. Enumerable.Range(0, request.PlayerCount).Select(pl => request.Window.Select(d => d.SessionUnavailablePlayers.Count(s => !s.Contains(pl))).ToArray())];
        this.concertIndex = [.. request.Pieces.Select(p => this.ConcertDayIndex(p.ConcertDate))];
        this.goals = [.. request.CourseGoals.Where(g => g.Enabled).Select(g => g.Goal).Distinct()];
        this.Need = new int[pieces];
        this.Released = [];

        foreach (var prior in request.PriorSchedule)
        {
            var d = this.DayIndex(prior.Date);
            if (d >= 0)
            {
                this.priorCount[prior.Assignment.Piece.Value][d]++;
            }
        }

        for (var p = 0; p < pieces; p++)
        {
            var piece = request.Pieces[p];
            var fixedInWindow = this.fixedCount[p].Sum();
            this.Need[p] = Math.Max(0, piece.TotalSessions - request.SessionsFixedOutsideWindow[p] - fixedInWindow);
            for (var d = 0; d < days; d++)
            {
                var day = request.Window[d];
                if (day.IsFixed)
                {
                    continue;
                }

                var allowed = !day.CancelledPieces.Contains(p) && (piece.ConcertDate is not { } concert || day.Date <= concert);
                this.Upper[p][d] = allowed ? piece.MaxPerDay : 0;
                var pinned = Math.Max(day.Pins.Count(x => x.Piece.Value == p), day.PinnedPieces.Contains(piece.Piece) ? 1 : 0);
                if (pinned > 0 && !allowed)
                {
                    this.Released.Add((piece.Piece, day.Date));
                }

                this.Lower[p][d] = allowed ? Math.Min(pinned, this.Upper[p][d]) : 0;
                this.X[p][d] = this.Lower[p][d];
            }
        }
    }

    public int[][] X { get; }

    public int[][] Lower { get; }

    public int[][] Upper { get; }

    public int[] Need { get; }

    public List<(PieceIndex Piece, DateOnly Date)> Released { get; }

    public int Allocated(int piece) => this.X[piece].Sum();

    public int Total(int piece) => this.Allocated(piece) + this.fixedCount[piece].Sum();

    public void Fill(int seed)
    {
        var random = new SplitMix(seed);
        var jitter = this.request.Pieces.Select(_ => random.NextDouble()).ToArray();
        var order = Enumerable.Range(0, this.request.Pieces.Count)
            .OrderBy(p => Enumerable.Range(0, this.request.Window.Count).Count(d => this.Upper[p][d] > 0))
            .ThenByDescending(p => this.piecePlayers[p].Length)
            .ThenBy(p => jitter[p])
            .ToList();
        foreach (var p in order)
        {
            while (this.Allocated(p) < this.Need[p])
            {
                var bestDay = -1;
                ScheduleCost? bestCost = null;
                for (var d = 0; d < this.request.Window.Count; d++)
                {
                    if (!this.CanAdd(p, d))
                    {
                        continue;
                    }

                    this.X[p][d]++;
                    var c = this.Cost();
                    this.X[p][d]--;
                    if (bestCost is null || c < bestCost)
                    {
                        bestCost = c;
                        bestDay = d;
                    }
                }

                if (bestDay < 0)
                {
                    break;
                }

                this.X[p][bestDay]++;
            }
        }

        this.Improve();
    }

    public void Improve()
    {
        var current = this.Cost();
        for (var sweep = 0; sweep < MaxSweeps; sweep++)
        {
            var improved = false;
            for (var p = 0; p < this.request.Pieces.Count; p++)
            {
                for (var from = 0; from < this.request.Window.Count; from++)
                {
                    if (this.X[p][from] <= this.Lower[p][from])
                    {
                        continue;
                    }

                    for (var to = 0; to < this.request.Window.Count; to++)
                    {
                        if (to == from)
                        {
                            continue;
                        }

                        this.X[p][from]--;
                        if (this.CanAdd(p, to))
                        {
                            this.X[p][to]++;
                            var c = this.Cost();
                            if (c < current)
                            {
                                current = c;
                                improved = true;
                                break;
                            }

                            this.X[p][to]--;
                        }

                        this.X[p][from]++;
                    }
                }
            }

            if (!improved)
            {
                return;
            }
        }
    }

    public ScheduleCost Cost()
    {
        var values = new List<long>(this.goals.Count + 1)
        {
            -Enumerable.Range(0, this.request.Pieces.Count).Sum(p => Math.Min(this.Allocated(p), this.Need[p])),
        };
        foreach (var goal in this.goals)
        {
            values.Add(goal switch
            {
                CourseGoal.SpreadEvenly => this.SpreadCost(),
                CourseGoal.DenserBeforeConcert => this.ConcertCost(),
                CourseGoal.EvenPlayerLoad => this.LoadCost(),
                CourseGoal.MinimalChangesFromPrior => this.ChangeCost(),
                _ => 0,
            });
        }

        return new ScheduleCost(values);
    }

    public bool CanAdd(int piece, int day)
    {
        var d = this.request.Window[day];
        if (d.IsFixed || this.X[piece][day] >= this.Upper[piece][day])
        {
            return false;
        }

        var roomLoad = 0;
        for (var p = 0; p < this.X.Length; p++)
        {
            roomLoad += this.X[p][day];
        }

        if (roomLoad >= d.RoomCount * d.SessionCount)
        {
            return false;
        }

        foreach (var player in this.piecePlayers[piece])
        {
            if (this.PlayerLoad(player, day) >= this.playerAvailable[player][day])
            {
                return false;
            }
        }

        return true;
    }

    public int PlayerAvailableInWindow(int player) =>
        Enumerable.Range(0, this.request.Window.Count).Where(d => !this.request.Window[d].IsFixed).Sum(d => this.playerAvailable[player][d]);

    public int CapacityInWindow() =>
        this.request.Window.Where(d => !d.IsFixed).Sum(d => d.RoomCount * d.SessionCount);

    private int PlayerLoad(int player, int day)
    {
        var load = 0;
        for (var p = 0; p < this.X.Length; p++)
        {
            if (this.X[p][day] > 0 && this.request.Pieces[p].PlayerMask.Contains(player))
            {
                load += this.X[p][day];
            }
        }

        return load;
    }

    private long SpreadCost()
    {
        var total = 0.0;
        for (var p = 0; p < this.X.Length; p++)
        {
            var right = this.concertIndex[p] >= 0 ? this.concertIndex[p] + 1 : this.request.Window.Count;
            var positions = new List<int>();
            for (var d = 0; d < right; d++)
            {
                for (var k = 0; k < this.X[p][d] + this.fixedCount[p][d]; k++)
                {
                    positions.Add(d);
                }
            }

            if (positions.Count == 0)
            {
                continue;
            }

            var ideal = (right + 1.0) / (positions.Count + 1);
            var previous = -1;
            foreach (var position in positions)
            {
                total += Math.Pow(position - previous - ideal, 2);
                previous = position;
            }

            total += Math.Pow(right - previous - ideal, 2);
        }

        return (long)Math.Round(total * Scale);
    }

    private long ConcertCost()
    {
        long total = 0;
        for (var p = 0; p < this.X.Length; p++)
        {
            if (this.concertIndex[p] < 0)
            {
                continue;
            }

            for (var d = 0; d < this.request.Window.Count; d++)
            {
                total += (long)this.X[p][d] * Math.Max(0, this.concertIndex[p] - d);
            }
        }

        return total;
    }

    private long LoadCost()
    {
        var total = 0.0;
        for (var player = 0; player < this.request.PlayerCount; player++)
        {
            var loads = new List<int>();
            for (var d = 0; d < this.request.Window.Count; d++)
            {
                if (this.playerAvailable[player][d] > 0)
                {
                    loads.Add(this.PlayerLoad(player, d) + this.FixedLoad(player, d));
                }
            }

            if (loads.Count == 0)
            {
                continue;
            }

            var mean = loads.Average();
            total += loads.Sum(l => Math.Pow(l - mean, 2));
        }

        return (long)Math.Round(total * Scale);
    }

    private int FixedLoad(int player, int day)
    {
        var load = 0;
        for (var p = 0; p < this.X.Length; p++)
        {
            if (this.fixedCount[p][day] > 0 && this.request.Pieces[p].PlayerMask.Contains(player))
            {
                load += this.fixedCount[p][day];
            }
        }

        return load;
    }

    private long ChangeCost()
    {
        long changes = 0;
        for (var p = 0; p < this.X.Length; p++)
        {
            for (var d = 0; d < this.request.Window.Count; d++)
            {
                changes += Math.Max(0, this.priorCount[p][d] - this.X[p][d]);
            }
        }

        return changes;
    }

    private int DayIndex(DateOnly date)
    {
        for (var d = 0; d < this.request.Window.Count; d++)
        {
            if (this.request.Window[d].Date == date)
            {
                return d;
            }
        }

        return -1;
    }

    private int ConcertDayIndex(DateOnly? concert)
    {
        if (concert is not { } c)
        {
            return -1;
        }

        var index = -1;
        for (var d = 0; d < this.request.Window.Count; d++)
        {
            if (this.request.Window[d].Date <= c)
            {
                index = d;
            }
        }

        return index;
    }
}
