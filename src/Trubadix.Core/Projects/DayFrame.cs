namespace Trubadix.Core.Projects;

public sealed record DayFrame(
    int Rooms,
    TimeOnly Start,
    int MorningSessions,
    int MorningMinutes,
    int LunchMinutes,
    int AfternoonSessions,
    int AfternoonMinutes)
{
    public const int BreakMinutes = 10;

    public static DayFrame Default { get; } = new(4, new TimeOnly(9, 0), 4, 50, 60, 3, 50);

    public int SessionCount => this.MorningSessions + this.AfternoonSessions;

    public IReadOnlyList<SessionSlot> Sessions()
    {
        var slots = new List<SessionSlot>(this.SessionCount);
        var time = this.Start;
        for (var i = 0; i < this.MorningSessions; i++)
        {
            slots.Add(new SessionSlot(time, this.MorningMinutes));
            time = time.AddMinutes(this.MorningMinutes);
        }

        time = time.AddMinutes(this.LunchMinutes);
        for (var i = 0; i < this.AfternoonSessions; i++)
        {
            slots.Add(new SessionSlot(time, this.AfternoonMinutes));
            time = time.AddMinutes(this.AfternoonMinutes);
        }

        return slots;
    }
}
