namespace Trubadix.App.ViewModels;

public sealed partial class GoalRow : ObservableObject
{
    private readonly Action changed;
    private readonly bool loading;

    public GoalRow(object goal, string label, bool enabled, Action changed)
    {
        this.loading = true;
        this.Goal = goal;
        this.Label = label;
        this.IsEnabled = enabled;
        this.changed = changed;
        this.loading = false;
    }

    public object Goal { get; }

    public string Label { get; }

    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    partial void OnIsEnabledChanged(bool value)
    {
        if (!this.loading)
        {
            this.changed();
        }
    }
}
