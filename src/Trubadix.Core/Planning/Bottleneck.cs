namespace Trubadix.Core.Planning;

public sealed record Bottleneck(BottleneckKind Kind, PlayerIndex? Player, PieceIndex? Piece, int Needed, int Available)
{
    public static Bottleneck Overbooked(PlayerIndex player, int needed, int available) =>
        new(BottleneckKind.PlayerOverbooked, player, null, needed, available);

    public static Bottleneck Capacity(int needed, int available) => new(BottleneckKind.RoomCapacity, null, null, needed, available);

    public static Bottleneck Unavailable(PieceIndex piece) => new(BottleneckKind.PieceUnavailable, null, piece, 0, 0);

    public static Bottleneck Conflicts(PieceIndex piece) => new(BottleneckKind.PieceConflicts, null, piece, 0, 0);

    public static Bottleneck ConcertPassed(PieceIndex piece) => new(BottleneckKind.ConcertPassed, null, piece, 0, 0);
}
