namespace Trubadix.Core.Scheduling;

public sealed record OwedProposal(string PieceId, DateOnly Date, int Session, int Room);
