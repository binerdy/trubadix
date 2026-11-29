namespace Trubadix.Infrastructure.Updates;

public interface IUpdateSource
{
    Task<string?> PrepareAsync(bool includeNightly, CancellationToken cancellationToken);

    void ApplyAndRestart();
}
