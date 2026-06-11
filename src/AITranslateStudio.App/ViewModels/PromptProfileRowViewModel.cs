using AITranslateStudio.Core.Prompts;

namespace AITranslateStudio.App.ViewModels;

public sealed class PromptProfileRowViewModel
{
    public PromptProfileRowViewModel(PromptProfile profile)
    {
        Profile = profile;
        Id = profile.Id;
        DisplayName = profile.Name;
        Languages = $"{profile.SourceLanguage} -> {profile.TargetLanguage}";
        Genre = profile.Genre;
    }

    public PromptProfile Profile { get; }

    public Guid Id { get; }

    public string DisplayName { get; }

    public string Languages { get; }

    public string Genre { get; }
}
