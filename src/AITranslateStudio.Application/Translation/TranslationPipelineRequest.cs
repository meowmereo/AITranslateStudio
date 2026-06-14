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

    public Guid? JobId { get; init; }

    public string ChapterSourceFilePath { get; init; } = string.Empty;

    public int? SegmentIndex { get; init; }

    public int ProviderAttemptLimit { get; init; } = 3;

    public string? PromptOverride { get; init; }
}
