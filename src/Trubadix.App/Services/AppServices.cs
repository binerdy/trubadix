using Microsoft.UI.Dispatching;
using Trubadix.Infrastructure.Storage;
using Trubadix.Infrastructure.Updates;

namespace Trubadix.App.Services;

public sealed partial class AppServices : ObservableObject
{
    public static readonly Uri Repository = new("https://github.com/binerdy/trubadix", UriKind.Absolute);

    private readonly DispatcherQueue dispatcher;
    private readonly SettingsStore settingsStore;

    public AppServices(DispatcherQueue dispatcher)
    {
        this.dispatcher = dispatcher;
        var dataDirectory = DataDirectory.Resolve();
        this.settingsStore = new SettingsStore(dataDirectory);
        this.Settings = this.settingsStore.Load();
        this.Session = new ProjectSession(new ProjectFileStore(TimeProvider.System));
        this.Updates = new UpdateScheduler(new VelopackUpdates(Repository), TimeProvider.System, dataDirectory)
        {
            OnChecked = status => this.dispatcher.TryEnqueue(() => this.OnUpdateChecked(status)),
        };
    }

    public ProjectSession Session { get; }

    public UpdateScheduler Updates { get; }

    public AppSettings Settings { get; private set; }

    public TimeProvider Time { get; } = TimeProvider.System;

    public DateOnly Today
    {
        get
        {
            var local = this.Time.GetUtcNow().ToLocalTime();
            return new DateOnly(local.Year, local.Month, local.Day);
        }
    }

    [ObservableProperty]
    public partial string UpdateMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsUpdateReady { get; set; }

    public void SaveSettings(AppSettings settings)
    {
        this.Settings = settings;
        this.settingsStore.Save(settings);
    }

    public void StartUpdateChecks() => this.Updates.Start(() => this.Settings.NightlyUpdates);

    private void OnUpdateChecked(UpdateStatus status)
    {
        this.SaveSettings(this.Settings with { LastUpdateCheck = status });
        this.IsUpdateReady = status.ReadyVersion is not null;
        this.UpdateMessage = status.ReadyVersion is { } version ? Strings.Format("UpdateReadyFormat", version) : string.Empty;
    }
}
