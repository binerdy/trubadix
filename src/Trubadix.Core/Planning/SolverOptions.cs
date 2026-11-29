namespace Trubadix.Core.Planning;

public sealed record SolverOptions(
    IReadOnlyList<int> Seeds,
    int MaxBacktrackStepsPerSeed = 150_000,
    int LocalSearchIterations = 400,
    int MaxSuggestions = 6)
{
    public static SolverOptions Default { get; } = new([.. Enumerable.Range(1, 24)]);

    public static SolverOptions Quick { get; } = new([.. Enumerable.Range(1, 4)]);

    public static SolverOptions ForAttempt(int attempt, int seedCount = 24) =>
        new([.. Enumerable.Range((attempt * 1000) + 1, seedCount)]);
}
