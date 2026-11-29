namespace Trubadix.App.ViewModels;

public sealed record SessionReview(string Title, IReadOnlyList<RoomCard> Rooms, IReadOnlyList<FreePlayerRow> FreePlayers, IReadOnlyList<string> FlaggedNotes)
{
    public bool HasRooms => this.Rooms.Count > 0;

    public bool HasFlaggedNotes => this.FlaggedNotes.Count > 0;
}
