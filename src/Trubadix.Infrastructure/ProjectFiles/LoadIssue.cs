namespace Trubadix.Infrastructure.ProjectFiles;

public sealed record LoadIssue(LoadIssueKind Kind, string Subject, string Detail);
