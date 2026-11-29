namespace Trubadix.Core.Planning;

public sealed record DayPlanningRequest
{
    public DayPlanningRequest(
        int sessionCount,
        int roomCount,
        IReadOnlyList<int> sessionDurationMinutes,
        int playerCount,
        IReadOnlyList<PieceDemand> pieces,
        IReadOnlyList<BitSet> sessionUnavailablePlayers,
        IReadOnlyList<PinnedSlot> pins,
        IReadOnlyList<PriorAssignment> priorSchedule,
        IReadOnlyList<GoalPreference> goals,
        IReadOnlyList<PieceDemand> candidates,
        SolverOptions options)
    {
        if (sessionCount is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(sessionCount), sessionCount, "A day has 1 to 64 sessions.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(roomCount, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(playerCount);
        if (sessionDurationMinutes.Count != sessionCount || sessionUnavailablePlayers.Count != sessionCount)
        {
            throw new ArgumentException("Session durations and availability need one entry per session.", nameof(sessionDurationMinutes));
        }

        if (sessionUnavailablePlayers.Any(s => s.Capacity != playerCount))
        {
            throw new ArgumentException("Availability sets must cover every player.", nameof(sessionUnavailablePlayers));
        }

        for (var i = 0; i < pieces.Count; i++)
        {
            ValidatePiece(pieces[i], i, playerCount, nameof(pieces));
        }

        for (var i = 0; i < candidates.Count; i++)
        {
            ValidatePiece(candidates[i] with { SessionsNeeded = 1 }, i, playerCount, nameof(candidates));
        }

        ValidatePins(pins, pieces, sessionCount, roomCount);
        if (priorSchedule.Any(p => !InRange(p.Piece.Value, pieces.Count) || !InRange(p.Session.Value, sessionCount) || !InRange(p.Room.Value, roomCount)))
        {
            throw new ArgumentException("A prior placement refers to an unknown piece, session or room.", nameof(priorSchedule));
        }

        this.SessionCount = sessionCount;
        this.RoomCount = roomCount;
        this.SessionDurationMinutes = sessionDurationMinutes;
        this.PlayerCount = playerCount;
        this.Pieces = pieces;
        this.SessionUnavailablePlayers = sessionUnavailablePlayers;
        this.Pins = pins;
        this.PriorSchedule = priorSchedule;
        this.Goals = goals;
        this.Candidates = candidates;
        this.Options = options;
    }

    public int SessionCount { get; }

    public int RoomCount { get; }

    public IReadOnlyList<int> SessionDurationMinutes { get; }

    public int PlayerCount { get; }

    public IReadOnlyList<PieceDemand> Pieces { get; }

    public IReadOnlyList<BitSet> SessionUnavailablePlayers { get; }

    public IReadOnlyList<PinnedSlot> Pins { get; }

    public IReadOnlyList<PriorAssignment> PriorSchedule { get; }

    public IReadOnlyList<GoalPreference> Goals { get; }

    public IReadOnlyList<PieceDemand> Candidates { get; }

    public SolverOptions Options { get; }

    public bool IsRepair => this.PriorSchedule.Count > 0;

    private static void ValidatePiece(PieceDemand piece, int index, int playerCount, string parameter)
    {
        if (piece.Piece.Value != index)
        {
            throw new ArgumentException("Pieces must be indexed 0..N-1 in list order.", parameter);
        }

        if (piece.MaxPerDay < 1 || piece.SessionsNeeded < 1 || piece.SessionsNeeded > piece.MaxPerDay)
        {
            throw new ArgumentException($"'{piece.PieceId}' needs 1..MaxPerDay sessions on a day.", parameter);
        }

        if (piece.PlayerMask.Capacity != playerCount || piece.PlayerMask.IsEmpty)
        {
            throw new ArgumentException($"'{piece.PieceId}' has no players; it cannot be scheduled.", parameter);
        }
    }

    private static void ValidatePins(IReadOnlyList<PinnedSlot> pins, IReadOnlyList<PieceDemand> pieces, int sessionCount, int roomCount)
    {
        if (pins.Any(p => !InRange(p.Piece.Value, pieces.Count) || !InRange(p.Session.Value, sessionCount) || (p.Room is { } r && !InRange(r.Value, roomCount))))
        {
            throw new ArgumentException("A pin refers to an unknown piece, session or room.", nameof(pins));
        }

        if (pins.Where(p => p.Room is not null).GroupBy(p => (p.Session, p.Room)).Any(g => g.Count() > 1))
        {
            throw new ArgumentException("Two pins share one room in one session.", nameof(pins));
        }

        if (pins.GroupBy(p => p.Piece).Any(g => g.Count() > pieces[g.Key.Value].SessionsNeeded))
        {
            throw new ArgumentException("A piece has more pins than sessions needed.", nameof(pins));
        }
    }

    private static bool InRange(int value, int count) => value >= 0 && value < count;
}
