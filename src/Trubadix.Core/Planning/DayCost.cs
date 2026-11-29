using System.Numerics;

namespace Trubadix.Core.Planning;

internal sealed class DayCost
{
    private readonly DayModel model;
    private readonly ulong[] playerBits;
    private readonly bool[] roomUsed;

    public DayCost(DayModel model)
    {
        this.model = model;
        this.playerBits = new ulong[model.Request.PlayerCount];
        this.roomUsed = new bool[model.Sessions * model.Rooms];
    }

    public static (int WaitingGaps, int IdleSessions) GapsOf(ulong bits, int sessionCount)
    {
        if (bits == 0)
        {
            return (0, 0);
        }

        var span = 63 - BitOperations.LeadingZeroCount(bits) - BitOperations.TrailingZeroCount(bits) + 1;
        var rehearsals = BitOperations.PopCount(bits);
        return (span - rehearsals, sessionCount - rehearsals);
    }

    public Evaluation Evaluate(int[] unitSession)
    {
        var rooms = this.AssignRooms(unitSession);
        Array.Clear(this.playerBits);
        var placed = 0;
        ulong usedSessions = 0;
        for (var u = 0; u < unitSession.Length; u++)
        {
            var s = unitSession[u];
            if (s < 0)
            {
                continue;
            }

            placed++;
            usedSessions |= 1UL << s;
            foreach (var player in this.model.PiecePlayers[this.model.UnitPiece[u]])
            {
                this.playerBits[player] |= 1UL << s;
            }
        }

        var gaps = 0;
        var idle = 0;
        foreach (var bits in this.playerBits)
        {
            var (g, i) = GapsOf(bits, this.model.Sessions);
            gaps += g;
            idle += i;
        }

        var changes = this.CountChanges(unitSession, rooms);
        var values = new List<long>(this.model.CostOrder.Count + 1) { -placed };
        foreach (var goal in this.model.CostOrder)
        {
            values.Add(goal switch
            {
                PlanningGoal.FewestWaitingGaps => gaps,
                PlanningGoal.FewestIdleSessions => idle,
                PlanningGoal.FewestSessionsUsed => BitOperations.PopCount(usedSessions),
                PlanningGoal.MinimalChangesFromPrior => changes,
                PlanningGoal.PreferBackToBackRepeats => -this.AdjacentRepeats(unitSession),
                _ => 0,
            });
        }

        return new Evaluation(new ScheduleCost(values), rooms, gaps, BitOperations.PopCount(usedSessions), changes);
    }

    private int[] AssignRooms(int[] unitSession)
    {
        var rooms = new int[unitSession.Length];
        Array.Fill(rooms, -1);
        Array.Clear(this.roomUsed);
        for (var u = 0; u < unitSession.Length; u++)
        {
            if (unitSession[u] >= 0 && this.model.PinnedRoom[u] >= 0)
            {
                this.Take(u, unitSession[u], this.model.PinnedRoom[u], rooms);
            }
        }

        for (var u = 0; u < unitSession.Length; u++)
        {
            var s = unitSession[u];
            var prior = this.model.PriorRoom[u];
            if (s >= 0 && rooms[u] < 0 && this.model.PriorSession[u] == s && prior < this.model.Rooms && !this.roomUsed[(s * this.model.Rooms) + prior])
            {
                this.Take(u, s, prior, rooms);
            }
        }

        for (var u = 0; u < unitSession.Length; u++)
        {
            var s = unitSession[u];
            if (s < 0 || rooms[u] >= 0)
            {
                continue;
            }

            for (var r = 0; r < this.model.Rooms; r++)
            {
                if (!this.roomUsed[(s * this.model.Rooms) + r])
                {
                    this.Take(u, s, r, rooms);
                    break;
                }
            }
        }

        return rooms;
    }

    private void Take(int unit, int session, int room, int[] rooms)
    {
        rooms[unit] = room;
        this.roomUsed[(session * this.model.Rooms) + room] = true;
    }

    private int CountChanges(int[] unitSession, int[] rooms)
    {
        if (this.model.UnlockedPrior.Count == 0)
        {
            return 0;
        }

        var placed = new Dictionary<(int Piece, int Session, int Room), int>();
        for (var u = 0; u < unitSession.Length; u++)
        {
            if (unitSession[u] >= 0 && !this.model.IsPinned(u))
            {
                var key = (this.model.UnitPiece[u], unitSession[u], rooms[u]);
                placed[key] = placed.GetValueOrDefault(key) + 1;
            }
        }

        var changes = 0;
        foreach (var prior in this.model.UnlockedPrior)
        {
            var key = (prior.Piece.Value, prior.Session.Value, prior.Room.Value);
            if (placed.GetValueOrDefault(key) > 0)
            {
                placed[key]--;
            }
            else
            {
                changes++;
            }
        }

        return changes;
    }

    private int AdjacentRepeats(int[] unitSession)
    {
        var pairs = 0;
        var bySession = new HashSet<(int Piece, int Session)>();
        for (var u = 0; u < unitSession.Length; u++)
        {
            if (unitSession[u] >= 0)
            {
                bySession.Add((this.model.UnitPiece[u], unitSession[u]));
            }
        }

        foreach (var (piece, session) in bySession)
        {
            if (bySession.Contains((piece, session + 1)))
            {
                pairs++;
            }
        }

        return pairs;
    }

    internal sealed record Evaluation(ScheduleCost Cost, int[] Rooms, int WaitingGaps, int SessionsUsed, int Changes);
}
