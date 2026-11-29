namespace Trubadix.Core.Colours;

public static class Contrast
{
    public const double MinimumRatio = 4.5;

    public static double Ratio(string foreground, string background)
    {
        var a = Oklab.RelativeLuminance(foreground);
        var b = Oklab.RelativeLuminance(background);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    public static string InkFor(string background)
    {
        var lab = Oklab.FromHex(background);
        var chroma = Math.Sqrt((lab.A * lab.A) + (lab.B * lab.B));
        var hue = Math.Atan2(lab.B, lab.A) * 180 / Math.PI;
        var inkChroma = chroma < 0.02 ? 0 : 0.06;
        var light = Ratio("#000000", background) >= Ratio("#ffffff", background);
        for (var step = 0; step <= 20; step++)
        {
            var lightness = light ? 0.40 - (step * 0.02) : 0.80 + (step * 0.01);
            var ink = Oklab.FromLch(lightness, inkChroma, hue + 180).ToHex();
            if (Ratio(ink, background) >= MinimumRatio)
            {
                return ink;
            }
        }

        return light ? "#000000" : "#ffffff";
    }
}
