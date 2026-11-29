using Trubadix.Core.Projects;

namespace Trubadix.App.ViewModels;

public sealed record ChangeRow(DayChange Change, string Title, string Detail, string? Color);
