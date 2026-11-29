using System.Globalization;
using Trubadix.Infrastructure.Storage;

namespace Trubadix.Infrastructure.Updates;

public sealed class UpdateScheduler(IUpdateSource source, TimeProvider time, string dataDirectory) : IAsyncDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(4);

    private readonly SemaphoreSlim gate = new(1, 1);
    private ITimer? timer;

    public Action<UpdateStatus>? OnChecked { get; set; }

    public string LogPath => Path.Combine(dataDirectory, "logs", "update.log");

    public UpdateStatus? Last { get; private set; }

    public void Start(Func<bool> includeNightly)
    {
        this.timer?.Dispose();
        this.timer = time.CreateTimer(_ => Task.Run(() => this.CheckAsync(includeNightly(), CancellationToken.None)), null, TimeSpan.Zero, Interval);
    }

    public async Task<UpdateStatus> CheckAsync(bool includeNightly, CancellationToken cancellationToken)
    {
        await this.gate.WaitAsync(cancellationToken);
        try
        {
            UpdateStatus status;
            try
            {
                var version = await source.PrepareAsync(includeNightly, cancellationToken);
                status = new UpdateStatus(time.GetUtcNow(), version, null);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                status = new UpdateStatus(time.GetUtcNow(), this.Last?.ReadyVersion, e.Message);
                this.Log(status.CheckedAt, e);
            }

            this.Last = status;
            this.OnChecked?.Invoke(status);
            return status;
        }
        finally
        {
            this.gate.Release();
        }
    }

    public void ApplyAndRestart() => source.ApplyAndRestart();

    public async ValueTask DisposeAsync()
    {
        if (this.timer is not null)
        {
            await this.timer.DisposeAsync();
        }

        this.gate.Dispose();
    }

    private void Log(DateTimeOffset at, Exception error)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(this.LogPath)!);
        var line = string.Create(CultureInfo.InvariantCulture, $"{at:u} {error.GetType().Name}: {error.Message}{Environment.NewLine}");
        File.AppendAllText(this.LogPath, line);
    }
}
