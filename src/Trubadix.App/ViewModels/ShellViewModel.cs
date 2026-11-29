using System.Collections.ObjectModel;
using System.ComponentModel;
using Trubadix.App.Services;
using Trubadix.Infrastructure.ProjectFiles;
using Trubadix.Infrastructure.Storage;

namespace Trubadix.App.ViewModels;

public sealed partial class ShellViewModel : ObservableObject
{
    public ShellViewModel(AppServices services)
    {
        this.Services = services;
        this.Session.PropertyChanged += this.OnSessionChanged;
        this.RefreshRecent();
    }

    public AppServices Services { get; }

    public ProjectSession Session => this.Services.Session;

    public ObservableCollection<RecentProject> RecentProjects { get; } = [];

    public bool HasProject => this.Session.HasProject;

    public bool HasNoProject => !this.Session.HasProject;

    public bool HasRecent => this.RecentProjects.Count > 0;

    public string SaveLabel => this.Session.IsDirty ? Strings.Get("SaveDirty") : Strings.Get("Save");

    [ObservableProperty]
    public partial string LoadMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasLoadMessage { get; set; }

    public string ProjectName
    {
        get
        {
            return this.Session.Project?.Name ?? string.Empty;
        }

        set
        {
            if (this.Session.Project is not null && value != this.Session.Project.Name)
            {
                this.Session.Update(p => p with { Name = value });
            }
        }
    }

    public void ReopenLast()
    {
        if (this.Services.Settings.LastProject is { } last && File.Exists(last))
        {
            this.TryOpen(last);
        }
    }

    public async Task<bool> ConfirmDiscardAsync()
    {
        if (!this.Session.IsDirty)
        {
            return true;
        }

        var answer = await Dialogs.AskAsync(
            Strings.Get("UnsavedTitle"),
            Strings.Format("UnsavedMessage", this.ProjectName),
            Strings.Get("Save"),
            Strings.Get("Discard"),
            Strings.Get("Cancel"));
        return answer switch
        {
            ContentDialogResult.Primary => await this.SaveCoreAsync(saveAs: false),
            ContentDialogResult.Secondary => true,
            _ => false,
        };
    }

    [RelayCommand]
    private async Task NewProjectAsync()
    {
        if (await this.ConfirmDiscardAsync())
        {
            this.Session.New(Strings.Get("NewProjectName"));
            this.HasLoadMessage = false;
        }
    }

    [RelayCommand]
    private async Task OpenProjectAsync()
    {
        if (!await this.ConfirmDiscardAsync())
        {
            return;
        }

        if (await FileDialogs.OpenProjectAsync() is { } path)
        {
            this.TryOpen(path);
        }
    }

    [RelayCommand]
    private async Task OpenRecentAsync(RecentProject? recent)
    {
        if (recent is not null && await this.ConfirmDiscardAsync())
        {
            this.TryOpen(recent.Path);
        }
    }

    [RelayCommand]
    private Task<bool> SaveAsync() => this.SaveCoreAsync(saveAs: false);

    [RelayCommand]
    private Task<bool> SaveAsAsync() => this.SaveCoreAsync(saveAs: true);

    [RelayCommand]
    private void RestartForUpdate() => this.Services.Updates.ApplyAndRestart();

    private async Task<bool> SaveCoreAsync(bool saveAs)
    {
        if (this.Session.Project is not { } project)
        {
            return false;
        }

        var path = saveAs ? null : this.Session.Path;
        path ??= await FileDialogs.SaveAsync(ProjectFileStore.FileNameFor(project.Name), Strings.Get("ProjectFileType"), ProjectFileStore.Extension);
        if (path is null)
        {
            return false;
        }

        try
        {
            this.Session.SaveTo(path);
            this.Services.SaveSettings(this.Services.Settings.Opened(path));
            this.RefreshRecent();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.ShowAsync(Strings.Get("SaveFailedTitle"), e.Message);
            return false;
        }
    }

    private void TryOpen(string path)
    {
        try
        {
            this.Session.Open(path);
            if (this.Session.Path is { } opened)
            {
                this.Services.SaveSettings(this.Services.Settings.Opened(opened));
            }

            this.RefreshRecent();
            this.ShowIssues(this.Session.LastIssues, imported: this.Session.Path is null);
        }
        catch (Exception e) when (e is ProjectFileException or IOException or UnauthorizedAccessException)
        {
            this.LoadMessage = Strings.Format("OpenFailedFormat", Path.GetFileName(path), e.Message);
            this.HasLoadMessage = true;
        }
    }

    private void ShowIssues(IReadOnlyList<LoadIssue> issues, bool imported)
    {
        var parts = new List<string>();
        if (imported)
        {
            parts.Add(Strings.Get("ImportedPrototype"));
        }

        if (issues.Count > 0)
        {
            parts.Add(Strings.Format("LoadIssuesFormat", issues.Count, string.Join(", ", issues.Take(5).Select(i => i.Subject))));
        }

        this.LoadMessage = string.Join(" ", parts);
        this.HasLoadMessage = parts.Count > 0;
    }

    private void RefreshRecent()
    {
        this.RecentProjects.Clear();
        foreach (var path in this.Services.Settings.RecentProjects.Where(File.Exists))
        {
            this.RecentProjects.Add(new RecentProject(Path.GetFileName(path), path));
        }

        this.OnPropertyChanged(nameof(this.HasRecent));
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        this.OnPropertyChanged(nameof(this.HasProject));
        this.OnPropertyChanged(nameof(this.HasNoProject));
        this.OnPropertyChanged(nameof(this.SaveLabel));
        this.OnPropertyChanged(nameof(this.ProjectName));
    }
}
