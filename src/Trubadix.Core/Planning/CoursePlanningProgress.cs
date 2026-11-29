namespace Trubadix.Core.Planning;

public sealed record CoursePlanningProgress(int Round, DateOnly Day, int DayChecksDone, int DayChecksPlanned);
