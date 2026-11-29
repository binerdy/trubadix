namespace Trubadix.Core.Planning;

internal sealed class DayModel
{
    public DayModel(DayPlanningRequest request)
    {
        this.Request = request;
        this.Sessions = request.SessionCount;
        this.Rooms = request.RoomCount;
        this.PieceMask = [.. request.Pieces.Select(p => p.PlayerMask)];
        this.PiecePlayers = [.. request.Pieces.Select(p => p.PlayerMask.Bits().ToArray())];
        this.Blocked = [.. request.Pieces.Select(p => Enumerable.Range(0, this.Sessions).Select(s => request.SessionUnavailablePlayers[s].Intersects(p.PlayerMask)).ToArray())];
        this.ConflictDegree = [.. request.Pieces.Select(p => request.Pieces.Count(q => q.Piece != p.Piece && q.PlayerMask.Intersects(p.PlayerMask)))];
        this.SessionClass = ClassifySessions(request);

        var units = new List<int>();
        foreach (var piece in request.Pieces)
        {
            units.AddRange(Enumerable.Repeat(piece.Piece.Value, piece.SessionsNeeded));
        }

        this.UnitPiece = [.. units];
        this.PinnedSession = [.. Enumerable.Repeat(-1, units.Count)];
        this.PinnedRoom = [.. Enumerable.Repeat(-1, units.Count)];
        this.PriorSession = [.. Enumerable.Repeat(-1, units.Count)];
        this.PriorRoom = [.. Enumerable.Repeat(-1, units.Count)];
        this.ReleasedPins = this.AssignPins();
        this.UnlockedPrior = this.AssignPrior();
        this.CostOrder = BuildCostOrder(request);
        this.OrderMatters = this.CostOrder.Any(g => g is PlanningGoal.FewestWaitingGaps or PlanningGoal.PreferBackToBackRepeats or PlanningGoal.MinimalChangesFromPrior);
        this.FixedSession = [.. Enumerable.Range(0, this.Sessions).Select(s => this.PinnedSession.Contains(s))];
    }

    public DayPlanningRequest Request { get; }

    public int Sessions { get; }

    public int Rooms { get; }

    public int Units => this.UnitPiece.Length;

    public int[] UnitPiece { get; }

    public BitSet[] PieceMask { get; }

    public int[][] PiecePlayers { get; }

    public bool[][] Blocked { get; }

    public int[] ConflictDegree { get; }

    public int[] PinnedSession { get; }

    public int[] PinnedRoom { get; }

    public int[] PriorSession { get; }

    public int[] PriorRoom { get; }

    public bool[] FixedSession { get; }

    public long[] SessionClass { get; }

    public IReadOnlyList<PinnedSlot> ReleasedPins { get; }

    public List<PriorAssignment> UnlockedPrior { get; }

    public List<PlanningGoal> CostOrder { get; }

    public bool OrderMatters { get; }

    public bool IsPinned(int unit) => this.PinnedSession[unit] >= 0;

    public bool Fits(int unit, int session, int[] sessionCount, BitSet[] sessionPlayers)
    {
        var piece = this.UnitPiece[unit];
        return sessionCount[session] < this.Rooms
            && !this.Blocked[piece][session]
            && !sessionPlayers[session].Intersects(this.PieceMask[piece]);
    }

    private static long[] ClassifySessions(DayPlanningRequest request)
    {
        var classes = new long[request.SessionCount];
        for (var s = 0; s < request.SessionCount; s++)
        {
            classes[s] = HashCode.Combine(request.SessionDurationMinutes[s], request.SessionUnavailablePlayers[s].GetHashCode());
        }

        return classes;
    }

    private static List<PlanningGoal> BuildCostOrder(DayPlanningRequest request)
    {
        var order = new List<PlanningGoal>();
        if (request.IsRepair)
        {
            order.Add(PlanningGoal.MinimalChangesFromPrior);
        }

        order.AddRange(request.Goals.Where(g => g.Enabled).Select(g => g.Goal).Distinct().Where(g => !order.Contains(g)));

        return order;
    }

    private List<PinnedSlot> AssignPins()
    {
        var released = new List<PinnedSlot>();
        var count = new int[this.Sessions];
        var players = Enumerable.Range(0, this.Sessions).Select(_ => new BitSet(this.Request.PlayerCount)).ToArray();
        foreach (var pin in this.Request.Pins.OrderBy(p => p.Session.Value).ThenBy(p => p.Piece.Value))
        {
            var piece = pin.Piece.Value;
            var session = pin.Session.Value;
            var unit = Enumerable.Range(0, this.Units).FirstOrDefault(u => this.UnitPiece[u] == piece && this.PinnedSession[u] < 0, -1);
            if (unit < 0 || this.Blocked[piece][session] || count[session] >= this.Rooms || players[session].Intersects(this.PieceMask[piece]))
            {
                released.Add(pin);
                continue;
            }

            this.PinnedSession[unit] = session;
            this.PinnedRoom[unit] = pin.Room?.Value ?? -1;
            count[session]++;
            players[session].UnionWith(this.PieceMask[piece]);
        }

        return released;
    }

    private List<PriorAssignment> AssignPrior()
    {
        var unlocked = new List<PriorAssignment>();
        foreach (var prior in this.Request.PriorSchedule.OrderBy(p => p.Session.Value).ThenBy(p => p.Room.Value).ThenBy(p => p.Piece.Value))
        {
            var piece = prior.Piece.Value;
            var session = prior.Session.Value;
            var pinned = Enumerable.Range(0, this.Units)
                .FirstOrDefault(u => this.UnitPiece[u] == piece && this.PinnedSession[u] == session && this.PriorRoom[u] < 0, -1);
            if (pinned >= 0)
            {
                this.PriorSession[pinned] = session;
                this.PriorRoom[pinned] = prior.Room.Value;
                continue;
            }

            unlocked.Add(prior);
            var unit = Enumerable.Range(0, this.Units)
                .FirstOrDefault(u => this.UnitPiece[u] == piece && !this.IsPinned(u) && this.PriorSession[u] < 0, -1);
            if (unit >= 0 && !this.Blocked[piece][session])
            {
                this.PriorSession[unit] = session;
                this.PriorRoom[unit] = prior.Room.Value;
            }
        }

        return unlocked;
    }
}
