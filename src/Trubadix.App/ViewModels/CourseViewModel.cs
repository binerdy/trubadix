using System.Collections.ObjectModel;
using Trubadix.App.Services;
using Trubadix.Core.Export;
using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using Trubadix.Core.Scheduling;
using Trubadix.Infrastructure.Export;

namespace Trubadix.App.ViewModels;

public sealed partial class CourseViewModel : SectionViewModel
{
    private CancellationTokenSource? cancel;
    private CoursePlanningResult? result;
    private CourseRequestContext? context;

    public CourseViewModel(AppServices services)
        : base(services)
    {
        this.Refresh();
    }

    public ObservableCollection<string> Windows { get; } = [];

    public ObservableCollection<OverviewRow> Overview { get; } = [];

    public ObservableCollection<DayLockRow> Days { get; } = [];

    public ObservableCollection<CourseDayPreview> Preview { get; } = [];

    public ObservableCollection<string> Shortfalls { get; } = [];

    [ObservableProperty]
    public partial int SelectedWindow { get; set; }

    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    [ObservableProperty]
    public partial string ProgressText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasPreview { get; set; }

    [ObservableProperty]
    public partial bool HasShortfalls { get; set; }

    [ObservableProperty]
    public partial bool HasNoCalendar { get; set; }

    private IReadOnlyList<IReadOnlyList<DateOnly>> Weeks { get; set; } = [];

    public override void Refresh()
    {
        var project = this.Project;
        var days = project.Calendar.RehearsalDays();
        this.HasNoCalendar = days.Count == 0;
        this.Weeks = ProjectCalendar.Weeks(days);
        var keep = this.SelectedWindow;
        this.Windows.Clear();
        this.Windows.Add(Strings.Get("WholeCourse"));
        for (var i = 0; i < this.Weeks.Count; i++)
        {
            var week = this.Weeks[i];
            this.Windows.Add(Strings.Format("WeekFormat", i + 1, week[0].ToString("d MMM", Strings.Culture), week[^1].ToString("d MMM", Strings.Culture)));
        }

        this.SelectedWindow = Math.Clamp(keep, 0, this.Windows.Count - 1);

        var owed = OwedRehearsals.Compute(project);
        this.Overview.Clear();
        foreach (var piece in project.Pieces.OrderBy(p => p.Name, StringComparer.Create(Strings.Culture, ignoreCase: true)))
        {
            var scheduled = project.Days.Sum(d => d.SessionsOf(piece.Id));
            this.Overview.Add(new OverviewRow(new Chip(piece.Name, piece.Color), piece.TotalSessions, scheduled, owed[piece.Id]));
        }

        this.Days.Clear();
        foreach (var date in days)
        {
            var day = project.FindDay(date);
            this.Days.Add(new DayLockRow(
                date,
                date.ToString("ddd d MMM", Strings.Culture),
                Strings.Count("RehearsalsFormat", day?.Placements.Count ?? 0),
                day?.Locked ?? false,
                date < this.Services.Today,
                this.SetLock));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.cancel?.Cancel();
            this.cancel?.Dispose();
        }

        base.Dispose(disposing);
    }

    [RelayCommand]
    private async Task RunAsync()
    {
        var project = this.Project;
        var window = this.SelectedWindow <= 0 ? project.Calendar.RehearsalDays() : this.Weeks[this.SelectedWindow - 1];
        if (window.Count == 0)
        {
            await Dialogs.ShowAsync(Strings.Get("NoCalendarTitle"), Strings.Get("NoCalendarMessage"));
            return;
        }

        this.context = CourseRequestBuilder.Build(project, [.. window], this.Services.Today, SolverOptions.Default);
        this.cancel = new CancellationTokenSource();
        this.IsRunning = true;
        this.ClearPreview();
        this.ProgressValue = 0;
        this.ProgressText = Strings.Get("CourseStarting");
        var progress = new Progress<CoursePlanningProgress>(p =>
        {
            this.ProgressValue = 100.0 * p.DayChecksDone / Math.Max(1, p.DayChecksPlanned);
            this.ProgressText = Strings.Format("CourseProgressFormat", p.Day.ToString("ddd d MMM", Strings.Culture), Math.Min(p.Round, 11), p.DayChecksDone, p.DayChecksPlanned);
        });
        try
        {
            var request = this.context.Request;
            var token = this.cancel.Token;
            this.result = await Task.Run(() => CoursePlanner.Plan(request, progress, token), CancellationToken.None);
            this.ShowPreview(project, this.context, this.result);
        }
        finally
        {
            this.IsRunning = false;
            this.cancel.Dispose();
            this.cancel = null;
        }
    }

