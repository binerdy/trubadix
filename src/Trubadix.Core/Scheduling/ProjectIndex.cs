using Trubadix.Core.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.Core.Scheduling;

public sealed class ProjectIndex
{
    private readonly Dictionary<string, int> playerIndex;

    public ProjectIndex(Project project)
    {
        this.Project = project;
        this.PlayerIds = [.. project.Players.Select(p => p.Id)];
        this.playerIndex = this.PlayerIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i, StringComparer.Ordinal);
    }

    public Project Project { get; }

    public IReadOnlyList<string> PlayerIds { get; }

    public int PlayerCount => this.PlayerIds.Count;

    public static bool IsAfterConcert(Piece piece, DateOnly date) => piece.ConcertDate is { } concert && date > concert;

    public BitSet MaskOf(string pieceId)
    {
        var mask = new BitSet(this.PlayerCount);
        foreach (var playerId in this.Project.PlayersOf(pieceId))
        {
            if (this.playerIndex.TryGetValue(playerId, out var i))
            {
                mask.Set(i);
            }
        }

        return mask;
    }

    public IReadOnlyList<BitSet> Unavailable(DateOnly date, IReadOnlyList<SessionSlot> sessions)
    {
        var sets = sessions.Select(_ => new BitSet(this.PlayerCount)).ToList();
        foreach (var absence in this.Project.Changes.OfType<PlayerAbsence>().Where(a => a.Date == date))
        {
            if (!this.playerIndex.TryGetValue(absence.PlayerId, out var player))
            {
                continue;
            }

            for (var s = 0; s < sessions.Count; s++)
            {
                if (absence.Windows.Any(sessions[s].RehearsalOverlaps))
                {
                    sets[s].Set(player);
                }
            }
        }

        return sets;
    }

    public bool IsCancelled(string pieceId, DateOnly date) =>
        this.Project.Changes.OfType<PieceCancellation>().Any(c => c.Date == date && c.PieceId == pieceId);
}
