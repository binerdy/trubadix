namespace Trubadix.Core.Planning;

internal sealed class DayState
{
    private readonly DayModel model;

    public DayState(DayModel model)
    {
        this.model = model;
        this.UnitSession = [.. Enumerable.Repeat(-1, model.Units)];
        this.SessionCount = new int[model.Sessions];
        this.SessionPlayers = [.. Enumerable.Range(0, model.Sessions).Select(_ => new BitSet(model.Request.PlayerCount))];
    }

    public int[] UnitSession { get; }

    public int[] SessionCount { get; }

    public BitSet[] SessionPlayers { get; }

    public int Placed { get; private set; }

    public bool Fits(int unit, int session) => this.model.Fits(unit, session, this.SessionCount, this.SessionPlayers);

    public void Place(int unit, int session)
    {
        this.UnitSession[unit] = session;
        this.SessionCount[session]++;
        this.SessionPlayers[session].UnionWith(this.model.PieceMask[this.model.UnitPiece[unit]]);
        this.Placed++;
    }

    public void Remove(int unit)
    {
        var session = this.UnitSession[unit];
        if (session < 0)
        {
            return;
        }

        this.UnitSession[unit] = -1;
        this.SessionCount[session]--;
        this.SessionPlayers[session].ExceptWith(this.model.PieceMask[this.model.UnitPiece[unit]]);
        this.Placed--;
    }

    public void Load(int[] unitSession)
    {
        for (var u = 0; u < unitSession.Length; u++)
        {
            this.Remove(u);
        }

        for (var u = 0; u < unitSession.Length; u++)
        {
            if (unitSession[u] >= 0)
            {
                this.Place(u, unitSession[u]);
            }
        }
    }

    public int[] Snapshot() => (int[])this.UnitSession.Clone();
}
