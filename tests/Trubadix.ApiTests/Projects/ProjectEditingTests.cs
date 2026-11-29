using Trubadix.Core.Colours;
using Trubadix.Core.Projects;

namespace Trubadix.ApiTests.Projects;

public sealed class ProjectEditingTests
{
    [Fact]
    public void PastedNamesAreTrimmedAndDeduplicatedCaseInsensitively()
    {
        var names = NameList.Parse(" Anna \r\nanna\n\nBen\tClara\n", ["clara"]);

        Assert.Equal(["Anna", "Ben"], names);
    }

    [Fact]
    public void RemovingAPlayerRemovesEverythingAttached()
    {
        var project = Samples.Course();
        var anna = project.Players[0].Id;
        project = project with { Days = [DaySchedule.Empty(new DateOnly(2027, 7, 5)) with { Activities = [new Activity(0, anna, "self study")] }] };

        var result = ProjectEditing.RemovePlayer(project, anna);

        Assert.DoesNotContain(result.Assignments, a => a.PlayerId == anna);
        Assert.DoesNotContain(result.Changes, c => c is PlayerAbsence a && a.PlayerId == anna);
        Assert.Empty(result.Days.Single().Activities);
    }

    [Fact]
    public void RemovingAPieceRemovesPlacementsLocksAndCancellations()
    {
        var project = Samples.Course();
        var haydn = project.Pieces[1].Id;
        var day = DaySchedule.Empty(new DateOnly(2027, 7, 5)) with
        {
            PinnedPieceIds = [haydn],
            Pins = [new SessionPin(haydn, 0, 0)],
            Placements = [new Placement(0, 0, haydn)],
        };

        var result = ProjectEditing.RemovePiece(project with { Days = [day] }, haydn);

        Assert.DoesNotContain(result.Assignments, a => a.PieceId == haydn);
        Assert.DoesNotContain(result.Changes, c => c is PieceCancellation);
        var d = result.Days.Single();
        Assert.Empty(d.PinnedPieceIds);
        Assert.Empty(d.Pins);
        Assert.Empty(d.Placements);
    }

    [Fact]
    public void AFullSeatMayNotBeTakenTwiceButPartialSeatsNeverConflict()
    {
        var project = Samples.Course();
        var mozart = project.Pieces[0].Id;
        var ben = project.Players[1].Id;

        var clash = ProjectEditing.SetSeat(project, ben, mozart, "vl", 1, 1);
        var otherSection = ProjectEditing.SetSeat(project, ben, mozart, "vl", 2, 1);
        var partial = ProjectEditing.SetSeat(project, ben, mozart, "vl", null, 1);

        Assert.False(clash.Saved);
        Assert.Equal(project.Players[0].Id, clash.ConflictingPlayerId);
        Assert.True(otherSection.Saved);
        Assert.True(partial.Saved);
    }

    [Fact]
    public void NewPiecesGetDistinctColoursDeterministically()
    {
        var first = PieceColors.NextMany([], 30);
        var second = PieceColors.NextMany([], 30);

        Assert.Equal(first, second);
        Assert.Equal(24, first.Take(24).Distinct().Count());
        Assert.All(first, c => Assert.True(Contrast.Ratio(Contrast.InkFor(c), c) >= Contrast.MinimumRatio));
    }

    [Fact]
    public void UserChosenColoursAreAvoided()
    {
        var taken = PieceColors.NextMany([], 3);

        var next = PieceColors.Next(taken);

        Assert.DoesNotContain(next, taken);
    }

    [Theory]
    [InlineData("#ffffff")]
    [InlineData("#f5bcbc")]
    [InlineData("#202060")]
    [InlineData("#808080")]
    public void InkIsReadableOnAnyBackground(string background)
    {
        Assert.True(Contrast.Ratio(Contrast.InkFor(background), background) >= Contrast.MinimumRatio);
    }
}
