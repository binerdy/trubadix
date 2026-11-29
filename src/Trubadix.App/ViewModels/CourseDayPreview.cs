namespace Trubadix.App.ViewModels;

public sealed record CourseDayPreview(string Title, string Summary, IReadOnlyList<SessionLine> Sessions);
