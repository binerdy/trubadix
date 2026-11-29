namespace Trubadix.Core.Planning;

public sealed record PlanningDay(
    DateOnly Date,
    int SessionCount,
    int RoomCount,
    IReadOnlyList<int> SessionDurationMinutes,
    IReadOnlyList<BitSet> SessionUnavailablePlayers,
    BitSet CancelledPieces,
    IReadOnlyList<PieceIndex> PinnedPieces,
    IReadOnlyList<PinnedSlot> Pins,
    bool IsFixed,
    IReadOnlyList<int> FixedSessions);
