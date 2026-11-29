using System.Collections.ObjectModel;
using Trubadix.App.Services;
using Trubadix.Core.Colours;
using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public sealed partial class PiecesViewModel : SectionViewModel
{
    private bool loading;
    private string? selectedId;

    public PiecesViewModel(AppServices services)
        : base(services)
    {
        this.Refresh();
    }

    public ObservableCollection<NamedRow> Pieces { get; } = [];

    public ObservableCollection<SeatRowViewModel> Seats { get; } = [];

    public IReadOnlyList<string> Palette { get; } = PieceColors.NextMany([], 24);

    [ObservableProperty]
    public partial string NewNames { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial NamedRow? Selected { get; set; }

    public bool HasSelection => this.Selected is not null;

    [ObservableProperty]
    public partial string SelectedName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SelectedColor { get; set; } = "#ffffff";

    [ObservableProperty]
    public partial double TotalSessions { get; set; } = 1;

    [ObservableProperty]
    public partial double MaxPerDay { get; set; } = 1;

    [ObservableProperty]
    public partial DateTimeOffset? ConcertDate { get; set; }

    public override void Refresh()
    {
        var keep = this.Selected?.Id;
        var project = this.Project;
        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        this.Pieces.Clear();
        foreach (var piece in project.Pieces.OrderBy(p => p.Name, culture))
        {
            var players = project.Assignments.Count(a => a.PieceId == piece.Id);
            this.Pieces.Add(new NamedRow(piece.Id, piece.Name, Strings.Format("PieceSummaryFormat", players, piece.TotalSessions, piece.MaxPerDay), piece.Color));
        }

        this.Selected = this.Pieces.FirstOrDefault(p => p.Id == keep);
    }

    public void ChooseColor(string color) => this.SelectedColor = color;

    partial void OnSelectedChanged(NamedRow? value)
    {
        if (value?.Id == this.selectedId)
        {
            return;
        }

        this.selectedId = value?.Id;
        this.Seats.Clear();
        if (value is null || this.Project.FindPiece(value.Id) is not { } piece)
        {
            return;
        }

        this.loading = true;
        this.SelectedName = piece.Name;
        this.SelectedColor = piece.Color;
        this.TotalSessions = piece.TotalSessions;
        this.MaxPerDay = piece.MaxPerDay;
        this.ConcertDate = piece.ConcertDate is { } c ? new DateTimeOffset(c.Year, c.Month, c.Day, 0, 0, 0, TimeSpan.Zero) : null;
        this.loading = false;
        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        foreach (var player in this.Project.Players.OrderBy(p => p.Name, culture))
        {
            this.Seats.Add(new SeatRowViewModel(this.Session, player.Id, piece.Id, player.Name, null));
        }
    }

    partial void OnSelectedColorChanged(string value)
    {
        if (Oklab.IsHex(value))
        {
            this.UpdatePiece(p => p with { Color = value.ToLowerInvariant() }, refresh: true);
        }
    }

    partial void OnTotalSessionsChanged(double value)
    {
        if (!double.IsNaN(value) && value >= 1)
        {
            this.UpdatePiece(p => p with { TotalSessions = (int)value }, refresh: true);
        }
    }

    partial void OnMaxPerDayChanged(double value)
    {
        if (!double.IsNaN(value) && value >= 1)
        {
            this.UpdatePiece(p => p with { MaxPerDay = (int)value }, refresh: true);
        }
    }

    partial void OnConcertDateChanged(DateTimeOffset? value) =>
        this.UpdatePiece(p => p with { ConcertDate = value is { } d ? new DateOnly(d.Year, d.Month, d.Day) : null });

    [RelayCommand]
    private void Add()
    {
        if (string.IsNullOrWhiteSpace(this.NewNames))
        {
            return;
        }

        var names = this.NewNames.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries);
        this.NewNames = string.Empty;
        this.Change(p => ProjectEditing.AddPieces(p, names, ProjectSession.NewId), refresh: true);
    }

    [RelayCommand]
    private void Rename()
    {
        var name = this.SelectedName.Trim();
        if (name.Length > 0)
        {
            this.UpdatePiece(p => p with { Name = name }, refresh: true);
        }
    }

    [RelayCommand]
    private void ClearConcert() => this.ConcertDate = null;

    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (this.Selected is not { } row)
        {
            return;
        }

        if (await Dialogs.ConfirmAsync(Strings.Get("RemovePieceTitle"), Strings.Format("RemovePieceMessage", row.Name), Strings.Get("Remove")))
        {
            this.Selected = null;
            this.Change(p => ProjectEditing.RemovePiece(p, row.Id), refresh: true);
        }
    }

    private void UpdatePiece(Func<Piece, Piece> change, bool refresh = false)
    {
        if (this.loading || this.Selected is not { } row)
        {
            return;
        }

        this.Change(p => p with { Pieces = [.. p.Pieces.Select(x => x.Id == row.Id ? change(x) : x)] }, refresh);
    }
}
