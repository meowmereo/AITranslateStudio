using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Translation;

public sealed record TranslationPipelineRequest
{
    public ProjectWorkspace Workspace { get; init; } = new(string.Empty, new());

    public string SourceText { get; init; } = string.Empty;

    public ProviderProfile ProviderProfile { get; init; } = new();

    public PromptProfile PromptProfile { get; init; } = new();
}
