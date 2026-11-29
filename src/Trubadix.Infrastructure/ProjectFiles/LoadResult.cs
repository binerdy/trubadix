using Trubadix.Core.Projects;

namespace Trubadix.Infrastructure.ProjectFiles;

public sealed record LoadResult(Project Project, IReadOnlyList<LoadIssue> Issues, bool ImportedFromPrototype);
