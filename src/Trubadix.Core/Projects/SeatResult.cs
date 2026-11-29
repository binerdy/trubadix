namespace Trubadix.Core.Projects;

public sealed record SeatResult(Project Project, string? ConflictingPlayerId)
{
    public bool Saved => this.ConflictingPlayerId is null;
}
