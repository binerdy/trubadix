namespace Trubadix.App.ViewModels;

public sealed partial class AdditionChoice : ObservableObject
{
    public AdditionChoice(string pieceId, Chip piece, int session, string where)
    {
        this.PieceId = pieceId;
        this.Piece = piece;
        this.Session = session;
        this.Where = where;
    }

    public string PieceId { get; }

    public Chip Piece { get; }

    public int Session { get; }

    public string Where { get; }

    [ObservableProperty]
    public partial bool IsChosen { get; set; } = true;
}
