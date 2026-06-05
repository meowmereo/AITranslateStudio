using AITranslateStudio.Core.Projects;

namespace AITranslateStudio.Application.Projects;

public sealed record ProjectWorkspace(string RootPath, ProjectMetadata Metadata);
