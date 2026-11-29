namespace Trubadix.App.ViewModels;

public sealed partial class InstrumentRow : ObservableObject
{
    private readonly Action changed;
    private readonly bool loading;

    public InstrumentRow(string id, string code, string label, string? color, Action changed)
    {
        this.loading = true;
        this.Id = id;
        this.Code = code;
        this.Label = label;
        this.Color = color ?? string.Empty;
        this.changed = changed;
        this.loading = false;
    }

    public string Id { get; }

    [ObservableProperty]
    public partial string Code { get; set; }

    [ObservableProperty]
    public partial string Label { get; set; }

    [ObservableProperty]
    public partial string Color { get; set; }

    partial void OnCodeChanged(string value) => this.Notify();

    partial void OnLabelChanged(string value) => this.Notify();

    partial void OnColorChanged(string value) => this.Notify();

    private void Notify()
    {
        if (!this.loading)
        {
            this.changed();
        }
    }
}
