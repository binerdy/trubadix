namespace Trubadix.Core.Projects;

public sealed record Piece(string Id, string Name, string Color, int TotalSessions, int MaxPerDay, DateOnly? ConcertDate);
