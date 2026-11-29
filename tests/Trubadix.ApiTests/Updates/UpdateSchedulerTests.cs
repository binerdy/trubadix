using Trubadix.Infrastructure.Updates;

namespace Trubadix.ApiTests.Updates;

public sealed class UpdateSchedulerTests
{
    [Fact]
    public async Task AReadyUpdateIsReportedAndRemembered()
    {
        using var folder = new TempFolder();
        await using var scheduler = new UpdateScheduler(new FakeSource(() => "0.2.0"), new SteppingClock(), folder.Path);

        var status = await scheduler.CheckAsync(includeNightly: false, TestContext.Current.CancellationToken);

        Assert.Equal("0.2.0", status.ReadyVersion);
        Assert.Null(status.Error);
        Assert.Same(status, scheduler.Last);
    }

    [Fact]
    public async Task FailuresAreLoggedAndKeepTheReadyVersion()
    {
        using var folder = new TempFolder();
        var fail = false;
        var source = new FakeSource(() => fail ? throw new HttpRequestException("offline") : "0.2.0");
        await using var scheduler = new UpdateScheduler(source, new SteppingClock(), folder.Path);
        var reported = new List<string?>();
        scheduler.OnChecked = s => reported.Add(s.Error);

        await scheduler.CheckAsync(false, TestContext.Current.CancellationToken);
        fail = true;
        var status = await scheduler.CheckAsync(false, TestContext.Current.CancellationToken);

        Assert.Equal("offline", status.Error);
        Assert.Equal("0.2.0", status.ReadyVersion);
        Assert.Equal([null, "offline"], reported);
        Assert.Contains("HttpRequestException: offline", await File.ReadAllTextAsync(scheduler.LogPath, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    private sealed class FakeSource(Func<string?> next) : IUpdateSource
    {
        public Task<string?> PrepareAsync(bool includeNightly, CancellationToken cancellationToken) => Task.FromResult(next());

        public void ApplyAndRestart()
        {
        }
    }
}
