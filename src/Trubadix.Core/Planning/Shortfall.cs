namespace Trubadix.Core.Planning;

public sealed record Shortfall(PieceIndex Piece, int Missing, Bottleneck? Reason);
