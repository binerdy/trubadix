namespace Trubadix.Core.Projects;

public sealed record DayFrameOverride(
    int? Rooms,
    TimeOnly? Start,
    int? MorningSessions,
    int? MorningMinutes,
    int? LunchMinutes,
    int? AfternoonSessions,
    int? AfternoonMinutes)
{
    public DayFrame ApplyTo(DayFrame template) => new(
        this.Rooms ?? template.Rooms,
        this.Start ?? template.Start,
        this.MorningSessions ?? template.MorningSessions,
        this.MorningMinutes ?? template.MorningMinutes,
        this.LunchMinutes ?? template.LunchMinutes,
        this.AfternoonSessions ?? template.AfternoonSessions,
        this.AfternoonMinutes ?? template.AfternoonMinutes);
}
