using System.Text;

namespace Trubadix.Core.Planning;

public static class DaySolver
{
    private const int PolishedCandidates = 8;

    public static DayPlanningResult Solve(DayPlanningRequest request, CancellationToken cancellationToken = default)
    {
        var model = new DayModel(request);
        var seeds = request.Options.Seeds;
        var raw = new int[seeds.Count][];
        Parallel.For(
            0,
            seeds.Count,
            new ParallelOptions { CancellationToken = cancellationToken },
            i => raw[i] = new DaySearch(model, seeds[i]).Run(firstSeed: i == 0));

        var scorer = new DayPolish(model);
        var candidates = Deduplicate(model, raw.Select(a => (Assignment: a, scorer.Evaluate(a).Cost))).ToList();

        // Polished candidates often converge on the same schedule; keep polishing further distinct ones until enough differ.
        var polished = new List<int[]>();
        var distinct = 0;
        for (var start = 0; start < candidates.Count && distinct < request.Options.MaxSuggestions; start += PolishedCandidates)
        {
            var batch = candidates.Skip(start).Take(PolishedCandidates).ToList();
            var results = new int[batch.Count][];
            Parallel.For(
                0,
                batch.Count,
                new ParallelOptions { CancellationToken = cancellationToken },
                i => results[i] = new DayPolish(model).Improve(batch[i].Assignment));
            polished.AddRange(results);
            distinct = Deduplicate(model, polished.Select(a => (Assignment: a, scorer.Evaluate(a).Cost))).Count();
        }

        var finals = Deduplicate(model, polished.Select(a => (Assignment: a, scorer.Evaluate(a).Cost)))
            .Take(request.Options.MaxSuggestions)
            .Select(c => BuildPlan(model, scorer.Evaluate(c.Assignment), c.Assignment))
            .ToList();

        var bottlenecks = finals.Count > 0 && !finals[0].Complete ? Diagnose(model, finals[0]) : [];
        return new DayPlanningResult(finals, bottlenecks, model.ReleasedPins);
    }

    private static IEnumerable<(int[] Assignment, ScheduleCost Cost)> Deduplicate(
        DayModel model,
        IEnumerable<(int[] Assignment, ScheduleCost Cost)> candidates)
    {
        return candidates
            .Select((c, i) => (c.Assignment, c.Cost, Index: i, Key: Signature(model, c.Assignment)))
            .OrderBy(c => c.Cost)
            .ThenBy(c => c.Index)
            .DistinctBy(c => c.Key, StringComparer.Ordinal)
            .Select(c => (c.Assignment, c.Cost));
    }

    private static string Signature(DayModel model, int[] assignment)
    {
        var contents = new List<int>[model.Sessions];
        for (var s = 0; s < model.Sessions; s++)
        {
            contents[s] = [];
        }

        for (var u = 0; u < assignment.Length; u++)
        {
            if (assignment[u] >= 0)
            {
                contents[assignment[u]].Add(model.UnitPiece[u]);
            }
        }

        string Content(int s) => string.Join(',', contents[s].Order());

        var fixedPart = Enumerable.Range(0, model.Sessions)
            .Where(s => model.FixedSession[s])
            .Select(s => s + ":" + Content(s));
        var groups = Enumerable.Range(0, model.Sessions)
            .Where(s => !model.FixedSession[s])
            .GroupBy(s => model.SessionClass[s])
            .OrderBy(g => g.Min())
            .Select(g => string.Join('|', g.Select(Content).Order(StringComparer.Ordinal)));
        return new StringBuilder()
            .AppendJoin(';', fixedPart)
            .Append('#')
            .AppendJoin(';', groups)
            .ToString();
    }

    private static DayPlan BuildPlan(DayModel model, DayCost.Evaluation evaluation, int[] assignment)
    {
        var placements = new List<PlacedUnit>();
        var unplaced = new List<PieceIndex>();
        for (var u = 0; u < assignment.Length; u++)
        {
            var piece = new PieceIndex(model.UnitPiece[u]);
            if (assignment[u] < 0)
            {
                unplaced.Add(piece);
            }
            else
            {
                placements.Add(new PlacedUnit(piece, new SessionIndex(assignment[u]), new RoomIndex(evaluation.Rooms[u]), model.IsPinned(u)));
            }
        }

        placements.Sort((a, b) => a.Session.Value != b.Session.Value ? a.Session.Value.CompareTo(b.Session.Value) : a.Room.Value.CompareTo(b.Room.Value));
        return new DayPlan(
            placements,
            unplaced,
            evaluation.Cost,
            evaluation.WaitingGaps,
            evaluation.SessionsUsed,
            evaluation.Changes,
            Additions(model, assignment));
    }

    private static List<Addition> Additions(DayModel model, int[] assignment)
    {
        var request = model.Request;
        var count = new int[model.Sessions];
        var players = Enumerable.Range(0, model.Sessions).Select(_ => new BitSet(request.PlayerCount)).ToArray();
        for (var u = 0; u < assignment.Length; u++)
        {
            if (assignment[u] >= 0)
            {
                count[assignment[u]]++;
                players[assignment[u]].UnionWith(model.PieceMask[model.UnitPiece[u]]);
            }
        }

        var additions = new List<Addition>();
        foreach (var candidate in request.Candidates.Where(c => c.MaxPerDay >= 1))
        {
            var target = -1;
            for (var s = 0; s < model.Sessions; s++)
            {
                if (count[s] == 0 || count[s] >= model.Rooms
                    || request.SessionUnavailablePlayers[s].Intersects(candidate.PlayerMask)
                    || players[s].Intersects(candidate.PlayerMask))
                {
                    continue;
                }

                if (target < 0 || count[s] > count[target])
                {
                    target = s;
                }
            }

            if (target >= 0)
            {
                additions.Add(new Addition(candidate.Piece, new SessionIndex(target)));
                count[target]++;
                players[target].UnionWith(candidate.PlayerMask);
            }
        }

        return additions;
    }

    private static List<Bottleneck> Diagnose(DayModel model, DayPlan plan)
    {
        var request = model.Request;
        var result = new List<Bottleneck>();
        for (var player = 0; player < request.PlayerCount; player++)
        {
            var needed = request.Pieces.Where(p => p.PlayerMask.Contains(player)).Sum(p => p.SessionsNeeded);
            var available = request.SessionUnavailablePlayers.Count(s => !s.Contains(player));
            if (needed > available)
            {
                result.Add(Bottleneck.Overbooked(new PlayerIndex(player), needed, available));
            }
        }

        var capacity = model.Sessions * model.Rooms;
        if (model.Units > capacity)
        {
            result.Add(Bottleneck.Capacity(model.Units, capacity));
        }

        foreach (var piece in plan.Unplaced.Distinct())
        {
            if (model.Blocked[piece.Value].All(b => b))
            {
                result.Add(Bottleneck.Unavailable(piece));
            }
            else if (!result.Exists(b => b.Kind == BottleneckKind.PlayerOverbooked && request.Pieces[piece.Value].PlayerMask.Contains(b.Player!.Value.Value)))
            {
                result.Add(Bottleneck.Conflicts(piece));
            }
        }

        return result;
    }
}
