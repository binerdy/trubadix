namespace Trubadix.Infrastructure.Storage;

public sealed record UpdateStatus(DateTimeOffset CheckedAt, string? ReadyVersion, string? Error);
