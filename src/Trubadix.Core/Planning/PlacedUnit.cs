namespace Trubadix.Core.Planning;

public sealed record PlacedUnit(PieceIndex Piece, SessionIndex Session, RoomIndex Room, bool Pinned);
