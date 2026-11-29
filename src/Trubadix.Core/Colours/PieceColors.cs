namespace Trubadix.Core.Colours;

public static class PieceColors
{
    private const int HueSteps = 12;

    private static readonly List<(string Hex, Oklab Lab)> Candidates = BuildCandidates();

    public static string Next(IEnumerable<string> existingColors)
    {
        var taken = existingColors.Where(Oklab.IsHex).Select(Oklab.FromHex).ToList();
        if (taken.Count == 0)
        {
            return Candidates[0].Hex;
        }

        var best = Candidates[0];
        var bestDistance = double.MinValue;
        foreach (var candidate in Candidates)
        {
            var nearest = taken.Min(t => t.DistanceTo(candidate.Lab));
            if (nearest > bestDistance + 1e-9)
            {
                best = candidate;
                bestDistance = nearest;
            }
        }

        return best.Hex;
    }

    public static IReadOnlyList<string> NextMany(IEnumerable<string> existingColors, int count)
    {
        var all = existingColors.ToList();
        var added = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var color = Next(all);
            all.Add(color);
            added.Add(color);
        }

        return added;
    }

    private static List<(string Hex, Oklab Lab)> BuildCandidates()
    {
        var list = new List<(string Hex, Oklab Lab)>(HueSteps * 2);
        AddLevel(list, lightness: 0.90, chroma: 0.065, hueOffset: 15);
        AddLevel(list, lightness: 0.83, chroma: 0.080, hueOffset: 30);
        return list;
    }

    private static void AddLevel(List<(string Hex, Oklab Lab)> list, double lightness, double chroma, double hueOffset)
    {
        for (var i = 0; i < HueSteps; i++)
        {
            var hex = Oklab.FromLch(lightness, chroma, hueOffset + (i * 360.0 / HueSteps)).ToHex();
            list.Add((hex, Oklab.FromHex(hex)));
        }
    }
}
