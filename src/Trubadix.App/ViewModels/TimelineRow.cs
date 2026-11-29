namespace Trubadix.App.ViewModels;

public sealed record TimelineRow(string Name, IReadOnlyList<TimelineCell> Cells, string Summary);
