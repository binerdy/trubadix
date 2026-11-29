using Trubadix.App.Services;
using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public abstract partial class SectionViewModel : ObservableObject, IDisposable
{
    private bool suppressRefresh;

    protected SectionViewModel(AppServices services)
    {
        this.Services = services;
        this.Session.ProjectChanged += this.OnProjectChanged;
    }

    public AppServices Services { get; }

    public ProjectSession Session => this.Services.Session;

    protected Project Project => this.Session.Project ?? throw new InvalidOperationException("No project is open.");

    public void Dispose()
    {
        this.Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    public abstract void Refresh();

    protected void Change(Func<Project, Project> change, bool refresh = false)
    {
        this.suppressRefresh = !refresh;
        try
        {
            this.Session.Update(change);
        }
        finally
        {
            this.suppressRefresh = false;
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.Session.ProjectChanged -= this.OnProjectChanged;
        }
    }

    private void OnProjectChanged(object? sender, EventArgs e)
    {
        if (!this.suppressRefresh && this.Session.Project is not null)
        {
            this.Refresh();
        }
    }
}
