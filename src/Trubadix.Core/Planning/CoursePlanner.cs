namespace Trubadix.Core.Planning;

public static class CoursePlanner
{
    private const int MaxRounds = 10;

    public static CoursePlanningResult Plan(
        CoursePlanningRequest request,
        IProgress<CoursePlanningProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var allocation = BestAllocation(request);
        var plans = new Dictionary<int, CourseDayPlan>();
        var cancelled = false;
        var openDays = Enumerable.Range(0, request.Window.Count)
            .Where(d => !request.Window[d].IsFixed && (allocation.X.Any(x => x[d] > 0) || HasPrior(request, d)))
            .ToList();
        var planned = openDays.Count * 2;
        var done = 0;

        for (var round = 1; round <= MaxRounds && !cancelled; round++)
        {
            var anyShortfall = false;
            foreach (var d in openDays)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                var result = SolveDay(request, allocation, d, SolverOptions.Quick);
                plans[d] = result;
                progress?.Report(new CoursePlanningProgress(round, request.Window[d].Date, ++done, Math.Max(planned, done + 1)));
                foreach (var group in result.Plan.Unplaced.GroupBy(u => u.Value))
                {
                    var placed = allocation.X[group.Key][d] - group.Count();
                    allocation.Upper[group.Key][d] = Math.Max(allocation.Lower[group.Key][d], placed);
                    allocation.X[group.Key][d] = Math.Max(allocation.Lower[group.Key][d], placed);
                    anyShortfall = true;
                }
            }

            if (!anyShortfall || cancelled)
            {
                break;
            }

            var before = allocation.Cost();
            allocation.Fill(round);
            openDays = [.. Enumerable.Range(0, request.Window.Count).Where(d => !request.Window[d].IsFixed && (allocation.X.Any(x => x[d] > 0) || HasPrior(request, d)))];
            planned = done + (openDays.Count * 2);
            if (allocation.Cost() >= before)
            {
                break;
            }
        }

        if (!cancelled)
        {
            foreach (var d in openDays)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                plans[d] = SolveDay(request, allocation, d, request.Options);
                progress?.Report(new CoursePlanningProgress(MaxRounds + 1, request.Window[d].Date, ++done, Math.Max(planned, done)));
            }
        }

        var days = plans.OrderBy(p => p.Key).Select(p => p.Value).ToList();
        return new CoursePlanningResult(days, Shortfalls(request, allocation, days), cancelled);
    }

    private static CourseAllocation BestAllocation(CoursePlanningRequest request)
    {
        CourseAllocation? best = null;
        ScheduleCost? bestCost = null;
        foreach (var seed in request.Options.Seeds.Take(4))
        {
            var candidate = new CourseAllocation(request);
            candidate.Fill(seed);
            var cost = candidate.Cost();
            if (bestCost is null || cost < bestCost)
            {
                best = candidate;
                bestCost = cost;
            }
        }

        return best ?? new CourseAllocation(request);
    }

    private static bool HasPrior(CoursePlanningRequest request, int day) =>
        request.PriorSchedule.Any(p => p.Date == request.Window[day].Date);

    private static CourseDayPlan SolveDay(CoursePlanningRequest request, CourseAllocation allocation, int d, SolverOptions options)
    {
        var day = request.Window[d];
        var included = Enumerable.Range(0, request.Pieces.Count).Where(p => allocation.X[p][d] > 0).ToList();
        var local = included.Select((p, i) => (Global: p, Local: i)).ToDictionary(x => x.Global, x => x.Local);
        var pieces = included.Select((p, i) => new PieceDemand(
            new PieceIndex(i),
            request.Pieces[p].PieceId,
            allocation.X[p][d],
            Math.Max(request.Pieces[p].MaxPerDay, allocation.X[p][d]),
            request.Pieces[p].PlayerMask)).ToList();
        var pins = day.Pins
            .Where(pin => local.ContainsKey(pin.Piece.Value))
            .GroupBy(pin => pin.Piece.Value)
            .SelectMany(g => g.Take(allocation.X[g.Key][d]))
            .Select(pin => pin with { Piece = new PieceIndex(local[pin.Piece.Value]) })
            .ToList();
        var prior = request.PriorSchedule
            .Where(p => p.Date == day.Date && local.ContainsKey(p.Assignment.Piece.Value)
                && p.Assignment.Session.Value < day.SessionCount && p.Assignment.Room.Value < day.RoomCount)
            .Select(p => p.Assignment with { Piece = new PieceIndex(local[p.Assignment.Piece.Value]) })
            .ToList();
        var dayRequest = new DayPlanningRequest(
            day.SessionCount,
            day.RoomCount,
            day.SessionDurationMinutes,
            request.PlayerCount,
            pieces,
            day.SessionUnavailablePlayers,
            pins,
            prior,
            request.DayGoals,
            [],
            options with { MaxSuggestions = 1 });
        var result = DaySolver.Solve(dayRequest);
        var best = result.Suggestions[0];
        var toGlobal = included.ToArray();
        var plan = best with
        {
            Placements = [.. best.Placements.Select(p => p with { Piece = new PieceIndex(toGlobal[p.Piece.Value]) })],
            Unplaced = [.. best.Unplaced.Select(u => new PieceIndex(toGlobal[u.Value]))],
        };
        var released = result.ReleasedPins.Select(p => p with { Piece = new PieceIndex(toGlobal[p.Piece.Value]) }).ToList();
        return new CourseDayPlan(day.Date, plan, released);
    }

    private static List<Shortfall> Shortfalls(CoursePlanningRequest request, CourseAllocation allocation, List<CourseDayPlan> days)
    {
        var placedOpen = new int[request.Pieces.Count];
        foreach (var placement in days.SelectMany(d => d.Plan.Placements))
        {
            placedOpen[placement.Piece.Value]++;
        }

        var shortfalls = new List<Shortfall>();
        var remaining = Enumerable.Range(0, request.Pieces.Count).Select(p => allocation.Need[p]).ToArray();
        for (var p = 0; p < request.Pieces.Count; p++)
        {
            var missing = allocation.Need[p] - placedOpen[p];
            if (missing <= 0)
            {
                continue;
            }

            shortfalls.Add(new Shortfall(new PieceIndex(p), missing, Reason(request, allocation, p, remaining)));
        }

        return shortfalls;
    }

    private static Bottleneck Reason(CoursePlanningRequest request, CourseAllocation allocation, int p, int[] remaining)
    {
        var piece = request.Pieces[p];
        var open = request.Window.Where(d => !d.IsFixed).ToList();
        if (piece.ConcertDate is { } concert && open.Count > 0 && concert < open[0].Date)
        {
            return Bottleneck.ConcertPassed(piece.Piece);
        }

        foreach (var player in piece.PlayerMask.Bits())
        {
            var needed = Enumerable.Range(0, request.Pieces.Count).Where(q => request.Pieces[q].PlayerMask.Contains(player)).Sum(q => remaining[q]);
            var available = allocation.PlayerAvailableInWindow(player);
            if (needed > available)
            {
                return Bottleneck.Overbooked(new PlayerIndex(player), needed, available);
            }
        }

        var totalNeed = remaining.Sum();
        var capacity = allocation.CapacityInWindow();
        return totalNeed > capacity ? Bottleneck.Capacity(totalNeed, capacity) : Bottleneck.Conflicts(piece.Piece);
    }
}
