using System.Numerics;

namespace Trubadix.Core.Planning;

/// <summary>
/// Copies share the backing array: <see cref="Set"/>, <see cref="Clear"/>, <see cref="UnionWith"/> and
/// <see cref="ExceptWith"/> mutate in place, so only scratch sets owned by one search may be mutated.
/// </summary>
public readonly struct BitSet : IEquatable<BitSet>
{
    private readonly ulong[]? store;

    public BitSet(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        this.store = new ulong[Math.Max(1, (capacity + 63) >> 6)];
        this.Capacity = capacity;
    }

    private BitSet(ulong[] store, int capacity)
    {
        this.store = store;
        this.Capacity = capacity;
    }

    public int Capacity { get; }

    public bool IsEmpty
    {
        get
        {
            return this.Data().All(word => word == 0);
        }
    }

    public static bool operator ==(BitSet left, BitSet right) => left.Equals(right);

    public static bool operator !=(BitSet left, BitSet right) => !left.Equals(right);

    public static BitSet Of(int capacity, params IEnumerable<int> bits)
    {
        var set = new BitSet(capacity);
        foreach (var bit in bits)
        {
            set.Set(bit);
        }

        return set;
    }

    public void Set(int bit)
    {
        this.Check(bit);
        this.Data()[bit >> 6] |= 1UL << (bit & 63);
    }

    public void Clear(int bit)
    {
        this.Check(bit);
        this.Data()[bit >> 6] &= ~(1UL << (bit & 63));
    }

    public bool Contains(int bit)
    {
        this.Check(bit);
        return (this.Data()[bit >> 6] & (1UL << (bit & 63))) != 0;
    }

    public bool Intersects(in BitSet other)
    {
        var a = this.Data();
        var b = SameShape(this, other);
        for (var i = 0; i < a.Length; i++)
        {
            if ((a[i] & b[i]) != 0)
            {
                return true;
            }
        }

        return false;
    }

    public void UnionWith(in BitSet other)
    {
        var a = this.Data();
        var b = SameShape(this, other);
        for (var i = 0; i < a.Length; i++)
        {
            a[i] |= b[i];
        }
    }

    public void ExceptWith(in BitSet other)
    {
        var a = this.Data();
        var b = SameShape(this, other);
        for (var i = 0; i < a.Length; i++)
        {
            a[i] &= ~b[i];
        }
    }

    public void ClearAll() => Array.Clear(this.Data());

    public int PopCount()
    {
        var count = 0;
        foreach (var word in this.Data())
        {
            count += BitOperations.PopCount(word);
        }

        return count;
    }

    public IEnumerable<int> Bits()
    {
        var data = this.Data();
        for (var w = 0; w < data.Length; w++)
        {
            var word = data[w];
            while (word != 0)
            {
                var bit = BitOperations.TrailingZeroCount(word);
                yield return (w << 6) + bit;
                word &= word - 1;
            }
        }
    }

    public BitSet Clone() => new((ulong[])this.Data().Clone(), this.Capacity);

    public bool Equals(BitSet other) => this.Capacity == other.Capacity && this.Data().AsSpan().SequenceEqual(other.Data());

    public override bool Equals(object? obj) => obj is BitSet other && this.Equals(other);

    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var word in this.Data())
        {
            hash.Add(word);
        }

        return hash.ToHashCode();
    }

    private static ulong[] SameShape(in BitSet a, in BitSet b)
    {
        if (a.Capacity != b.Capacity)
        {
            throw new ArgumentException("Bit sets must have the same capacity.", nameof(b));
        }

        return b.Data();
    }

    private ulong[] Data() => this.store ?? throw new InvalidOperationException("default(BitSet) is not usable.");

    private void Check(int bit)
    {
        if ((uint)bit >= (uint)this.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(bit), bit, "Bit index outside the set's capacity.");
        }
    }
}
