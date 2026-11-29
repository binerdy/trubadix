namespace Trubadix.Core.Projects;

public sealed record Assignment(string PlayerId, string PieceId, string? InstrumentId, int? Section, int? Position)
{
    public bool HasFullSeat => this.InstrumentId is not null && this.Section is not null && this.Position is not null;

    public bool SeatEquals(Assignment other) =>
        this.HasFullSeat && other.HasFullSeat
        && this.InstrumentId == other.InstrumentId
        && this.Section == other.Section
        && this.Position == other.Position;
}
