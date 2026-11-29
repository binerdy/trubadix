using Trubadix.Core.Export;

namespace Trubadix.App.Services;

public static class ExportText
{
    public static ExportLabels Labels() => new(
        Strings.Get("ExportTime"),
        Strings.Get("ExportRoom"),
        Strings.Get("ExportPiece"),
        Strings.Get("ExportPlayer"),
        Strings.Get("ExportInstrument"),
        Strings.Get("ExportSection"),
        Strings.Get("ExportPosition"),
        Strings.Get("ExportActivity"),
        Strings.Get("ExportSession"),
        Strings.Get("ExportFreePlayers"),
        Strings.Get("ExportNoRehearsal"),
        Strings.Get("ExportUnscheduled"));
}
