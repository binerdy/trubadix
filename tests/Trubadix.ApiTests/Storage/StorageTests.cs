using Trubadix.Infrastructure.Storage;

namespace Trubadix.ApiTests.Storage;

public sealed class StorageTests
{
    [Fact]
    public void SavingKeepsTheLastTwentyVersionsAsBackups()
    {
        using var folder = new TempFolder();
        var path = folder.File("Summer.trubadix.json");
        var store = new ProjectFileStore(new SteppingClock());
        var project = Samples.Course();

        for (var i = 0; i < 25; i++)
        {
            store.Save(path, project with { Name = "Summer " + i });
        }

        Assert.Equal(ProjectFileStore.KeptBackups, ProjectFileStore.Backups(path).Count);
        Assert.Equal("Summer 24", ProjectFileStore.Load(path).Project.Name);
        Assert.Empty(Directory.GetFiles(folder.Path, "*.tmp"));
    }

    [Fact]
    public void AnUnchangedSaveWritesNothing()
    {
        using var folder = new TempFolder();
        var path = folder.File("Summer.trubadix.json");
        var store = new ProjectFileStore(new SteppingClock());
        var project = Samples.Course();

        store.Save(path, project);
        var written = File.GetLastWriteTimeUtc(path);
        store.Save(path, project);

        Assert.Empty(ProjectFileStore.Backups(path));
        Assert.Equal(written, File.GetLastWriteTimeUtc(path));
    }

    [Theory]
    [InlineData("Summer course", "Summer course.trubadix.json")]
    [InlineData("a/b:c", "a_b_c.trubadix.json")]
    [InlineData("Proben <Sommer>?", "Proben _Sommer__.trubadix.json")]
    [InlineData("   ", "project.trubadix.json")]
    public void FileNamesAreSafe(string projectName, string expected)
    {
        var name = ProjectFileStore.FileNameFor(projectName);

        Assert.Equal(expected, name);
    }

    [Fact]
    public void SettingsRoundTripAndSurviveCorruption()
    {
        using var folder = new TempFolder();
        var store = new SettingsStore(folder.Path);
        var project = folder.File("a.trubadix.json");
        var (settings, first) = new AppSettings().Opened(project).NextAttempt(project);
        var (_, second) = settings.NextAttempt(project);

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(1, first);
        Assert.Equal(2, second);
        Assert.Equal(Path.GetFullPath(project), loaded.LastProject);
        Assert.Equal(1, loaded.TryAgainAttempts[Path.GetFullPath(project)]);

        File.WriteAllText(Path.Combine(folder.Path, "settings.json"), "{ broken");
        Assert.Null(store.Load().LastProject);
    }
}
