using System.Buffers;
using System.Globalization;

namespace Trubadix.Core.Colours;

public readonly record struct Oklab(double L, double A, double B)
{
    private static readonly SearchValues<char> HexDigits = SearchValues.Create("0123456789abcdefABCDEF");

    public static Oklab FromLch(double lightness, double chroma, double hueDegrees)
    {
        var h = hueDegrees * Math.PI / 180;
        return new Oklab(lightness, chroma * Math.Cos(h), chroma * Math.Sin(h));
    }

    public static Oklab FromHex(string hex)
    {
        var (r, g, b) = ParseHex(hex);
        var lr = ToLinear(r);
        var lg = ToLinear(g);
        var lb = ToLinear(b);
        var l = Math.Cbrt((0.4122214708 * lr) + (0.5363325363 * lg) + (0.0514459929 * lb));
        var m = Math.Cbrt((0.2119034982 * lr) + (0.6806995451 * lg) + (0.1073969566 * lb));
        var s = Math.Cbrt((0.0883024619 * lr) + (0.2817188376 * lg) + (0.6299787005 * lb));
        return new Oklab(
            (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s),
            (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s),
            (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s));
    }

    public static double RelativeLuminance(string hex)
    {
        var (r, g, b) = ParseHex(hex);
        return (0.2126 * ToLinear(r)) + (0.7152 * ToLinear(g)) + (0.0722 * ToLinear(b));
    }

    public static bool IsHex(string? hex) =>
        hex is { Length: 7 } && hex[0] == '#' && !hex.AsSpan(1).ContainsAnyExcept(HexDigits);

    public double DistanceTo(Oklab other)
    {
        var dl = this.L - other.L;
        var da = this.A - other.A;
        var db = this.B - other.B;
        return Math.Sqrt((dl * dl) + (da * da) + (db * db));
    }

    public string ToHex()
    {
        var l = Math.Pow(this.L + (0.3963377774 * this.A) + (0.2158037573 * this.B), 3);
        var m = Math.Pow(this.L - (0.1055613458 * this.A) - (0.0638541728 * this.B), 3);
        var s = Math.Pow(this.L - (0.0894841775 * this.A) - (1.2914855480 * this.B), 3);
        var r = FromLinear((4.0767416621 * l) - (3.3077115913 * m) + (0.2309699292 * s));
        var g = FromLinear((-1.2684380046 * l) + (2.6097574011 * m) - (0.3413193965 * s));
        var b = FromLinear((-0.0041960863 * l) - (0.7034186147 * m) + (1.7076147010 * s));
        return string.Create(CultureInfo.InvariantCulture, $"#{ToByte(r):x2}{ToByte(g):x2}{ToByte(b):x2}");
    }

    private static (double R, double G, double B) ParseHex(string hex)
    {
        if (!IsHex(hex))
        {
            throw new FormatException($"'{hex}' is not a #rrggbb colour.");
        }

        var value = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (((value >> 16) & 255) / 255.0, ((value >> 8) & 255) / 255.0, (value & 255) / 255.0);
    }

    private static double ToLinear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    private static double FromLinear(double c)
    {
        c = Math.Clamp(c, 0, 1);
        return c <= 0.0031308 ? c * 12.92 : (1.055 * Math.Pow(c, 1 / 2.4)) - 0.055;
    }

    private static int ToByte(double c) => (int)Math.Round(c * 255, MidpointRounding.AwayFromZero);
}
