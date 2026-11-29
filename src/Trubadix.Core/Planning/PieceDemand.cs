namespace Trubadix.Core.Planning;

public sealed record PieceDemand(PieceIndex Piece, string PieceId, int SessionsNeeded, int MaxPerDay, BitSet PlayerMask);
