namespace Trubadix.Core.Projects;

public sealed record ProjectCalendar(
    DateOnly? Start,
    DateOnly? End,
    IReadOnlyList<DayOfWeek> Weekdays,
    IReadOnlyList<DateOnly> ExcludedDates)
{
    public static ProjectCalendar Empty { get; } = new(
        null,
        null,
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
        []);

    public static IReadOnlyList<IReadOnlyList<DateOnly>> Weeks(IReadOnlyList<DateOnly> days) =>
        [.. days.GroupBy(d => d.AddDays(-(((int)d.DayOfWeek + 6) % 7))).Select(g => (IReadOnlyList<DateOnly>)[.. g])];

    public IReadOnlyList<DateOnly> RehearsalDays()
    {
        if (this.Start is not { } start || this.End is not { } end || end < start)
        {
            return [];
        }

        var days = new List<DateOnly>();
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            if (this.Weekdays.Contains(day.DayOfWeek) && !this.ExcludedDates.Contains(day))
            {
                days.Add(day);
            }
        }

        return days;
    }
}
