using Trubadix.Core.Projects;

namespace Trubadix.ApiTests;

internal static class Samples
{
    public static Project Course()
    {
        var project = Project.Create("Summer course 2027") with
        {
            Calendar = ProjectCalendar.Empty with { Start = new DateOnly(2027, 7, 5), End = new DateOnly(2027, 7, 16), ExcludedDates = [new DateOnly(2027, 7, 12)] },
            NumberColors = [new NumberColor(1, "#fdd5d5")],
        };
        var ids = new Ids();
        project = ProjectEditing.AddPlayers(project, ["Anna", "Ben", "Clara"], ids.Next);
        project = ProjectEditing.AddPieces(project, ["Mozart", "Haydn"], ids.Next);
        project = ProjectEditing.Assign(project, project.Players[0].Id, project.Pieces[0].Id);
        project = ProjectEditing.Assign(project, project.Players[1].Id, project.Pieces[0].Id);
        project = ProjectEditing.Assign(project, project.Players[2].Id, project.Pieces[1].Id);
        project = ProjectEditing.SetSeat(project, project.Players[0].Id, project.Pieces[0].Id, "vl", 1, 1).Project;
        return project with
        {
            Changes =
            [
                new PlayerAbsence(new DateOnly(2027, 7, 6), project.Players[0].Id, [new TimeWindow(new TimeOnly(10, 50), new TimeOnly(14, 40))], "lesson"),
                new PieceCancellation(new DateOnly(2027, 7, 7), project.Pieces[1].Id),
            ],
            Days = [DaySchedule.Empty(new DateOnly(2027, 7, 5)) with { Override = new DayFrameOverride(3, null, null, null, null, null, null) }],
        };
    }

    public sealed class Ids
    {
        private int counter;

        public string Next() => "id" + (++this.counter).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
