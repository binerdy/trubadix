using System.Collections.ObjectModel;
using Trubadix.App.Services;
using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public sealed partial class ChangesViewModel : SectionViewModel
{
    private bool loadingFrame;

    public ChangesViewModel(AppServices services)
        : base(services)
    {
        var days = this.Project.Calendar.RehearsalDays();
        var today = services.Today;
        this.Date = days.FirstOrDefault(d => d >= today, days.Count > 0 ? days[^1] : today);
        this.Refresh();
    }

    public ObservableCollection<ChangeRow> Absences { get; } = [];

    public ObservableCollection<ChangeRow> Cancellations { get; } = [];

    public ObservableCollection<NamedRow> Players { get; } = [];

    public ObservableCollection<NamedRow> Pieces { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateText))]
    public partial DateOnly Date { get; set; }

    public string DateText => this.Date.ToString("D", Strings.Culture);

    public DateTimeOffset PickerDate
    {
        get
        {
            return new DateTimeOffset(this.Date.Year, this.Date.Month, this.Date.Day, 12, 0, 0, TimeSpan.Zero);
        }

        set
        {
            this.Date = new DateOnly(value.Year, value.Month, value.Day);
        }
    }

    [ObservableProperty]
    public partial NamedRow? AbsentPlayer { get; set; }

    [ObservableProperty]
    public partial TimeSpan AbsentFrom { get; set; } = new(9, 0, 0);

    [ObservableProperty]
    public partial TimeSpan AbsentTo { get; set; } = new(12, 0, 0);

    [ObservableProperty]
    public partial string AbsentNote { get; set; } = string.Empty;

    [ObservableProperty]
    public partial NamedRow? CancelledPiece { get; set; }

    [ObservableProperty]
    public partial bool HasOverride { get; set; }

    [ObservableProperty]
    public partial double Rooms { get; set; }

    [ObservableProperty]
    public partial double MorningSessions { get; set; }

    [ObservableProperty]
    public partial double AfternoonSessions { get; set; }

    [ObservableProperty]
    public partial TimeSpan Start { get; set; }

    public override void Refresh()
    {
        var project = this.Project;
        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        this.Players.Clear();
        foreach (var player in project.Players.OrderBy(p => p.Name, culture))
        {
            this.Players.Add(new NamedRow(player.Id, player.Name, string.Empty, null));
        }

        this.Pieces.Clear();
        foreach (var piece in project.Pieces.OrderBy(p => p.Name, culture))
        {
            this.Pieces.Add(new NamedRow(piece.Id, piece.Name, string.Empty, piece.Color));
        }

        this.Absences.Clear();
        foreach (var absence in project.Changes.OfType<PlayerAbsence>().Where(a => a.Date == this.Date))
        {
            var windows = string.Join(", ", absence.Windows.Select(w => w.From.ToString("t", Strings.Culture) + "–" + w.To.ToString("t", Strings.Culture)));
            var text = string.IsNullOrWhiteSpace(absence.Note) ? windows : $"{windows} · {absence.Note}";
            this.Absences.Add(new ChangeRow(absence, project.FindPlayer(absence.PlayerId)?.Name ?? "?", text, null));
        }

        this.Cancellations.Clear();
        foreach (var cancellation in project.Changes.OfType<PieceCancellation>().Where(c => c.Date == this.Date))
        {
            var piece = project.FindPiece(cancellation.PieceId);
            this.Cancellations.Add(new ChangeRow(cancellation, piece?.Name ?? "?", string.Empty, piece?.Color));
        }

        this.LoadFrame(project);
    }

    partial void OnDateChanged(DateOnly value)
    {
        this.OnPropertyChanged(nameof(this.PickerDate));
        if (this.Session.Project is not null)
        {
            this.Refresh();
        }
    }

    partial void OnHasOverrideChanged(bool value) => this.SaveFrame();

    partial void OnRoomsChanged(double value) => this.SaveFrame();

    partial void OnMorningSessionsChanged(double value) => this.SaveFrame();

    partial void OnAfternoonSessionsChanged(double value) => this.SaveFrame();

    partial void OnStartChanged(TimeSpan value) => this.SaveFrame();

    [RelayCommand]
    private void PreviousDay() => this.Step(-1);

    [RelayCommand]
    private void NextDay() => this.Step(1);

    [RelayCommand]
    private async Task AddAbsenceAsync()
    {
        if (this.AbsentPlayer is not { } player)
        {
            return;
        }

        if (this.AbsentTo <= this.AbsentFrom)
        {
            await Dialogs.ShowAsync(Strings.Get("InvalidWindowTitle"), Strings.Get("InvalidWindowMessage"));
            return;
        }

        var window = new TimeWindow(TimeOnly.FromTimeSpan(this.AbsentFrom), TimeOnly.FromTimeSpan(this.AbsentTo));
        var note = string.IsNullOrWhiteSpace(this.AbsentNote) ? null : this.AbsentNote.Trim();
        var date = this.Date;
        this.Change(
            p =>
            {
                var existing = p.Changes.OfType<PlayerAbsence>().FirstOrDefault(a => a.Date == date && a.PlayerId == player.Id);
                var updated = existing is null
                    ? new PlayerAbsence(date, player.Id, [window], note)
                    : existing with { Windows = [.. existing.Windows, window], Note = note ?? existing.Note };
                return p with { Changes = [.. p.Changes.Where(c => !ReferenceEquals(c, existing)), updated] };
            },
            refresh: true);
        this.AbsentNote = string.Empty;
    }

    [RelayCommand]
    private void AddCancellation()
    {
        if (this.CancelledPiece is not { } piece)
        {
            return;
        }

        var date = this.Date;
        this.Change(
            p => p.Changes.OfType<PieceCancellation>().Any(c => c.Date == date && c.PieceId == piece.Id)
                ? p
                : p with { Changes = [.. p.Changes, new PieceCancellation(date, piece.Id)] },
            refresh: true);
    }

    [RelayCommand]
    private void Remove(ChangeRow? row)
    {
        if (row is not null)
        {
            this.Change(p => p with { Changes = [.. p.Changes.Where(c => !Equals(c, row.Change))] }, refresh: true);
        }
    }

    private void Step(int direction)
    {
        var days = this.Project.Calendar.RehearsalDays();
        var next = direction > 0 ? days.FirstOrDefault(d => d > this.Date) : days.LastOrDefault(d => d < this.Date);
        this.Date = next != default ? next : this.Date.AddDays(direction);
    }

    private void LoadFrame(Project project)
    {
        this.loadingFrame = true;
        var frame = project.FrameFor(this.Date);
        this.HasOverride = project.FindDay(this.Date)?.Override is not null;
        this.Rooms = frame.Rooms;
        this.MorningSessions = frame.MorningSessions;
        this.AfternoonSessions = frame.AfternoonSessions;
        this.Start = frame.Start.ToTimeSpan();
        this.loadingFrame = false;
    }

    private void SaveFrame()
    {
        if (this.loadingFrame || this.Session.Project is not { } project)
        {
            return;
        }

        var template = project.DayTemplate;
        DayFrameOverride? frame = null;
        if (this.HasOverride)
        {
            static int? Differs(double value, int fallback) => !double.IsNaN(value) && (int)value != fallback ? (int)value : null;
            var start = TimeOnly.FromTimeSpan(this.Start);
            frame = new DayFrameOverride(
                Differs(this.Rooms, template.Rooms),
                start != template.Start ? start : null,
                Differs(this.MorningSessions, template.MorningSessions),
                null,
                null,
                Differs(this.AfternoonSessions, template.AfternoonSessions),
                null);
        }

        var date = this.Date;
        this.Change(p =>
        {
            var existing = p.FindDay(date);
            var updated = (existing ?? DaySchedule.Empty(date)) with { Override = frame };
            return p with { Days = existing is null ? [.. p.Days, updated] : [.. p.Days.Select(d => d.Date == date ? updated : d)] };
        });
    }
}
