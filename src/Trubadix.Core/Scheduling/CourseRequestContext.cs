using Trubadix.Core.Planning;

namespace Trubadix.Core.Scheduling;

public sealed record CourseRequestContext(
    CoursePlanningRequest Request,
    IReadOnlyList<string> PieceIds,
    IReadOnlyList<string> PlayerIds,
    IReadOnlyList<string> PiecesWithoutPlayers);
