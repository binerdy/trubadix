namespace Trubadix.Core.Projects;

public static class NameList
{
    public static IReadOnlyList<string> Parse(string pasted, IEnumerable<string> existingNames)
    {
        var seen = new HashSet<string>(existingNames.Select(n => n.Trim()), StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        foreach (var line in pasted.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            var name = line.Trim();
            if (name.Length > 0 && seen.Add(name))
            {
                names.Add(name);
            }
        }

        return names;
    }
}
