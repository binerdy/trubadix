namespace Trubadix.Core.Export;

public sealed record SheetCell(string? Text, int? Number, string? Fill, string? Ink, bool Bold)
{
    public static SheetCell Empty { get; } = new(null, null, null, null, false);

    public static SheetCell Of(string? text, string? fill = null, bool bold = false) => new(text, null, fill, null, bold);

    public static SheetCell Of(int? number, string? fill = null) => new(null, number, fill, null, false);
}
