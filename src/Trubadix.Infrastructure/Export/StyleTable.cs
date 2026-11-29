using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Trubadix.Infrastructure.Export;

internal sealed class StyleTable
{
    private readonly List<(string? Fill, string? Ink, bool Bold)> styles = [(null, null, false)];

    public uint IndexOf(string? fill, string? ink, bool bold)
    {
        var key = (Normalize(fill), Normalize(ink), bold);
        var index = this.styles.IndexOf(key);
        if (index < 0)
        {
            this.styles.Add(key);
            index = this.styles.Count - 1;
        }

        return (uint)index;
    }

    public Stylesheet Build()
    {
        var fonts = new Fonts();
        var fills = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }));
        var formats = new CellFormats();
        foreach (var (fill, ink, bold) in this.styles)
        {
            var font = new Font();
            if (bold)
            {
                font.Append(new Bold());
            }

            if (ink is not null)
            {
                font.Append(new Color { Rgb = HexBinaryValue.FromString("FF" + ink) });
            }

            fonts.Append(font);
            var fillId = 0u;
            if (fill is not null)
            {
                fills.Append(new Fill(new PatternFill(new ForegroundColor { Rgb = HexBinaryValue.FromString("FF" + fill) }) { PatternType = PatternValues.Solid }));
                fillId = (uint)fills.ChildElements.Count - 1;
            }

            formats.Append(new CellFormat
            {
                FontId = (uint)fonts.ChildElements.Count - 1,
                FillId = fillId,
                BorderId = 0,
                ApplyFont = true,
                ApplyFill = fill is not null,
            });
        }

        return new Stylesheet(fonts, fills, new Borders(new Border()), formats);
    }

    private static string? Normalize(string? hex) => hex?.TrimStart('#').ToUpperInvariant();
}
