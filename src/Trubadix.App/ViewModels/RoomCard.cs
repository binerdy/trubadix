namespace Trubadix.App.ViewModels;

public sealed partial class RoomCard : ObservableObject
{
    private readonly Action<RoomCard, int> moveTo;
    private readonly Action<RoomCard, bool> pin;
    private readonly bool loading;

    public RoomCard(int session, int room, string pieceId, Chip piece, IReadOnlyList<string> players, int missingSeats, bool pinned, int roomCount, Action<RoomCard, int> moveTo, Action<RoomCard, bool> pin)
    {
        this.loading = true;
        this.Session = session;
        this.Room = room;
        this.PieceId = pieceId;
        this.Piece = piece;
        this.Players = players;
        this.MissingSeats = missingSeats;
        this.moveTo = moveTo;
        this.pin = pin;
        this.RoomChoices = [.. Enumerable.Range(1, roomCount).Select(r => r.ToString(Services.Strings.Culture))];
        this.SelectedRoomIndex = room;
        this.IsPinned = pinned;
        this.loading = false;
    }

    public int Session { get; }

    public int Room { get; }

    public string PieceId { get; }

    public Chip Piece { get; }

    public IReadOnlyList<string> Players { get; }

    public int MissingSeats { get; }

    public bool HasMissingSeats => this.MissingSeats > 0;

    public string MissingText => Services.Strings.Count("MissingSeatsFormat", this.MissingSeats);

    public IReadOnlyList<string> RoomChoices { get; }

    [ObservableProperty]
    public partial int SelectedRoomIndex { get; set; }

    [ObservableProperty]
    public partial bool IsPinned { get; set; }

    partial void OnSelectedRoomIndexChanged(int value)
    {
        if (!this.loading && value >= 0 && value != this.Room)
        {
            this.moveTo(this, value);
        }
    }

    partial void OnIsPinnedChanged(bool value)
    {
        if (!this.loading)
        {
            this.pin(this, value);
        }
    }
}
