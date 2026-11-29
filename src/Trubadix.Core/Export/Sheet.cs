namespace Trubadix.Core.Export;

public sealed record Sheet(string Name, IReadOnlyList<IReadOnlyList<SheetCell>> Rows, IReadOnlyList<int> ColumnWidths);
