using System.Collections.ObjectModel;
using Trubadix.App.Services;
using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public sealed partial class PlayersViewModel : SectionViewModel
{
    private string? selectedId;

    public PlayersViewModel(AppServices services)
        : base(services)
    {
        this.Refresh();
    }

    public ObservableCollection<NamedRow> Players { get; } = [];

    public ObservableCollection<SeatRowViewModel> Seats { get; } = [];

    [ObservableProperty]
    public partial string NewNames { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial NamedRow? Selected { get; set; }

    public bool HasSelection => this.Selected is not null;

    [ObservableProperty]
    public partial string SelectedName { get; set; } = string.Empty;

    public override void Refresh()
    {
        var keep = this.Selected?.Id;
        var project = this.Project;
        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        this.Players.Clear();
        foreach (var player in project.Players.OrderBy(p => p.Name, culture))
        {
            var count = project.Assignments.Count(a => a.PlayerId == player.Id);
            this.Players.Add(new NamedRow(player.Id, player.Name, Strings.Count("PieceCountFormat", count), null));
        }

        this.Selected = this.Players.FirstOrDefault(p => p.Id == keep);
    }

    partial void OnSelectedChanged(NamedRow? value)
    {
        this.SelectedName = value?.Name ?? string.Empty;
        if (value?.Id == this.selectedId)
        {
            return;
        }

        this.selectedId = value?.Id;
        this.Seats.Clear();
        if (value is null)
        {
            return;
        }

        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        foreach (var piece in this.Project.Pieces.OrderBy(p => p.Name, culture))
        {
            this.Seats.Add(new SeatRowViewModel(this.Session, value.Id, piece.Id, piece.Name, piece.Color));
        }
    }

    [RelayCommand]
    private void Add()
    {
        if (string.IsNullOrWhiteSpace(this.NewNames))
        {
            return;
        }

        var names = this.NewNames.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries);
        this.NewNames = string.Empty;
        this.Change(p => ProjectEditing.AddPlayers(p, names, ProjectSession.NewId), refresh: true);
    }

    [RelayCommand]
    private void Rename()
    {
        if (this.Selected is { } row && !string.IsNullOrWhiteSpace(this.SelectedName) && this.SelectedName.Trim() != row.Name)
        {
            var name = this.SelectedName.Trim();
            this.Change(p => p with { Players = [.. p.Players.Select(x => x.Id == row.Id ? x with { Name = name } : x)] }, refresh: true);
        }
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (this.Selected is not { } row)
        {
            return;
        }

        if (await Dialogs.ConfirmAsync(Strings.Get("RemovePlayerTitle"), Strings.Format("RemovePlayerMessage", row.Name), Strings.Get("Remove")))
        {
            this.Selected = null;
            this.Change(p => ProjectEditing.RemovePlayer(p, row.Id), refresh: true);
        }
    }
}
