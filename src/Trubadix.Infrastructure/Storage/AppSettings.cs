namespace Trubadix.Infrastructure.Storage;

public sealed record AppSettings
{
    private const int KeptRecentProjects = 10;

    public string? Language { get; init; }

    public bool NightlyUpdates { get; init; }

    public IReadOnlyList<string> RecentProjects { get; init; } = [];

    public IReadOnlyDictionary<string, int> TryAgainAttempts { get; init; } = new Dictionary<string, int>();

    public UpdateStatus? LastUpdateCheck { get; init; }

    public string? LastProject => this.RecentProjects.Count > 0 ? this.RecentProjects[0] : null;

    public AppSettings Opened(string projectPath) => this with
    {
        RecentProjects = [.. this.RecentProjects.Prepend(Path.GetFullPath(projectPath)).Distinct(StringComparer.OrdinalIgnoreCase).Take(KeptRecentProjects)],
    };

    public (AppSettings Settings, int Attempt) NextAttempt(string projectPath)
    {
        var key = Path.GetFullPath(projectPath);
        var attempt = this.TryAgainAttempts.GetValueOrDefault(key) + 1;
        var attempts = new Dictionary<string, int>(this.TryAgainAttempts, StringComparer.OrdinalIgnoreCase) { [key] = attempt };
        return (this with { TryAgainAttempts = attempts }, attempt);
    }
}
