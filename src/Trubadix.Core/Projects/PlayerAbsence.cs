namespace Trubadix.Core.Projects;

public sealed record PlayerAbsence(DateOnly Date, string PlayerId, IReadOnlyList<TimeWindow> Windows, string? Note)
    : DayChange(Date);
