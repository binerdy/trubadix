namespace Trubadix.ApiTests.Planning;

internal sealed class Lcg(int seed)
{
    private ulong state = (ulong)seed;

    public int Next(int min, int max) => min + (int)(this.NextULong() % (ulong)(max - min));

    public int Next() => (int)(this.NextULong() >> 33);

    private ulong NextULong()
    {
        this.state = unchecked((this.state * 6364136223846793005UL) + 1442695040888963407UL);
        return this.state;
    }
}
