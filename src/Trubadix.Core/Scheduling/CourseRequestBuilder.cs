using Trubadix.Core.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.Core.Scheduling;

public static class CourseRequestBuilder
{
    public static CourseRequestContext Build(Project project, IReadOnlyCollection<DateOnly> window, DateOnly today, SolverOptions options)
    {
        var index = new ProjectIndex(project);
        var withoutPlayers = new List<string>();
        var pieces = new List<CoursePieceDemand>();
        var pieceIds = new List<string>();
        foreach (var piece in project.Pieces)
        {
            var mask = index.MaskOf(piece.Id);
            if (mask.IsEmpty)
            {
                withoutPlayers.Add(piece.Id);
                continue;
            }

            pieces.Add(new CoursePieceDemand(new PieceIndex(pieceIds.Count), piece.Id, piece.TotalSessions, piece.MaxPerDay, piece.ConcertDate, mask));
            pieceIds.Add(piece.Id);
        }

        var local = pieceIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i, StringComparer.Ordinal);
        var windowSet = window.ToHashSet();
        var outside = new int[pieces.Count];
        foreach (var day in project.Days.Where(d => !windowSet.Contains(d.Date)))
        {
            foreach (var placement in day.Placements.Where(p => local.ContainsKey(p.PieceId)))
            {
                outside[local[placement.PieceId]]++;
            }
        }

        var planningDays = new List<PlanningDay>();
        var prior = new List<DatedAssignment>();
        foreach (var date in window.Order())
        {
            var existing = project.FindDay(date) ?? DaySchedule.Empty(date);
            var frame = project.FrameFor(date);
            var sessions = frame.Sessions();
            var isFixed = existing.Locked || date < today;
            var fixedSessions = pieceIds.Select(id => isFixed ? existing.SessionsOf(id) : 0).ToList();
            var cancelled = new BitSet(pieces.Count);
            foreach (var id in pieceIds.Where(id => index.IsCancelled(id, date)))
            {
                cancelled.Set(local[id]);
            }

            var pins = existing.Pins
                .Where(p => local.ContainsKey(p.PieceId) && p.Session < frame.SessionCount && (p.Room is null || p.Room < frame.Rooms))
                .Select(p => new PinnedSlot(new PieceIndex(local[p.PieceId]), new SessionIndex(p.Session), p.Room is { } r ? new RoomIndex(r) : null))
                .ToList();
            var pinnedPieces = existing.PinnedPieceIds.Where(local.ContainsKey).Select(id => new PieceIndex(local[id])).ToList();
            planningDays.Add(new PlanningDay(
                date,
                frame.SessionCount,
                frame.Rooms,
                [.. sessions.Select(s => s.Minutes)],
                index.Unavailable(date, sessions),
                cancelled,
                pinnedPieces,
                pins,
                isFixed,
                fixedSessions));
            if (!isFixed)
            {
                prior.AddRange(existing.Placements
                    .Where(p => local.ContainsKey(p.PieceId))
                    .Select(p => new DatedAssignment(date, new PriorAssignment(new PieceIndex(local[p.PieceId]), new SessionIndex(p.Session), new RoomIndex(p.Room)))));
            }
        }

        var request = new CoursePlanningRequest(index.PlayerCount, planningDays, pieces, outside, prior, project.CourseGoals, project.Goals, options);
        return new CourseRequestContext(request, pieceIds, index.PlayerIds, withoutPlayers);
    }
}
