namespace Trubadix.App.ViewModels;

public sealed partial class DayLockRow : ObservableObject
{
    private readonly Action<DayLockRow> changed;
    private readonly bool loading;

    public DayLockRow(DateOnly date, string title, string detail, bool locked, bool past, Action<DayLockRow> changed)
    {
        this.loading = true;
        this.Date = date;
        this.Title = title;
        this.Detail = detail;
        this.IsPast = past;
        this.IsLocked = locked;
        this.changed = changed;
        this.loading = false;
    }

    public DateOnly Date { get; }

    public string Title { get; }

    public string Detail { get; }

    public bool IsPast { get; }

    [ObservableProperty]
    public partial bool IsLocked { get; set; }

    partial void OnIsLockedChanged(bool value)
    {
        if (!this.loading)
        {
            this.changed(this);
        }
    }
}
