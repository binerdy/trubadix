namespace Trubadix.App.ViewModels;

public sealed record OverviewRow(Chip Piece, int Needed, int Scheduled, int Owed)
{
    public bool IsOwed => this.Owed > 0;
}
