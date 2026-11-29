using Trubadix.Core.Projects;
using Trubadix.Infrastructure.ProjectFiles;
using Trubadix.Infrastructure.Storage;

namespace Trubadix.App.Services;

public sealed partial class ProjectSession : ObservableObject
{
    private readonly ProjectFileStore store;

    public ProjectSession(ProjectFileStore store)
    {
        this.store = store;
    }

    public event EventHandler? ProjectChanged;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProject))]
    public partial Project? Project { get; private set; }

    [ObservableProperty]
    public partial string? Path { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    public bool HasProject => this.Project is not null;

    public IReadOnlyList<LoadIssue> LastIssues { get; private set; } = [];

    public static string NewId() => Guid.NewGuid().ToString("N")[..10];

    public void New(string name)
    {
        this.Path = null;
        this.LastIssues = [];
        this.Set(Core.Projects.Project.Create(name), dirty: true);
    }

    public void Open(string path)
    {
        var result = ProjectFileStore.Load(path);
        this.LastIssues = result.Issues;
        this.Path = result.ImportedFromPrototype ? null : path;
        this.Set(result.Project, dirty: result.ImportedFromPrototype || result.Issues.Count > 0);
    }

    public void SaveTo(string path)
    {
        if (this.Project is null)
        {
            return;
        }

        this.store.Save(path, this.Project);
        this.Path = path;
        this.IsDirty = false;
    }

    public void Update(Func<Project, Project> change)
    {
        if (this.Project is null)
        {
            return;
        }

        var updated = change(this.Project);
        if (!ReferenceEquals(updated, this.Project))
        {
            this.Set(updated, dirty: true);
        }
    }

    private void Set(Project project, bool dirty)
    {
        this.Project = project;
        this.IsDirty = dirty;
        this.ProjectChanged?.Invoke(this, EventArgs.Empty);
    }
}
