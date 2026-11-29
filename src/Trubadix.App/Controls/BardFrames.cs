namespace Trubadix.App.Controls;

internal static class BardFrames
{
    public const int Size = 24;

    private static readonly string[] Note =
    [
        "..NN",
        "..N.",
        "..N.",
        "NNN.",
        "NN..",
    ];

    public static IReadOnlyDictionary<char, string> Palette { get; } = new Dictionary<char, string>
    {
        ['K'] = "#3b2f2a",
        ['H'] = "#6fa36f",
        ['F'] = "#d9604f",
        ['S'] = "#f2c9a0",
        ['E'] = "#3b2f2a",
        ['R'] = "#e8a090",
        ['T'] = "#5b7fc4",
        ['G'] = "#e6c25a",
        ['L'] = "#a8743f",
        ['W'] = "#d9a868",
        ['P'] = "#7a5a8c",
        ['O'] = "#5a3d2b",
        ['N'] = "#3b2f2a",
    };

    public static IReadOnlyList<string[]> Frames { get; } =
    [
        Frame(hand: 12, notes: [(14, 8), (19, 3)]),
        Frame(hand: 14, notes: [(14, 6), (19, 1)]),
        Frame(hand: 12, notes: [(15, 4), (19, 8)]),
        Frame(hand: 14, notes: [(15, 2), (19, 6)]),
    ];

    private static string[] Frame(int hand, (int X, int Y)[] notes)
    {
        string[] body =
        [
            "........FF..............",
            ".......FF...............",
            "......FF................",
            "....HHHHHHH.............",
            "...HHHHHHHHH............",
            "..KKKKKKKKKKK...........",
            "....SSSSSSS.............",
            "....SESSSES.............",
            "....SSRSRSS.............",
            "....SSSSSSS.............",
            ".....SSSSS..............",
            "...TTTTTTTTT............",
            "..TTTTTTTTTTT...........",
            "..TTTLLLLTTTT...........",
            "..TTLWWWWLTTT...........",
            "..TLWWKKWWLLLLLLLK......",
            "..TLWWKKWWLT............",
            "..TTLWWWWLTT............",
            "..GGGLLLLGGG............",
            "...TTTTTTTTT............",
            "....PPP.PPP.............",
            "....PPP.PPP.............",
            "...OOOO.OOOO............",
            "........................",
        ];
        var rows = body.Select(r => r.ToCharArray()).ToArray();
        rows[hand][11] = 'S';
        rows[hand][12] = 'S';
        foreach (var (x, y) in notes)
        {
            for (var dy = 0; dy < Note.Length; dy++)
            {
                for (var dx = 0; dx < Note[dy].Length; dx++)
                {
                    if (Note[dy][dx] == 'N')
                    {
                        rows[y + dy][x + dx] = 'N';
                    }
                }
            }
        }

        return [.. rows.Select(r => new string(r))];
    }
}
