namespace Trubadix.ApiTests;

internal sealed class SteppingClock : TimeProvider
{
    private DateTimeOffset now = new(2027, 7, 5, 8, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        this.now = this.now.AddSeconds(1);
        return this.now;
    }
}
