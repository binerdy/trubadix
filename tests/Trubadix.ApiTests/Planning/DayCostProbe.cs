using Trubadix.Core.Planning;

namespace Trubadix.ApiTests.Planning;

internal static class DayCostProbe
{
    public static (int Gaps, int Idle) Gaps(ulong bits, int sessions) => DayCost.GapsOf(bits, sessions);
}
