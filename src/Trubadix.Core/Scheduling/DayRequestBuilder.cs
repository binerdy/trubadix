using Trubadix.Core.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.Core.Scheduling;

public static class DayRequestBuilder
{
    public static DayRequestContext Build(
        Project project,
        DateOnly date,
        IReadOnlyDictionary<string, int> selection,
        bool repair,
        SolverOptions options)
    {
        var existing = project.FindDay(date) ?? DaySchedule.Empty(date);
        if (existing.Locked)
        {
            throw new LockedDayException(date);
        }

        var index = new ProjectIndex(project);
        var frame = project.FrameFor(date);
        var sessions = frame.Sessions();
        var released = new List<string>();
        var withoutPlayers = new List<string>();

        var wanted = new Dictionary<string, int>(selection, StringComparer.Ordinal);
        foreach (var id in existing.PinnedPieceIds.Concat(existing.Pins.Select(p => p.PieceId)))
        {
            wanted[id] = Math.Max(wanted.GetValueOrDefault(id), Math.Max(1, existing.Pins.Count(p => p.PieceId == id)));
        }

        if (repair)
        {
            foreach (var group in existing.Placements.GroupBy(p => p.PieceId))
            {
                wanted[group.Key] = Math.Max(wanted.GetValueOrDefault(group.Key), group.Count());
            }
        }

        var pieceIds = new List<string>();
        var demands = new List<PieceDemand>();
        foreach (var piece in project.Pieces.Where(p => wanted.ContainsKey(p.Id)))
        {
            if (index.IsCancelled(piece.Id, date) || ProjectIndex.IsAfterConcert(piece, date))
            {
                if (existing.PinnedPieceIds.Contains(piece.Id) || existing.Pins.Any(p => p.PieceId == piece.Id))
                {
                    released.Add(piece.Id);
                }

                continue;
            }

            var mask = index.MaskOf(piece.Id);
            if (mask.IsEmpty)
            {
                withoutPlayers.Add(piece.Id);
                continue;
            }

            var sessionsNeeded = Math.Clamp(wanted[piece.Id], 1, piece.MaxPerDay);
            demands.Add(new PieceDemand(new PieceIndex(pieceIds.Count), piece.Id, sessionsNeeded, piece.MaxPerDay, mask));
            pieceIds.Add(piece.Id);
        }

        var local = pieceIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i, StringComparer.Ordinal);
        var pins = existing.Pins
            .Where(p => local.ContainsKey(p.PieceId) && p.Session < frame.SessionCount && (p.Room is null || p.Room < frame.Rooms))
            .GroupBy(p => p.PieceId)
            .SelectMany(g => g.Take(demands[local[g.Key]].SessionsNeeded))
            .Select(p => new PinnedSlot(new PieceIndex(local[p.PieceId]), new SessionIndex(p.Session), p.Room is { } r ? new RoomIndex(r) : null))
            .ToList();
        var prior = repair
            ? existing.Placements
                .Where(p => local.ContainsKey(p.PieceId) && p.Session < frame.SessionCount && p.Room < frame.Rooms)
                .Select(p => new PriorAssignment(new PieceIndex(local[p.PieceId]), new SessionIndex(p.Session), new RoomIndex(p.Room)))
                .ToList()
            : [];

        var candidateIds = new List<string>();
        var candidates = new List<PieceDemand>();
        foreach (var piece in project.Pieces.Where(p => !local.ContainsKey(p.Id) && !index.IsCancelled(p.Id, date) && !ProjectIndex.IsAfterConcert(p, date)))
        {
            var mask = index.MaskOf(piece.Id);
            if (!mask.IsEmpty)
            {
                candidates.Add(new PieceDemand(new PieceIndex(candidateIds.Count), piece.Id, 1, piece.MaxPerDay, mask));
                candidateIds.Add(piece.Id);
            }
        }

        var request = new DayPlanningRequest(
            frame.SessionCount,
            frame.Rooms,
            [.. sessions.Select(s => s.Minutes)],
            index.PlayerCount,
            demands,
            index.Unavailable(date, sessions),
            pins,
            prior,
            project.Goals,
            candidates,
            options);
        return new DayRequestContext(date, request, pieceIds, candidateIds, index.PlayerIds, withoutPlayers, released);
    }
}
