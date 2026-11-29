using Trubadix.ApiTests.Planning;
using Trubadix.Core.Projects;

namespace Trubadix.ApiTests.Scheduling;

internal static class CourseSample
{
    public static readonly DateOnly Monday = new(2027, 7, 5);

    public static Project Build(int players = 40, int pieces = 16, int seed = 3)
    {
        var ids = new Samples.Ids();
        var project = Project.Create("Course") with
        {
            Calendar = ProjectCalendar.Empty with { Start = Monday, End = Monday.AddDays(11) },
        };
        project = ProjectEditing.AddPlayers(project, Enumerable.Range(1, players).Select(i => "Player " + i), ids.Next);
        project = ProjectEditing.AddPieces(project, Enumerable.Range(1, pieces).Select(i => "Piece " + i), ids.Next);
        var random = new Lcg(seed);
        var list = new List<Piece>();
        foreach (var piece in project.Pieces)
        {
            var size = random.Next(3, 8);
            foreach (var player in project.Players.OrderBy(_ => random.Next()).Take(size))
            {
                project = ProjectEditing.Assign(project, player.Id, piece.Id);
            }

            list.Add(piece with { TotalSessions = random.Next(3, 7), MaxPerDay = random.Next(1, 3) });
        }

        return project with { Pieces = list };
    }

    public static IReadOnlyList<DateOnly> Days(Project project) => project.Calendar.RehearsalDays();
}
