namespace Trubadix.Infrastructure.Storage;

internal static class AtomicFile
{
    public static void Write(string path, byte[] bytes)
    {
        var temporary = path + ".tmp";
        File.WriteAllBytes(temporary, bytes);
        Replace(temporary, path);
    }

    // Virus scanners, the search indexer and cloud sync clients briefly hold a file that was just written; the move is then refused.
    private static void Replace(string source, string target)
    {
        var attempt = 0;
        while (true)
        {
            try
            {
                File.Move(source, target, overwrite: true);
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && ++attempt < 10)
            {
                Thread.Sleep(20 * attempt);
            }
        }
    }
}
