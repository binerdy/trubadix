using Trubadix.Core.Colours;

namespace Trubadix.Core.Projects;

public static class ProjectEditing
{
    public static Project AddPlayers(Project project, IEnumerable<string> names, Func<string> newId)
    {
        var added = NameList.Parse(string.Join('\n', names), project.Players.Select(p => p.Name));
        return project with { Players = [.. project.Players, .. added.Select(n => new Player(newId(), n))] };
    }

    public static Project AddPieces(Project project, IEnumerable<string> names, Func<string> newId)
    {
        var added = NameList.Parse(string.Join('\n', names), project.Pieces.Select(p => p.Name));
        var colors = PieceColors.NextMany(project.Pieces.Select(p => p.Color), added.Count);
        var pieces = added.Select((n, i) => new Piece(newId(), n, colors[i], 1, 1, null));
        return project with { Pieces = [.. project.Pieces, .. pieces] };
    }

    public static Project RemovePlayer(Project project, string playerId) => project with
    {
        Players = [.. project.Players.Where(p => p.Id != playerId)],
        Assignments = [.. project.Assignments.Where(a => a.PlayerId != playerId)],
        Changes = [.. project.Changes.Where(c => c is not PlayerAbsence absence || absence.PlayerId != playerId)],
        Days = [.. project.Days.Select(d => d with { Activities = [.. d.Activities.Where(a => a.PlayerId != playerId)] })],
    };

    public static Project RemovePiece(Project project, string pieceId) => project with
    {
        Pieces = [.. project.Pieces.Where(p => p.Id != pieceId)],
        Assignments = [.. project.Assignments.Where(a => a.PieceId != pieceId)],
        Changes = [.. project.Changes.Where(c => c is not PieceCancellation cancellation || cancellation.PieceId != pieceId)],
        Days =
        [
            .. project.Days.Select(d => d with
            {
                PinnedPieceIds = [.. d.PinnedPieceIds.Where(id => id != pieceId)],
                Pins = [.. d.Pins.Where(p => p.PieceId != pieceId)],
                Placements = [.. d.Placements.Where(p => p.PieceId != pieceId)],
            }),
        ],
    };

    public static Project Assign(Project project, string playerId, string pieceId)
    {
        if (project.Assignments.Any(a => a.PlayerId == playerId && a.PieceId == pieceId))
        {
            return project;
        }

        return project with { Assignments = [.. project.Assignments, new Assignment(playerId, pieceId, null, null, null)] };
    }

    public static Project Unassign(Project project, string playerId, string pieceId) => project with
    {
        Assignments = [.. project.Assignments.Where(a => a.PlayerId != playerId || a.PieceId != pieceId)],
    };

    public static SeatResult SetSeat(Project project, string playerId, string pieceId, string? instrumentId, int? section, int? position)
    {
        var current = project.Assignments.FirstOrDefault(a => a.PlayerId == playerId && a.PieceId == pieceId);
        if (current is null)
        {
            return new SeatResult(project, null);
        }

        var updated = current with { InstrumentId = instrumentId, Section = section, Position = position };
        var holder = project.Assignments.FirstOrDefault(a => a.PieceId == pieceId && a.PlayerId != playerId && a.SeatEquals(updated));
        if (holder is not null)
        {
            return new SeatResult(project, holder.PlayerId);
        }

        return new SeatResult(project with { Assignments = [.. project.Assignments.Select(a => a == current ? updated : a)] }, null);
    }
}
