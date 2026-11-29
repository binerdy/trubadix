using Trubadix.Core.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.App.Services;

public static class BottleneckText
{
    public static string Describe(Bottleneck bottleneck, Project project, IReadOnlyList<string> playerIds, IReadOnlyList<string> pieceIds)
    {
        string Player() => bottleneck.Player is { } p ? project.FindPlayer(playerIds[p.Value])?.Name ?? "?" : "?";
        string Piece() => bottleneck.Piece is { } p ? project.FindPiece(pieceIds[p.Value])?.Name ?? "?" : "?";
        return bottleneck.Kind switch
        {
            BottleneckKind.PlayerOverbooked => Strings.Format("BottleneckOverbookedFormat", Player(), bottleneck.Needed, bottleneck.Available),
            BottleneckKind.RoomCapacity => Strings.Format("BottleneckCapacityFormat", bottleneck.Needed, bottleneck.Available),
            BottleneckKind.PieceUnavailable => Strings.Format("BottleneckUnavailableFormat", Piece()),
            BottleneckKind.ConcertPassed => Strings.Format("BottleneckConcertFormat", Piece()),
            _ => Strings.Format("BottleneckConflictsFormat", Piece()),
        };
    }
}
