namespace AITranslateStudio.Application.Prompts;

public interface ITranslationPromptBuilder
{
    string LockedCorePrompt { get; }

    TranslationPrompt Build(TranslationPromptRequest request);
}
