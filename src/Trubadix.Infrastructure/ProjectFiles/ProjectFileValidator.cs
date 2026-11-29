using Trubadix.Core.Colours;
using Trubadix.Core.Projects;

namespace Trubadix.Infrastructure.ProjectFiles;

internal static class ProjectFileValidator
{
    public static (Project Project, IReadOnlyList<LoadIssue> Issues) Clean(Project project)
    {
        var issues = new List<LoadIssue>();
        var players = project.Players.DistinctBy(p => p.Id).ToList();
        var pieces = WithColors(project.Pieces.DistinctBy(p => p.Id).ToList());
        var instruments = project.Instruments.DistinctBy(i => i.Id).ToList();
        var playerIds = players.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var pieceIds = pieces.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var instrumentIds = instruments.Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
        var playerName = players.ToDictionary(p => p.Id, p => p.Name, StringComparer.Ordinal);
        var pieceName = pieces.ToDictionary(p => p.Id, p => p.Name, StringComparer.Ordinal);

        var assignments = new List<Assignment>();
        foreach (var a in project.Assignments
            .OrderBy(a => a.PieceId, StringComparer.Ordinal)
            .ThenBy(a => a.PlayerId, StringComparer.Ordinal)
            .DistinctBy(a => (a.PlayerId, a.PieceId)))
        {
            if (!playerIds.Contains(a.PlayerId) || !pieceIds.Contains(a.PieceId))
            {
                issues.Add(new LoadIssue(LoadIssueKind.MissingReference, a.PlayerId + "/" + a.PieceId, "assignment"));
                continue;
            }

            var assignment = a.InstrumentId is { } i && !instrumentIds.Contains(i) ? a with { InstrumentId = null } : a;
            if (assignments.Exists(x => x.PieceId == assignment.PieceId && x.SeatEquals(assignment)))
            {
                issues.Add(new LoadIssue(LoadIssueKind.SeatConflict, playerName[a.PlayerId], pieceName[a.PieceId]));
                assignment = assignment with { InstrumentId = null, Section = null, Position = null };
            }

            assignments.Add(assignment);
        }

        var changes = project.Changes.Where(c => c switch
        {
            PlayerAbsence absence => Keep(playerIds.Contains(absence.PlayerId), absence.PlayerId, "absence", issues),
            PieceCancellation cancellation => Keep(pieceIds.Contains(cancellation.PieceId), cancellation.PieceId, "cancellation", issues),
            _ => false,
        }).ToList();

        var days = project.Days.DistinctBy(d => d.Date).Select(d => d with
        {
            PinnedPieceIds = [.. d.PinnedPieceIds.Where(id => Keep(pieceIds.Contains(id), id, "day lock", issues)).Distinct()],
            Pins = [.. d.Pins.Where(p => Keep(pieceIds.Contains(p.PieceId) && p.Session >= 0, p.PieceId, "session lock", issues))],
            Placements = [.. d.Placements.Where(p => Keep(pieceIds.Contains(p.PieceId) && p.Session >= 0 && p.Room >= 0, p.PieceId, "placement", issues))],
            Activities = [.. d.Activities.Where(a => Keep(playerIds.Contains(a.PlayerId) && a.Session >= 0, a.PlayerId, "activity", issues))],
        }).ToList();

        var clean = project with
        {
            Players = players,
            Pieces = pieces,
            Instruments = instruments,
            Assignments = assignments,
            Changes = changes,
            Days = days,
            NumberColors = [.. project.NumberColors.Where(c => Oklab.IsHex(c.Color)).DistinctBy(c => c.Number)],
        };
        return (clean, issues);
    }

    private static List<Piece> WithColors(List<Piece> pieces)
    {
        var used = pieces.Where(p => Oklab.IsHex(p.Color)).Select(p => p.Color).ToList();
        var result = new List<Piece>(pieces.Count);
        foreach (var piece in pieces)
        {
            if (Oklab.IsHex(piece.Color))
            {
                result.Add(piece);
                continue;
            }

            var color = PieceColors.Next(used);
            used.Add(color);
            result.Add(piece with { Color = color });
        }

        return result;
    }

    private static bool Keep(bool valid, string subject, string what, List<LoadIssue> issues)
    {
        if (!valid)
        {
            issues.Add(new LoadIssue(LoadIssueKind.MissingReference, subject, what));
        }

        return valid;
    }
}
