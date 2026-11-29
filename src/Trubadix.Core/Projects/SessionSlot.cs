namespace Trubadix.Core.Projects;

public sealed record SessionSlot(TimeOnly Start, int Minutes)
{
    public TimeOnly End => this.Start.AddMinutes(this.Minutes);

    public TimeOnly RehearsalEnd => this.Start.AddMinutes(Math.Max(0, this.Minutes - DayFrame.BreakMinutes));

    public bool RehearsalOverlaps(TimeWindow window) => window.From < this.RehearsalEnd && this.Start < window.To;
}
