namespace Trubadix.Core.Planning;

internal sealed class SplitMix
{
    private ulong state;

    public SplitMix(int seed)
    {
        this.state = unchecked((uint)seed * 0x9E3779B97F4A7C15UL);
    }

    public ulong NextULong()
    {
        var z = this.state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public double NextDouble() => (this.NextULong() >> 11) * (1.0 / (1UL << 53));

    public int Next(int maxExclusive) => (int)(this.NextULong() % (ulong)maxExclusive);
}