    [RelayCommand]
    private void Cancel() => this.cancel?.Cancel();

    [RelayCommand]
    private void Apply()
    {
        if (this.result is { } r && this.context is { } c)
        {
            this.Change(p => ScheduleApplier.ApplyCourse(p, r, c.PieceIds), refresh: true);
        }

        this.ClearPreview();
    }

    [RelayCommand]
    private void Discard() => this.ClearPreview();

    [RelayCommand]
    private async Task ExportAsync()
    {
        var project = this.Project;
        if (await FileDialogs.SaveAsync(project.Name + ".xlsx", Strings.Get("ExcelFileType"), ".xlsx") is not { } path)
        {
            return;
        }

        try
        {
            ExcelWriter.Write(path, ScheduleSheets.ForCourse(project, ExportText.Labels(), Strings.Culture));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.ShowAsync(Strings.Get("ExportFailedTitle"), e.Message);
        }
    }

    private void ShowPreview(Project project, CourseRequestContext requestContext, CoursePlanningResult planned)
    {
        this.ClearPreview();
        foreach (var day in planned.Days)
        {
            var slots = project.FrameFor(day.Date).Sessions();
            var lines = day.Plan.Placements
                .GroupBy(p => p.Session.Value)
                .OrderBy(g => g.Key)
                .Select(g => new SessionLine(slots[g.Key].Start.ToString("t", Strings.Culture), [.. g.Select(p => SuggestionViewModel.ChipFor(project, requestContext.PieceIds[p.Piece.Value]))]))
                .ToList();
            var summary = Strings.Format("CourseDaySummaryFormat", day.Plan.Placements.Count, day.Plan.WaitingGaps);
            this.Preview.Add(new CourseDayPreview(day.Date.ToString("dddd d MMMM", Strings.Culture), summary, lines));
        }

        foreach (var shortfall in planned.Shortfalls)
        {
            var name = project.FindPiece(requestContext.PieceIds[shortfall.Piece.Value])?.Name ?? "?";
            var reason = shortfall.Reason is { } r ? BottleneckText.Describe(r, project, requestContext.PlayerIds, requestContext.PieceIds) : string.Empty;
            this.Shortfalls.Add(Strings.Format("ShortfallFormat", name, shortfall.Missing, reason));
        }

        foreach (var id in requestContext.PiecesWithoutPlayers)
        {
            this.Shortfalls.Add(Strings.Format("NoPlayersFormat", project.FindPiece(id)?.Name));
        }

        if (planned.Cancelled)
        {
            this.Shortfalls.Insert(0, Strings.Get("CourseCancelled"));
        }

        this.HasPreview = this.Preview.Count > 0;
        this.HasShortfalls = this.Shortfalls.Count > 0;
        this.ProgressText = string.Empty;
    }

    private void ClearPreview()
    {
        this.Preview.Clear();
        this.Shortfalls.Clear();
        this.HasPreview = false;
        this.HasShortfalls = false;
    }

    private void SetLock(DayLockRow row) =>
        this.Change(p =>
        {
            var existing = p.FindDay(row.Date);
            var updated = (existing ?? DaySchedule.Empty(row.Date)) with { Locked = row.IsLocked };
            return p with { Days = existing is null ? [.. p.Days, updated] : [.. p.Days.Select(d => d.Date == row.Date ? updated : d)] };
        });
}
