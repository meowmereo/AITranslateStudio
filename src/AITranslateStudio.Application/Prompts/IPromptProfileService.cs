using AITranslateStudio.Core.Prompts;

namespace AITranslateStudio.Application.Prompts;

public interface IPromptProfileService
{
    Task<IReadOnlyList<PromptProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default);

    Task<PromptProfile> SaveProfileAsync(PromptProfile profile, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PromptProfile>> EnsureDefaultProfilesAsync(CancellationToken cancellationToken = default);
}
