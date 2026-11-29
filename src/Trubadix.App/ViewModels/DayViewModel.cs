using System.Collections.ObjectModel;
using System.Globalization;
using Trubadix.App.Services;
using Trubadix.Core.Export;
using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using Trubadix.Core.Scheduling;
using Trubadix.Infrastructure.Export;

namespace Trubadix.App.ViewModels;

public sealed partial class DayViewModel : SectionViewModel
{
    public DayViewModel(AppServices services)
        : base(services)
    {
        var days = this.Project.Calendar.RehearsalDays();
        var today = services.Today;
        this.Date = days.FirstOrDefault(d => d >= today, days.Count > 0 ? days[^1] : today);
        this.Refresh();
    }

    public ObservableCollection<PieceChoice> Choices { get; } = [];

    public ObservableCollection<SuggestionViewModel> Suggestions { get; } = [];

    public ObservableCollection<string> Messages { get; } = [];

    public ObservableCollection<SessionReview> Review { get; } = [];

    public ObservableCollection<TimelineRow> Timelines { get; } = [];

    public ObservableCollection<ProposalRow> Proposals { get; } = [];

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
    public partial bool IsLocked { get; set; }

    [ObservableProperty]
    public partial bool HasSchedule { get; set; }

    [ObservableProperty]
    public partial bool HasSuggestions { get; set; }

    [ObservableProperty]
    public partial bool HasMessages { get; set; }

