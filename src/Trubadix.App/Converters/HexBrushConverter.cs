using Microsoft.UI;
using Microsoft.UI.Xaml.Data;
using Trubadix.Core.Colours;

namespace Trubadix.App.Converters;

public sealed partial class HexBrushConverter : IValueConverter
{
    public bool Ink { get; set; }

    public static SolidColorBrush? ToBrush(string? hex)
    {
        if (!Oklab.IsHex(hex))
        {
            return null;
        }

        var value = System.Convert.ToInt32(hex![1..], 16);
        return new SolidColorBrush(ColorHelper.FromArgb(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value));
    }

    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        var hex = value as string;
        if (!this.Ink)
        {
            return ToBrush(hex);
        }

        return Oklab.IsHex(hex) ? ToBrush(Contrast.InkFor(hex!)) : null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}
