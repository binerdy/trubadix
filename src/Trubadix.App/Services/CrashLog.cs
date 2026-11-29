using System.Globalization;
using Trubadix.Infrastructure.Storage;

namespace Trubadix.App.Services;

public static class CrashLog
{
    public static void Write(Exception exception)
    {
        try
        {
            var folder = Path.Combine(DataDirectory.Resolve(), "logs");
            Directory.CreateDirectory(folder);
            var line = string.Create(CultureInfo.InvariantCulture, $"{TimeProvider.System.GetUtcNow():u} {exception}{Environment.NewLine}{Environment.NewLine}");
            File.AppendAllText(Path.Combine(folder, "crash.log"), line);
        }
        catch (IOException)
        {
            // Logging must never be the reason Trubadix fails.
        }
    }
}