    [ObservableProperty]
    public partial bool HasProposals { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string ScheduleSummary { get; set; } = string.Empty;

    private int Attempt { get; set; }

    private bool LoadingLock { get; set; }

    public override void Refresh()
    {
        var project = this.Project;
        var day = project.FindDay(this.Date);
        this.LoadingLock = true;
        this.IsLocked = day?.Locked ?? false;
        this.LoadingLock = false;
        this.HasSchedule = day is { Placements.Count: > 0 };
        var owed = OwedRehearsals.Compute(project);
        var selected = this.Choices.Where(c => c.IsSelected).ToDictionary(c => c.Id, c => c.Sessions, StringComparer.Ordinal);
        this.Choices.Clear();
        foreach (var piece in project.Pieces.OrderBy(p => p.Name, StringComparer.Create(Strings.Culture, ignoreCase: true)))
        {
            var players = project.Assignments.Count(a => a.PieceId == piece.Id);
            var choice = new PieceChoice(piece.Id, piece.Name, piece.Color, piece.MaxPerDay, Strings.Format("ChoiceDetailFormat", players, owed[piece.Id]));
            if (selected.TryGetValue(piece.Id, out var sessions))
            {
                choice.IsSelected = true;
                choice.Sessions = sessions;
            }

            this.Choices.Add(choice);
        }

        this.BuildReview();
    }

    private static string SeatLine(string name, Assignment seat, Dictionary<string, Instrument> instruments)
    {
        var parts = new List<string>();
        if (seat.InstrumentId is { } id && instruments.TryGetValue(id, out var instrument))
        {
            parts.Add(instrument.Code);
        }

        if (seat.Section is { } section)
        {
            parts.Add(seat.Position is { } position ? $"{section}.{position}" : section.ToString(CultureInfo.InvariantCulture));
        }
        else if (seat.Position is { } position)
        {
            parts.Add(position.ToString(CultureInfo.InvariantCulture));
        }

        return parts.Count == 0 ? name : $"{name} ({string.Join(' ', parts)})";
    }

    partial void OnDateChanged(DateOnly value)
    {
        this.OnPropertyChanged(nameof(this.PickerDate));
        this.ClearSuggestions();
        this.Proposals.Clear();
        this.HasProposals = false;
        if (this.Session.Project is not null)
        {
            this.Refresh();
        }
    }

    partial void OnIsLockedChanged(bool value)
    {
        if (!this.LoadingLock)
        {
            this.UpdateDay(d => d with { Locked = value }, refresh: true);
        }
    }

    [RelayCommand]
    private void PreviousDay() => this.Step(-1);

    [RelayCommand]
    private void NextDay() => this.Step(1);

    [RelayCommand]
    private void SelectAll()
    {
        foreach (var choice in this.Choices)
        {
            choice.IsSelected = true;
        }
    }

    [RelayCommand]
    private void SelectNone()
    {
        foreach (var choice in this.Choices)
        {
            choice.IsSelected = false;
        }
    }

    [RelayCommand]
    private Task ScheduleAsync() => this.RunAsync(repair: false, fresh: true);

    [RelayCommand]
    private Task TryAgainAsync() => this.RunAsync(repair: false, fresh: false);

    [RelayCommand]
    private Task RepairAsync() => this.RunAsync(repair: true, fresh: true);

    [RelayCommand]
    private void Use(SuggestionViewModel? suggestion)
    {
        if (suggestion is null)
        {
            return;
        }

        var chosen = suggestion.Additions.Where(a => a.IsChosen).ToList();
        var repaired = suggestion.Context.Request.IsRepair;
        this.Change(
            p =>
            {
                var updated = ScheduleApplier.ApplyDay(p, this.Date, suggestion.Plan, suggestion.Context.PieceIds);
                foreach (var addition in chosen)
                {
                    var day = updated.FindDay(this.Date)!;
                    var frame = updated.FrameFor(this.Date);
                    var room = Enumerable.Range(0, frame.Rooms).FirstOrDefault(r => day.Placements.All(x => x.Session != addition.Session || x.Room != r), -1);
                    if (room >= 0)
                    {
                        updated = ScheduleApplier.AcceptProposal(updated, new OwedProposal(addition.PieceId, this.Date, addition.Session, room));
                    }
                }

                return updated;
            },
            refresh: true);
        this.ClearSuggestions();
        if (repaired)
        {
            this.ShowProposals();
        }
    }

    [RelayCommand]
    private void Accept(ProposalRow? row)
    {
        if (row is null)
        {
            return;
        }

        this.Proposals.Remove(row);
        this.HasProposals = this.Proposals.Count > 0;
        this.Change(p => ScheduleApplier.AcceptProposal(p, row.Proposal), refresh: true);
    }

    [RelayCommand]
    private void Reject(ProposalRow? row)
    {
        if (row is not null)
        {
            this.Proposals.Remove(row);
            this.HasProposals = this.Proposals.Count > 0;
        }
    }

    [RelayCommand]
    private async Task ClearDayAsync()
    {
        if (await Dialogs.ConfirmAsync(Strings.Get("ClearDayTitle"), Strings.Format("ClearDayMessage", this.DateText), Strings.Get("ClearDayConfirm")))
        {
            this.UpdateDay(d => d with { Placements = [], Pins = [] }, refresh: true);
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        var project = this.Project;
        var name = $"{project.Name} {this.Date:yyyy-MM-dd}.xlsx";
        if (await FileDialogs.SaveAsync(name, Strings.Get("ExcelFileType"), ".xlsx") is not { } path)
        {
            return;
        }

        var sheet = ScheduleSheets.ForDay(project, this.Date, ExportText.Labels(), Strings.Culture);
        try
        {
            ExcelWriter.Write(path, [sheet]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.ShowAsync(Strings.Get("ExportFailedTitle"), e.Message);
        }
    }

    private void Step(int direction)
    {
        var days = this.Project.Calendar.RehearsalDays();
        var next = direction > 0 ? days.FirstOrDefault(d => d > this.Date) : days.LastOrDefault(d => d < this.Date);
        this.Date = next != default ? next : this.Date.AddDays(direction);
    }

    private async Task RunAsync(bool repair, bool fresh)
    {
        if (this.IsLocked)
        {
            await Dialogs.ShowAsync(Strings.Get("LockedDayTitle"), Strings.Get("LockedDayMessage"));
            return;
        }

        var selection = this.Choices.Where(c => c.IsSelected).ToDictionary(c => c.Id, c => (int)Math.Clamp(c.Sessions, 1, c.MaxPerDay), StringComparer.Ordinal);
        if (!repair && selection.Count == 0)
        {
            await Dialogs.ShowAsync(Strings.Get("NothingSelectedTitle"), Strings.Get("NothingSelectedMessage"));
            return;
        }

        this.Attempt = fresh ? 0 : this.Attempt + 1;
        var project = this.Project;
        DayRequestContext context;
        try
        {
            context = DayRequestBuilder.Build(project, this.Date, selection, repair, SolverOptions.ForAttempt(this.Attempt));
        }
        catch (LockedDayException)
        {
            await Dialogs.ShowAsync(Strings.Get("LockedDayTitle"), Strings.Get("LockedDayMessage"));
            return;
        }

        this.IsBusy = true;
        try
        {
            var result = await Task.Run(() => DaySolver.Solve(context.Request));
            this.ShowResult(project, context, result);
        }
        finally
        {
            this.IsBusy = false;
        }
    }

    private void ShowResult(Project project, DayRequestContext context, DayPlanningResult result)
    {
        this.ClearSuggestions();
        var number = 1;
        foreach (var plan in result.Suggestions)
        {
            this.Suggestions.Add(new SuggestionViewModel(number++, plan, context, project));
        }

        foreach (var bottleneck in result.Bottlenecks)
        {
            this.Messages.Add(BottleneckText.Describe(bottleneck, project, context.PlayerIds, context.PieceIds));
        }

        foreach (var id in context.PiecesWithoutPlayers)
        {
            this.Messages.Add(Strings.Format("NoPlayersFormat", project.FindPiece(id)?.Name));
        }

        foreach (var id in context.ReleasedLocks)
        {
            this.Messages.Add(Strings.Format("LockReleasedCancelledFormat", project.FindPiece(id)?.Name));
        }

        foreach (var pin in result.ReleasedPins)
        {
            this.Messages.Add(Strings.Format("LockReleasedAbsenceFormat", project.FindPiece(context.PieceIds[pin.Piece.Value])?.Name));
        }

        this.HasSuggestions = this.Suggestions.Count > 0;
        this.HasMessages = this.Messages.Count > 0;
    }

    private void ShowProposals()
    {
        this.Proposals.Clear();
        var project = this.Project;
        foreach (var proposal in OwedRehearsals.Propose(project, this.Date))
        {
            var slot = project.FrameFor(proposal.Date).Sessions()[proposal.Session];
            var where = Strings.Format("ProposalWhereFormat", proposal.Date.ToString("ddd d MMM", Strings.Culture), slot.Start.ToString("t", Strings.Culture), proposal.Room + 1);
            this.Proposals.Add(new ProposalRow(proposal, SuggestionViewModel.ChipFor(project, proposal.PieceId), where));
        }

        this.HasProposals = this.Proposals.Count > 0;
    }

    private void ClearSuggestions()
    {
        this.Suggestions.Clear();
        this.Messages.Clear();
        this.HasSuggestions = false;
        this.HasMessages = false;
    }

    private void BuildReview()
    {
        this.Review.Clear();
        this.Timelines.Clear();
        var project = this.Project;
        var day = project.FindDay(this.Date);
        if (day is null || day.Placements.Count == 0)
        {
            this.ScheduleSummary = string.Empty;
            return;
        }

        var frame = project.FrameFor(this.Date);
        var slots = frame.Sessions();
        var flagged = ScheduleApplier.FlaggedActivities(project, this.Date).ToHashSet();
        var names = project.Players.ToDictionary(p => p.Id, p => p.Name, StringComparer.Ordinal);
        var instruments = project.Instruments.ToDictionary(i => i.Id, StringComparer.Ordinal);
        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        for (var s = 0; s < slots.Count; s++)
        {
            var session = s;
            var rooms = new List<RoomCard>();
            foreach (var placement in day.Placements.Where(p => p.Session == session).OrderBy(p => p.Room))
            {
                var seats = project.Assignments.Where(a => a.PieceId == placement.PieceId && names.ContainsKey(a.PlayerId)).ToList();
                var lines = seats
                    .OrderBy(a => a.InstrumentId is { } i ? project.Instruments.ToList().FindIndex(x => x.Id == i) : int.MaxValue)
                    .ThenBy(a => a.Section ?? int.MaxValue)
                    .ThenBy(a => a.Position ?? int.MaxValue)
                    .ThenBy(a => names[a.PlayerId], culture)
                    .Select(a => SeatLine(names[a.PlayerId], a, instruments))
                    .ToList();
                var missing = seats.Count(a => a.InstrumentId is null || a.Position is null);
                var pinned = day.Pins.Any(p => p.PieceId == placement.PieceId && p.Session == session);
                rooms.Add(new RoomCard(session, placement.Room, placement.PieceId, SuggestionViewModel.ChipFor(project, placement.PieceId), lines, missing, pinned, frame.Rooms, this.MoveRoom, this.PinRoom));
            }

            var busy = day.Placements.Where(p => p.Session == session).SelectMany(p => project.PlayersOf(p.PieceId)).ToHashSet(StringComparer.Ordinal);
            var notes = day.Activities.Where(a => a.Session == session).ToDictionary(a => a.PlayerId, a => a.Text, StringComparer.Ordinal);
            var free = project.Players
                .Where(p => !busy.Contains(p.Id))
                .OrderBy(p => p.Name, culture)
                .Select(p => new FreePlayerRow(session, p.Id, p.Name, notes.GetValueOrDefault(p.Id, string.Empty), this.SetActivity))
                .ToList();
            var flaggedNotes = flagged.Where(a => a.Session == session).Select(a => Strings.Format("FlaggedNoteFormat", names.GetValueOrDefault(a.PlayerId), a.Text)).ToList();
            var title = Strings.Format("SessionTitleFormat", s + 1, slots[s].Start.ToString("t", Strings.Culture), slots[s].End.ToString("t", Strings.Culture));
            this.Review.Add(new SessionReview(title, rooms, free, flaggedNotes));
        }

        this.BuildTimelines(project, day, slots.Count, culture);
        this.ScheduleSummary = Strings.Format("ScheduleSummaryFormat", day.Placements.Count, day.Placements.Select(p => p.Session).Distinct().Count());
    }

    private void BuildTimelines(Project project, DaySchedule day, int sessions, StringComparer culture)
    {
        foreach (var player in project.Players.OrderBy(p => p.Name, culture))
        {
            var playing = new string?[sessions];
            var tips = new string[sessions];
            foreach (var placement in day.Placements.Where(p => project.PlayersOf(p.PieceId).Contains(player.Id)))
            {
                if (placement.Session < sessions)
                {
                    var piece = project.FindPiece(placement.PieceId);
                    playing[placement.Session] = piece?.Color;
                    tips[placement.Session] = piece?.Name ?? string.Empty;
                }
            }

            var used = Enumerable.Range(0, sessions).Where(s => tips[s] is not null).ToList();
            if (used.Count == 0)
            {
                continue;
            }

            var gaps = 0;
            var cells = Enumerable.Range(0, sessions).Select(s =>
            {
                var gap = tips[s] is null && s > used[0] && s < used[^1];
                gaps += gap ? 1 : 0;
                return new TimelineCell(playing[s], gap, tips[s] ?? (gap ? Strings.Get("Waiting") : string.Empty));
            }).ToList();
            this.Timelines.Add(new TimelineRow(player.Name, cells, gaps == 0 ? string.Empty : Strings.Count("WaitingGapsFormat", gaps)));
        }
    }

    private void MoveRoom(RoomCard card, int target)
    {
        this.UpdateDay(
            d =>
            {
                var placements = d.Placements.Select(p =>
                {
                    if (p.Session != card.Session)
                    {
                        return p;
                    }

                    if (p.Room == card.Room && p.PieceId == card.PieceId)
                    {
                        return p with { Room = target };
                    }

                    return p.Room == target ? p with { Room = card.Room } : p;
                }).ToList();
                var pins = d.Pins.Select(p => p.Session == card.Session && p.PieceId == card.PieceId && p.Room is not null ? p with { Room = target } : p).ToList();
                return d with { Placements = placements, Pins = pins };
            },
            refresh: true);
    }

    private void PinRoom(RoomCard card, bool pinned) =>
        this.UpdateDay(
            d => pinned
                ? d with { Pins = [.. d.Pins, new SessionPin(card.PieceId, card.Session, card.Room)] }
                : d with { Pins = [.. d.Pins.Where(p => p.PieceId != card.PieceId || p.Session != card.Session)] });

    private void SetActivity(FreePlayerRow row) =>
        this.UpdateDay(d =>
        {
            var others = d.Activities.Where(a => a.Session != row.Session || a.PlayerId != row.PlayerId);
            return d with { Activities = string.IsNullOrWhiteSpace(row.Activity) ? [.. others] : [.. others, new Activity(row.Session, row.PlayerId, row.Activity.Trim())] };
        });

    private void UpdateDay(Func<DaySchedule, DaySchedule> change, bool refresh = false)
    {
        var date = this.Date;
        this.Change(
            p =>
            {
                var existing = p.FindDay(date);
                var updated = change(existing ?? DaySchedule.Empty(date));
                return p with { Days = existing is null ? [.. p.Days, updated] : [.. p.Days.Select(d => d.Date == date ? updated : d)] };
            },
            refresh);
    }
}
