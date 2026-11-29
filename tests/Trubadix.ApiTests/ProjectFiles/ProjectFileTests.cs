using Trubadix.Core.Projects;
using Trubadix.Infrastructure.ProjectFiles;

namespace Trubadix.ApiTests.ProjectFiles;

public sealed class ProjectFileTests
{
    private const string PrototypeFile = """
        {
          "formatVersion": 1,
          "name": "Summer course",
          "settings": { "venues": 3, "sessionMinutes": 45, "morningSessions": 3, "afternoonSessions": 2 },
          "players": [ { "id": "a", "name": "Anna" }, { "id": "b", "name": "Ben" } ],
          "pieces": [
            { "id": "k1", "name": "Mozart", "playerIds": ["a", "b", "ghost"], "color": "#f5bcbc",
              "seats": { "a": { "instrumentId": "vl", "section": 1, "position": 1 }, "b": { "instrumentId": "vl", "section": 1, "position": 1 } } },
            { "id": "k2", "name": "Haydn", "playerIds": ["a"] }
          ],
          "sets": [
            { "id": "instruments", "name": "Instruments", "items": [ { "id": "vl", "code": "vl", "label": "violin" }, { "id": "c", "code": "c", "label": "chello" } ] },
            { "id": "x", "name": "Groups", "items": [] }
          ],
          "numberColors": { "1": "#fdd5d5", "x": "#000000" }
        }
        """;

    [Fact]
    public void PrototypeFileIsImportedIntoRelations()
    {
        var result = ProjectFileReader.Read(PrototypeFile);
        var project = result.Project;

        Assert.True(result.ImportedFromPrototype);
        Assert.Equal(3, project.DayTemplate.Rooms);
        Assert.Equal(45, project.DayTemplate.MorningMinutes);
        Assert.Equal(45, project.DayTemplate.AfternoonMinutes);
        Assert.Equal(5, project.DayTemplate.SessionCount);
        Assert.Equal(["vl", "c"], project.Instruments.Select(i => i.Id));
        Assert.Equal("cello", project.Instruments[1].Label);
        Assert.Equal([1], project.NumberColors.Select(c => c.Number));
        Assert.Equal(3, project.Assignments.Count);
        Assert.All(project.Pieces, p => Assert.Equal(1, p.TotalSessions));
    }

    [Fact]
    public void ImportReportsMissingPlayersAndSeatConflicts()
    {
        var result = ProjectFileReader.Read(PrototypeFile);

        Assert.Contains(result.Issues, i => i.Kind == LoadIssueKind.MissingReference && i.Subject.StartsWith("ghost", StringComparison.Ordinal));
        var conflict = Assert.Single(result.Issues, i => i.Kind == LoadIssueKind.SeatConflict);
        Assert.Equal("Ben", conflict.Subject);
        var ben = result.Project.Assignments.Single(a => a.PlayerId == "b");
        Assert.Null(ben.Position);
        Assert.Equal(1, result.Project.Assignments.Single(a => a.PlayerId == "a" && a.PieceId == "k1").Position);
    }

    [Fact]
    public void PiecesWithoutColourGetADistinctOne()
    {
        var project = ProjectFileReader.Read(PrototypeFile).Project;

        var haydn = project.Pieces.Single(p => p.Id == "k2");
        Assert.Matches("^#[0-9a-f]{6}$", haydn.Color);
        Assert.NotEqual(project.Pieces.Single(p => p.Id == "k1").Color, haydn.Color);
    }

    [Fact]
    public void SavingTwiceIsByteIdenticalAndRoundTrips()
    {
        var project = Samples.Course();

        var first = ProjectFileWriter.Write(project);
        var reread = ProjectFileReader.Read(first);
        var second = ProjectFileWriter.Write(reread.Project);

        Assert.Empty(reread.Issues);
        Assert.False(reread.ImportedFromPrototype);
        Assert.Equal(first, second);
    }

    [Fact]
    public void SessionsAndRoomsAreOneBasedInTheFile()
    {
        var course = Samples.Course();
        var mozart = course.Pieces[0].Id;
        var day = DaySchedule.Empty(new DateOnly(2027, 7, 5)) with { Placements = [new Placement(0, 0, mozart)], Pins = [new SessionPin(mozart, 0, null)] };
        var project = course with { Days = [day] };

        var json = ProjectFileWriter.Write(project);
        var reread = ProjectFileReader.Read(json).Project.Days.Single();

        Assert.Contains("\"session\": 1", json, StringComparison.Ordinal);
        Assert.Contains("\"room\": 1", json, StringComparison.Ordinal);
        Assert.Equal(new Placement(0, 0, mozart), reread.Placements.Single());
        Assert.Null(reread.Pins.Single().Room);
    }

    [Fact]
    public void NewerFormatIsRefused()
    {
        var ex = Assert.Throws<ProjectFileException>(() => ProjectFileReader.Read("""{ "formatVersion": 3, "name": "x" }"""));
        Assert.Contains("newer", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GarbageIsRefused()
    {
        Assert.Throws<ProjectFileException>(() => ProjectFileReader.Read("not json"));
        Assert.Throws<ProjectFileException>(() => ProjectFileReader.Read("""{ "formatVersion": 1, "name": "x" }"""));
    }
}
