namespace Trubadix.App.ViewModels;

public sealed partial class NamedRow : ObservableObject
{
    public NamedRow(string id, string name, string detail, string? color)
    {
        this.Id = id;
        this.Name = name;
        this.Detail = detail;
        this.Color = color;
    }

    public string Id { get; }

    public string? Color { get; }

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Detail { get; set; }
}
