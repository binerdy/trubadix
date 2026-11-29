namespace Trubadix.Core.Projects;

public sealed record Instrument(string Id, string Code, string Label, string? Color)
{
    public static IReadOnlyList<Instrument> Defaults { get; } =
    [
        new("vl", "vl", "violin", null),
        new("vla", "vla", "viola", null),
        new("c", "c", "cello", null),
        new("db", "db", "double bass", null),
        new("h", "h", "harp", null),
        new("hsch", "hsch", "harpsichord", null),
        new("ob", "ob", "oboe", null),
        new("fl", "fl", "flute", null),
        new("cl", "cl", "clarinet", null),
    ];
}
