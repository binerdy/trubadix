namespace Trubadix.App.ViewModels;

public sealed partial class FreePlayerRow : ObservableObject
{
    private readonly Action<FreePlayerRow> changed;
    private readonly bool loading;

    public FreePlayerRow(int session, string playerId, string name, string activity, Action<FreePlayerRow> changed)
    {
        this.loading = true;
        this.Session = session;
        this.PlayerId = playerId;
        this.Name = name;
        this.Activity = activity;
        this.changed = changed;
        this.loading = false;
    }

    public int Session { get; }

    public string PlayerId { get; }

    public string Name { get; }

    [ObservableProperty]
    public partial string Activity { get; set; }

    partial void OnActivityChanged(string value)
    {
        if (!this.loading)
        {
            this.changed(this);
        }
    }
}
