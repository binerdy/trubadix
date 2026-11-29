using Trubadix.Core.Projects;

namespace Trubadix.Core.Scheduling;

public static class OwedRehearsals
{
    public static IReadOnlyDictionary<string, int> Compute(Project project) =>
        project.Pieces.ToDictionary(
            p => p.Id,
            p => Math.Max(0, p.TotalSessions - project.Days.Sum(d => d.SessionsOf(p.Id))),
            StringComparer.Ordinal);

    public static IReadOnlyList<OwedProposal> Propose(Project project, DateOnly repairedDay)
    {
        var index = new ProjectIndex(project);
        var proposals = new List<OwedProposal>();
        var working = project;
        var laterDays = project.Calendar.RehearsalDays().Where(d => d > repairedDay).ToList();
        foreach (var (pieceId, owed) in Compute(project).Where(o => o.Value > 0))
        {
            var piece = project.FindPiece(pieceId)!;
            var mask = index.MaskOf(pieceId);
            if (mask.IsEmpty)
            {
                continue;
            }

            for (var k = 0; k < owed; k++)
            {
                var proposal = FirstFreeSlot(working, index, piece, mask, laterDays);
                if (proposal is null)
                {
                    break;
                }

                proposals.Add(proposal);
                working = ScheduleApplier.AcceptProposal(working, proposal);
            }
        }

        return proposals;
    }

    private static OwedProposal? FirstFreeSlot(Project project, ProjectIndex index, Piece piece, Planning.BitSet mask, List<DateOnly> laterDays)
    {
        foreach (var date in laterDays)
        {
            var day = project.FindDay(date) ?? DaySchedule.Empty(date);
            if (day.Locked || index.IsCancelled(piece.Id, date) || ProjectIndex.IsAfterConcert(piece, date) || day.SessionsOf(piece.Id) >= piece.MaxPerDay)
            {
                continue;
            }

            var frame = project.FrameFor(date);
            var sessions = frame.Sessions();
            var unavailable = index.Unavailable(date, sessions);
            for (var s = 0; s < frame.SessionCount; s++)
            {
                if (unavailable[s].Intersects(mask))
                {
                    continue;
                }

                var inSession = day.Placements.Where(p => p.Session == s).ToList();
                if (inSession.Count >= frame.Rooms || inSession.Any(p => index.MaskOf(p.PieceId).Intersects(mask)))
                {
                    continue;
                }

                var room = Enumerable.Range(0, frame.Rooms).First(r => inSession.TrueForAll(p => p.Room != r));
                return new OwedProposal(piece.Id, date, s, room);
            }
        }

        return null;
    }
}
