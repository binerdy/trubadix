namespace Trubadix.App.ViewModels;

public sealed partial class NumberColorRow : ObservableObject
{
    private readonly Action changed;
    private readonly bool loading;

    public NumberColorRow(int number, string color, Action changed)
    {
        this.loading = true;
        this.Number = number;
        this.Color = color;
        this.changed = changed;
        this.loading = false;
    }

    public int Number { get; }

    public string NumberText => this.Number.ToString(Services.Strings.Culture);

    [ObservableProperty]
    public partial string Color { get; set; }

    partial void OnColorChanged(string value)
    {
        if (!this.loading)
        {
            this.changed();
        }
    }
}
