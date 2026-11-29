using Trubadix.App.Services;
using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public sealed partial class SeatRowViewModel : ObservableObject
{
    private readonly ProjectSession session;
    private readonly IReadOnlyList<Instrument> instruments;
    private bool loading;

    public SeatRowViewModel(ProjectSession session, string playerId, string pieceId, string label, string? color)
    {
        this.session = session;
        this.PlayerId = playerId;
        this.PieceId = pieceId;
        this.Label = label;
        this.Color = color;
        this.instruments = session.Project!.Instruments;
        this.InstrumentNames = ["—", .. this.instruments.Select(i => i.Code + "  " + i.Label)];
        this.Load();
    }

    public string PlayerId { get; }

    public string PieceId { get; }

    public string Label { get; }

    public string? Color { get; }

    public IReadOnlyList<string> InstrumentNames { get; }

    [ObservableProperty]
    public partial bool IsAssigned { get; set; }

    [ObservableProperty]
    public partial int InstrumentIndex { get; set; }

    [ObservableProperty]
    public partial double Section { get; set; } = double.NaN;

    [ObservableProperty]
    public partial double Position { get; set; } = double.NaN;

    [ObservableProperty]
    public partial string Error { get; set; } = string.Empty;

    public bool IsMissingSeat => this.IsAssigned && (this.InstrumentIndex <= 0 || double.IsNaN(this.Position));

    private static int? ToNumber(double value) => double.IsNaN(value) || value < 1 ? null : (int)Math.Round(value);

    partial void OnIsAssignedChanged(bool value)
    {
        if (this.loading)
        {
            return;
        }

        this.session.Update(p => value ? ProjectEditing.Assign(p, this.PlayerId, this.PieceId) : ProjectEditing.Unassign(p, this.PlayerId, this.PieceId));
        this.OnPropertyChanged(nameof(this.IsMissingSeat));
    }

    partial void OnInstrumentIndexChanged(int value) => this.SaveSeat();

    partial void OnSectionChanged(double value) => this.SaveSeat();

    partial void OnPositionChanged(double value) => this.SaveSeat();

    private void Load()
    {
        this.loading = true;
        var assignment = this.session.Project!.Assignments.FirstOrDefault(a => a.PlayerId == this.PlayerId && a.PieceId == this.PieceId);
        this.IsAssigned = assignment is not null;
        var index = assignment?.InstrumentId is { } id ? this.instruments.ToList().FindIndex(i => i.Id == id) : -1;
        this.InstrumentIndex = index + 1;
        this.Section = assignment?.Section ?? double.NaN;
        this.Position = assignment?.Position ?? double.NaN;
        this.loading = false;
    }

    private void SaveSeat()
    {
        if (this.loading || !this.IsAssigned || this.session.Project is not { } project)
        {
            return;
        }

        var instrument = this.InstrumentIndex > 0 && this.InstrumentIndex <= this.instruments.Count ? this.instruments[this.InstrumentIndex - 1].Id : null;
        var result = ProjectEditing.SetSeat(project, this.PlayerId, this.PieceId, instrument, ToNumber(this.Section), ToNumber(this.Position));
        if (result.Saved)
        {
            this.Error = string.Empty;
            this.session.Update(_ => result.Project);
        }
        else
        {
            var holder = project.FindPlayer(result.ConflictingPlayerId!)?.Name ?? "?";
            this.Error = Strings.Format("SeatTakenFormat", holder);
        }

        this.OnPropertyChanged(nameof(this.IsMissingSeat));
    }
}
