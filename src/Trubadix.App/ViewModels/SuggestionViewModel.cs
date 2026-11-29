using Trubadix.App.Services;
using Trubadix.Core.Planning;
using Trubadix.Core.Projects;
using Trubadix.Core.Scheduling;

namespace Trubadix.App.ViewModels;

public sealed partial class SuggestionViewModel : ObservableObject
{
    public SuggestionViewModel(int number, DayPlan plan, DayRequestContext context, Project project)
    {
        this.Number = number;
        this.Plan = plan;
        this.Context = context;
        var frame = project.FrameFor(context.Date);
        var slots = frame.Sessions();
        this.Title = Strings.Format("SuggestionTitleFormat", number);
        var parts = new List<string>
        {
            Strings.Count("SessionsUsedFormat", plan.SessionsUsed),
            plan.WaitingGaps == 0 ? Strings.Get("NoWaiting") : Strings.Count("WaitingGapsFormat", plan.WaitingGaps),
        };
        if (!plan.Complete)
        {
            parts.Add(Strings.Format("UnplacedFormat", plan.Unplaced.Count));
        }

        if (context.Request.IsRepair)
        {
            parts.Add(Strings.Count("ChangesFormat", plan.ChangedAssignments));
        }

        this.Summary = string.Join(" · ", parts);
        this.Sessions =
        [
            .. plan.Placements
                .GroupBy(p => p.Session.Value)
                .OrderBy(g => g.Key)
                .Select(g => new SessionLine(
                    slots[g.Key].Start.ToString("t", Strings.Culture),
                    [.. g.OrderBy(p => p.Room.Value).Select(p => ChipFor(project, context.PieceIds[p.Piece.Value]))])),
        ];
        this.Unplaced = [.. plan.Unplaced.Distinct().Select(u => ChipFor(project, context.PieceIds[u.Value]))];
        this.Additions =
        [
            .. plan.Additions.Select(a => new AdditionChoice(
                context.CandidateIds[a.Candidate.Value],
                ChipFor(project, context.CandidateIds[a.Candidate.Value]),
                a.Session.Value,
                Strings.Format("IntoSessionFormat", slots[a.Session.Value].Start.ToString("t", Strings.Culture)))),
        ];
    }

    public int Number { get; }

    public DayPlan Plan { get; }

    public DayRequestContext Context { get; }

    public string Title { get; }

    public string Summary { get; }

    public IReadOnlyList<SessionLine> Sessions { get; }

    public IReadOnlyList<Chip> Unplaced { get; }

    public bool HasUnplaced => this.Unplaced.Count > 0;

    public IReadOnlyList<AdditionChoice> Additions { get; }

    public bool HasAdditions => this.Additions.Count > 0;

    public static Chip ChipFor(Project project, string pieceId)
    {
        var piece = project.FindPiece(pieceId);
        return new Chip(piece?.Name ?? pieceId, piece?.Color);
    }
}
