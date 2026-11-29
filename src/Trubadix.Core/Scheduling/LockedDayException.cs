namespace Trubadix.Core.Scheduling;

public sealed class LockedDayException : InvalidOperationException
{
    public LockedDayException()
    {
    }

    public LockedDayException(string message)
        : base(message)
    {
    }

    public LockedDayException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public LockedDayException(DateOnly date)
        : base($"The day {date:yyyy-MM-dd} is locked and cannot be re-scheduled.")
    {
        this.Date = date;
    }

    public DateOnly? Date { get; }
}
