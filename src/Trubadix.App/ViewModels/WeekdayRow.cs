namespace Trubadix.App.ViewModels;

public sealed partial class WeekdayRow : ObservableObject
{
    private readonly Action changed;
    private readonly bool loading;

    public WeekdayRow(DayOfWeek day, string label, bool isOn, Action changed)
    {
        this.loading = true;
        this.Day = day;
        this.Label = label;
        this.IsOn = isOn;
        this.changed = changed;
        this.loading = false;
    }

    public DayOfWeek Day { get; }

    public string Label { get; }

    [ObservableProperty]
    public partial bool IsOn { get; set; }

    partial void OnIsOnChanged(bool value)
    {
        if (!this.loading)
        {
            this.changed();
        }
    }
}
