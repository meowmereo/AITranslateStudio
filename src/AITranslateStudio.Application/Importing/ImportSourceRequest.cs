using AITranslateStudio.Application.Projects;

namespace AITranslateStudio.Application.Importing;

public sealed record ImportSourceRequest(
    ProjectWorkspace Workspace,
    IReadOnlyList<string> SourcePaths);
