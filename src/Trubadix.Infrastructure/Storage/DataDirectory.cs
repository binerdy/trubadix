namespace Trubadix.Infrastructure.Storage;

public static class DataDirectory
{
    public const string OverrideVariable = "TRUBADIX_DATA_DIR";

    // Kept apart from the program folder that Velopack replaces, so uninstalling never deletes settings or logs.
    public static string Resolve()
    {
        var overridden = Environment.GetEnvironmentVariable(OverrideVariable);
        var path = string.IsNullOrWhiteSpace(overridden)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Trubadix.Data")
            : overridden;
        Directory.CreateDirectory(path);
        return path;
    }
}
