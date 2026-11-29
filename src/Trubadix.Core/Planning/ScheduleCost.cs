namespace Trubadix.Core.Planning;

public sealed class ScheduleCost : IComparable<ScheduleCost>, IEquatable<ScheduleCost>
{
    private readonly long[] items;

    public ScheduleCost(params IEnumerable<long> values)
    {
        this.items = [.. values];
    }

    public IReadOnlyList<long> Values => this.items;

    public static bool operator <(ScheduleCost? left, ScheduleCost? right) => Compare(left, right) < 0;

    public static bool operator >(ScheduleCost? left, ScheduleCost? right) => Compare(left, right) > 0;

    public static bool operator <=(ScheduleCost? left, ScheduleCost? right) => Compare(left, right) <= 0;

    public static bool operator >=(ScheduleCost? left, ScheduleCost? right) => Compare(left, right) >= 0;

    public static bool operator ==(ScheduleCost? left, ScheduleCost? right) => Compare(left, right) == 0;

    public static bool operator !=(ScheduleCost? left, ScheduleCost? right) => Compare(left, right) != 0;

    public int CompareTo(ScheduleCost? other)
    {
        if (other is null)
        {
            return 1;
        }

        var n = Math.Min(this.items.Length, other.items.Length);
        for (var i = 0; i < n; i++)
        {
            var c = this.items[i].CompareTo(other.items[i]);
            if (c != 0)
            {
                return c;
            }
        }

        return this.items.Length.CompareTo(other.items.Length);
    }

    public bool Equals(ScheduleCost? other) => this.CompareTo(other) == 0;

    public override bool Equals(object? obj) => obj is ScheduleCost other && this.Equals(other);

    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var v in this.items)
        {
            hash.Add(v);
        }

        return hash.ToHashCode();
    }

    public override string ToString() => "[" + string.Join(", ", this.items) + "]";

    private static int Compare(ScheduleCost? left, ScheduleCost? right)
    {
        if (left is null)
        {
            return right is null ? 0 : -1;
        }

        return left.CompareTo(right);
    }
}
