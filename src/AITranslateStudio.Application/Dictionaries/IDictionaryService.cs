using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Dictionaries;

namespace AITranslateStudio.Application.Dictionaries;

public interface IDictionaryService
{
    Task<IReadOnlyList<DictionaryEntry>> LoadProjectEntriesAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task SaveProjectEntriesAsync(ProjectWorkspace workspace, IReadOnlyList<DictionaryEntry> entries, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DictionaryEntry>> LoadGlobalEntriesAsync(CancellationToken cancellationToken = default);

    Task SaveGlobalEntriesAsync(IReadOnlyList<DictionaryEntry> entries, CancellationToken cancellationToken = default);

    Task ImportProjectEntriesAsync(ProjectWorkspace workspace, string sourceFilePath, CancellationToken cancellationToken = default);

    Task ExportProjectEntriesAsync(ProjectWorkspace workspace, string targetFilePath, CancellationToken cancellationToken = default);

    Task<DictionaryProtectionResult> ProtectAsync(ProjectWorkspace workspace, string text, CancellationToken cancellationToken = default);

    string Restore(DictionaryProtectionResult protection, string translatedText);

    DictionaryValidationResult ValidateTokens(DictionaryProtectionResult protection, string translatedText);
}
