using Trubadix.Core.Planning;

namespace Trubadix.Core.Scheduling;

public sealed record DayRequestContext(
    DateOnly Date,
    DayPlanningRequest Request,
    IReadOnlyList<string> PieceIds,
    IReadOnlyList<string> CandidateIds,
    IReadOnlyList<string> PlayerIds,
    IReadOnlyList<string> PiecesWithoutPlayers,
    IReadOnlyList<string> ReleasedLocks);
