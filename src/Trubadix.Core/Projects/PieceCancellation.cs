namespace Trubadix.Core.Projects;

public sealed record PieceCancellation(DateOnly Date, string PieceId) : DayChange(Date);
