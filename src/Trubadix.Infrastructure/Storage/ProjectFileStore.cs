using System.Globalization;
using System.Text;
using Trubadix.Core.Projects;
using Trubadix.Infrastructure.ProjectFiles;

namespace Trubadix.Infrastructure.Storage;

public sealed class ProjectFileStore(TimeProvider time)
{
    public const string Extension = ".trubadix.json";
    public const string BackupFolder = ".trubadix-backups";
    public const int KeptBackups = 20;

    // Project files are copied between Windows and macOS, so names avoid what either system refuses, not only the local one.
    private const string UnsafeInFileNames = @"<>:""/\|?*";

    public static string FileNameFor(string projectName)
    {
        var safe = new string([.. projectName.Select(c => char.IsControl(c) || UnsafeInFileNames.Contains(c, StringComparison.Ordinal) ? '_' : c)]).Trim().TrimEnd('.');
        return (safe.Length == 0 ? "project" : safe) + Extension;
    }

    public static LoadResult Load(string path) => ProjectFileReader.Read(File.ReadAllText(path, Encoding.UTF8));

    public static IReadOnlyList<string> Backups(string path)
    {
        var folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, BackupFolder);
        return Directory.Exists(folder)
            ? [.. Directory.GetFiles(folder, BaseName(path) + "-*" + Extension).Order(StringComparer.Ordinal)]
            : [];
    }

    public void Save(string path, Project project)
    {
        var bytes = Encoding.UTF8.GetBytes(ProjectFileWriter.Write(project));
        if (File.Exists(path))
        {
            if (File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            {
                return;
            }

            this.Backup(path);
        }

        AtomicFile.Write(path, bytes);
    }

    private static string BaseName(string path)
    {
        var name = Path.GetFileName(path);
        return name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? name[..^Extension.Length] : Path.GetFileNameWithoutExtension(name);
    }

    private void Backup(string path)
    {
        var folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, BackupFolder);
        Directory.CreateDirectory(folder);
        var stamp = time.GetUtcNow().ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        File.Copy(path, Path.Combine(folder, $"{BaseName(path)}-{stamp}{Extension}"), overwrite: true);

        var backups = Backups(path);
        foreach (var file in backups.Take(Math.Max(0, backups.Count - KeptBackups)))
        {
            File.Delete(file);
        }
    }
}
