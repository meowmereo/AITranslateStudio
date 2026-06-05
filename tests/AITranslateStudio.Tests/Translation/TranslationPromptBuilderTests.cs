using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Core.Dictionaries;
using FluentAssertions;

namespace AITranslateStudio.Tests.Translation;

public sealed class TranslationPromptBuilderTests
{
    [Fact]
    public void Build_Should_KeepCorePromptLockedAndInjectOnlyProvidedGlossaryEntries()
    {
        var builder = new TranslationPromptBuilder();

        var prompt = builder.Build(new TranslationPromptRequest
        {
            ProtectedSourceText = "[CHAR_0001] nhìn 云岚宗.",
            StylePrompt = "Use light novel Vietnamese.",
            GlossaryEntries =
            [
                new DictionaryEntry { Source = "萧炎", Target = "Tiêu Viêm", Type = DictionaryEntryType.Character },
                new DictionaryEntry { Source = "云岚宗", Target = "Vân Lam Tông", Type = DictionaryEntryType.Faction }
            ]
        });

        prompt.CorePrompt.Should().Be(builder.LockedCorePrompt);
        prompt.CorePrompt.Should().Contain("Return only translated content.");
        prompt.StylePrompt.Should().Be("Use light novel Vietnamese.");
        prompt.DynamicGlossary.Should().Contain("萧炎=Tiêu Viêm");
        prompt.DynamicGlossary.Should().Contain("云岚宗=Vân Lam Tông");
        prompt.FullPrompt.Should().Contain("# Source");
        prompt.FullPrompt.Should().Contain("[CHAR_0001] nhìn 云岚宗.");
    }
}
