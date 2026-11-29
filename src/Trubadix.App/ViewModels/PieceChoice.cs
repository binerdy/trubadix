namespace Trubadix.App.ViewModels;

public sealed partial class PieceChoice : ObservableObject
{
    public PieceChoice(string id, string name, string color, int maxPerDay, string detail)
    {
        this.Id = id;
        this.Name = name;
        this.Color = color;
        this.MaxPerDay = maxPerDay;
        this.Detail = detail;
    }

    public string Id { get; }

    public string Name { get; }

    public string Color { get; }

    public int MaxPerDay { get; }

    public string Detail { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial double Sessions { get; set; } = 1;
}
