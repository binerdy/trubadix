namespace Trubadix.Core.Planning;

public sealed record CoursePieceDemand(
    PieceIndex Piece,
    string PieceId,
    int TotalSessions,
    int MaxPerDay,
    DateOnly? ConcertDate,
    BitSet PlayerMask);
