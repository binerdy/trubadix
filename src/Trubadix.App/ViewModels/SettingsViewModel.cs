using System.Collections.ObjectModel;
using System.Reflection;
using Trubadix.App.Services;
using Trubadix.Core.Colours;
using Trubadix.Core.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public sealed partial class SettingsViewModel : SectionViewModel
{
    private static readonly DayOfWeek[] WeekOrder =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    private bool loading;

    public SettingsViewModel(AppServices services)
        : base(services)
    {
        this.LanguageIndex = services.Settings.Language switch
        {
            Strings.English => 1,
            Strings.SwissGerman => 2,
            _ => 0,
        };
        this.NightlyUpdates = services.Settings.NightlyUpdates;
        this.Refresh();
    }

    public static string Version => Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    public ObservableCollection<WeekdayRow> Weekdays { get; } = [];

    public ObservableCollection<string> ExcludedDates { get; } = [];

    public ObservableCollection<GoalRow> DayGoals { get; } = [];

    public ObservableCollection<GoalRow> CourseGoals { get; } = [];

    public ObservableCollection<InstrumentRow> Instruments { get; } = [];

    public ObservableCollection<NumberColorRow> NumberColors { get; } = [];

    public IReadOnlyList<string> Palette { get; } = PieceColors.NextMany([], 24);

    public IReadOnlyList<string> Languages { get; } = [Strings.Get("LanguageSystem"), "English (UK)", "Deutsch (Schweiz)"];

    public string UpdateStatus
    {
        get
        {
            if (this.Services.Settings.LastUpdateCheck is not { } status)
            {
                return Strings.Get("NeverChecked");
            }

            var key = status.Error is null ? "LastCheckFormat" : "LastCheckFailedFormat";
            return Strings.Format(key, status.CheckedAt.ToLocalTime().ToString("g", Strings.Culture), status.Error);
        }
    }

    [ObservableProperty]
    public partial DateTimeOffset? StartDate { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? EndDate { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NewExcludedDate { get; set; }

    [ObservableProperty]
    public partial double Rooms { get; set; }

    [ObservableProperty]
    public partial TimeSpan Start { get; set; }

    [ObservableProperty]
    public partial double MorningSessions { get; set; }

    [ObservableProperty]
    public partial double MorningMinutes { get; set; }

    [ObservableProperty]
    public partial double LunchMinutes { get; set; }

    [ObservableProperty]
    public partial double AfternoonSessions { get; set; }

    [ObservableProperty]
    public partial double AfternoonMinutes { get; set; }

    [ObservableProperty]
    public partial int LanguageIndex { get; set; }

    [ObservableProperty]
    public partial bool NightlyUpdates { get; set; }

    [ObservableProperty]
    public partial string NewNumber { get; set; } = string.Empty;

    public override void Refresh()
    {
        var project = this.Project;
        this.loading = true;
        var calendar = project.Calendar;
        this.StartDate = ToOffset(calendar.Start);
        this.EndDate = ToOffset(calendar.End);
        this.Weekdays.Clear();
        foreach (var day in WeekOrder)
        {
            this.Weekdays.Add(new WeekdayRow(day, Strings.Culture.DateTimeFormat.GetAbbreviatedDayName(day), calendar.Weekdays.Contains(day), this.SaveCalendar));
        }

        this.ExcludedDates.Clear();
        foreach (var date in calendar.ExcludedDates.Order())
        {
            this.ExcludedDates.Add(date.ToString("d", Strings.Culture));
        }

        var frame = project.DayTemplate;
        this.Rooms = frame.Rooms;
        this.Start = frame.Start.ToTimeSpan();
        this.MorningSessions = frame.MorningSessions;
        this.MorningMinutes = frame.MorningMinutes;
        this.LunchMinutes = frame.LunchMinutes;
        this.AfternoonSessions = frame.AfternoonSessions;
        this.AfternoonMinutes = frame.AfternoonMinutes;

        this.DayGoals.Clear();
        foreach (var goal in project.Goals)
        {
            this.DayGoals.Add(new GoalRow(goal.Goal, Strings.Get("Goal" + goal.Goal), goal.Enabled, this.SaveGoals));
        }

        this.CourseGoals.Clear();
        foreach (var goal in project.CourseGoals)
        {
            this.CourseGoals.Add(new GoalRow(goal.Goal, Strings.Get("CourseGoal" + goal.Goal), goal.Enabled, this.SaveGoals));
        }

        this.Instruments.Clear();
        foreach (var instrument in project.Instruments)
        {
            this.Instruments.Add(new InstrumentRow(instrument.Id, instrument.Code, instrument.Label, instrument.Color, this.SaveInstruments));
        }

        this.NumberColors.Clear();
        foreach (var color in project.NumberColors.OrderBy(c => c.Number))
        {
            this.NumberColors.Add(new NumberColorRow(color.Number, color.Color, this.SaveNumberColors));
        }

        this.loading = false;
    }

    private static DateTimeOffset? ToOffset(DateOnly? date) =>
        date is { } d ? new DateTimeOffset(d.Year, d.Month, d.Day, 12, 0, 0, TimeSpan.Zero) : null;

    private static DateOnly? FromOffset(DateTimeOffset? value) =>
        value is { } v ? new DateOnly(v.Year, v.Month, v.Day) : null;

    private static int Whole(double value, int fallback, int minimum) =>
        double.IsNaN(value) || value < minimum ? fallback : (int)Math.Round(value);

    partial void OnStartDateChanged(DateTimeOffset? value) => this.SaveCalendar();

    partial void OnEndDateChanged(DateTimeOffset? value) => this.SaveCalendar();

    partial void OnRoomsChanged(double value) => this.SaveFrame();

    partial void OnStartChanged(TimeSpan value) => this.SaveFrame();

    partial void OnMorningSessionsChanged(double value) => this.SaveFrame();

    partial void OnMorningMinutesChanged(double value) => this.SaveFrame();

    partial void OnLunchMinutesChanged(double value) => this.SaveFrame();

    partial void OnAfternoonSessionsChanged(double value) => this.SaveFrame();

    partial void OnAfternoonMinutesChanged(double value) => this.SaveFrame();

    partial void OnLanguageIndexChanged(int value)
    {
        var language = value switch
        {
            1 => Strings.English,
            2 => Strings.SwissGerman,
            _ => null,
        };
        if (language != this.Services.Settings.Language)
        {
            this.Services.SaveSettings(this.Services.Settings with { Language = language });
        }
    }

    partial void OnNightlyUpdatesChanged(bool value)
    {
        if (value != this.Services.Settings.NightlyUpdates)
        {
            this.Services.SaveSettings(this.Services.Settings with { NightlyUpdates = value });
        }
    }

    [RelayCommand]
    private void AddExcludedDate()
    {
        if (this.NewExcludedDate is not { } d)
        {
            return;
        }

        var date = new DateOnly(d.Year, d.Month, d.Day);
        this.Change(p => p.Calendar.ExcludedDates.Contains(date) ? p : p with { Calendar = p.Calendar with { ExcludedDates = [.. p.Calendar.ExcludedDates, date] } }, refresh: true);
    }

    [RelayCommand]
    private void RemoveExcludedDate(string? text)
    {
        if (text is not null && DateOnly.TryParse(text, Strings.Culture, out var date))
        {
            this.Change(p => p with { Calendar = p.Calendar with { ExcludedDates = [.. p.Calendar.ExcludedDates.Where(x => x != date)] } }, refresh: true);
        }
    }

    [RelayCommand]
    private void MoveGoalUp(GoalRow? row) => this.Move(row, -1);

    [RelayCommand]
    private void MoveGoalDown(GoalRow? row) => this.Move(row, 1);

    [RelayCommand]
    private void AddInstrument()
    {
        var id = ProjectSession.NewId();
        this.Change(p => p with { Instruments = [.. p.Instruments, new Instrument(id, "new", Strings.Get("NewInstrument"), null)] }, refresh: true);
    }

    [RelayCommand]
    private void RemoveInstrument(InstrumentRow? row)
    {
        if (row is null)
        {
            return;
        }

        this.Change(
            p => p with
            {
                Instruments = [.. p.Instruments.Where(i => i.Id != row.Id)],
                Assignments = [.. p.Assignments.Select(a => a.InstrumentId == row.Id ? a with { InstrumentId = null } : a)],
            },
            refresh: true);
    }

    [RelayCommand]
    private void MoveInstrumentUp(InstrumentRow? row) => this.MoveInstrument(row, -1);

    [RelayCommand]
    private void MoveInstrumentDown(InstrumentRow? row) => this.MoveInstrument(row, 1);

    [RelayCommand]
    private void AddNumberColor()
    {
        if (!int.TryParse(this.NewNumber, out var number) || number < 1)
        {
            return;
        }

        this.NewNumber = string.Empty;
        var color = PieceColors.Next(this.Project.NumberColors.Select(c => c.Color));
        this.Change(p => p.NumberColors.Any(c => c.Number == number) ? p : p with { NumberColors = [.. p.NumberColors, new NumberColor(number, color)] }, refresh: true);
    }

    [RelayCommand]
    private void RemoveNumberColor(NumberColorRow? row)
    {
        if (row is not null)
        {
            this.Change(p => p with { NumberColors = [.. p.NumberColors.Where(c => c.Number != row.Number)] }, refresh: true);
        }
    }

    private void SaveCalendar()
    {
        if (this.loading)
        {
            return;
        }

        var weekdays = this.Weekdays.Where(w => w.IsOn).Select(w => w.Day).ToList();
        this.Change(p => p with { Calendar = p.Calendar with { Start = FromOffset(this.StartDate), End = FromOffset(this.EndDate), Weekdays = weekdays } });
    }

    private void SaveFrame()
    {
        if (this.loading)
        {
            return;
        }

        this.Change(p =>
        {
            var d = p.DayTemplate;
            return p with
            {
                DayTemplate = new DayFrame(
                    Whole(this.Rooms, d.Rooms, 1),
                    TimeOnly.FromTimeSpan(this.Start),
                    Whole(this.MorningSessions, d.MorningSessions, 0),
                    Whole(this.MorningMinutes, d.MorningMinutes, DayFrame.BreakMinutes + 5),
                    Whole(this.LunchMinutes, d.LunchMinutes, 0),
                    Whole(this.AfternoonSessions, d.AfternoonSessions, 0),
                    Whole(this.AfternoonMinutes, d.AfternoonMinutes, DayFrame.BreakMinutes + 5)),
            };
        });
    }

    private void SaveGoals()
    {
        if (this.loading)
        {
            return;
        }

        var day = this.DayGoals.Select(g => new GoalPreference((PlanningGoal)g.Goal, g.IsEnabled)).ToList();
        var course = this.CourseGoals.Select(g => new CourseGoalPreference((CourseGoal)g.Goal, g.IsEnabled)).ToList();
        this.Change(p => p with { Goals = day, CourseGoals = course });
    }

    private void Move(GoalRow? row, int direction)
    {
        if (row is null)
        {
            return;
        }

        var list = this.DayGoals.Contains(row) ? this.DayGoals : this.CourseGoals;
        var index = list.IndexOf(row);
        var target = index + direction;
        if (target >= 0 && target < list.Count)
        {
            list.Move(index, target);
            this.SaveGoals();
        }
    }

    private void SaveInstruments()
    {
        if (this.loading)
        {
            return;
        }

        var instruments = this.Instruments
            .Select(i => new Instrument(i.Id, i.Code.Trim(), i.Label.Trim(), Oklab.IsHex(i.Color) ? i.Color : null))
            .ToList();
        this.Change(p => p with { Instruments = instruments });
    }

    private void MoveInstrument(InstrumentRow? row, int direction)
    {
        if (row is null)
        {
            return;
        }

        var index = this.Instruments.IndexOf(row);
        var target = index + direction;
        if (target >= 0 && target < this.Instruments.Count)
        {
            this.Instruments.Move(index, target);
            this.SaveInstruments();
        }
    }

    private void SaveNumberColors()
    {
        if (this.loading)
        {
            return;
        }

        var colors = this.NumberColors.Where(c => Oklab.IsHex(c.Color)).Select(c => new NumberColor(c.Number, c.Color)).ToList();
        this.Change(p => p with { NumberColors = colors });
    }
}
