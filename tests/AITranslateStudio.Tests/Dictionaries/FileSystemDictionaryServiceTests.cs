using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Infrastructure.Dictionaries;
using FluentAssertions;

namespace AITranslateStudio.Tests.Dictionaries;

public sealed class FileSystemDictionaryServiceTests
{
    [Fact]
    public async Task SaveAndLoadProjectEntriesAsync_Should_RoundTripTsvEntries()
    {
        var root = CreateProjectRoot();
        var service = CreateService(root);

        try
        {
            var workspace = CreateWorkspace(root);
            var entries = new[]
            {
                new DictionaryEntry
                {
                    Source = "萧炎",
                    Target = "Tiêu Viêm",
                    Type = DictionaryEntryType.Character,
                    LockMode = DictionaryLockMode.Token,
                    Priority = 100,
                    IsEnabled = true,
                    Note = "Main character"
                },
                new DictionaryEntry
                {
                    Source = "灵气",
                    Target = "Linh khí",
                    Type = DictionaryEntryType.GeneralTerm,
                    LockMode = DictionaryLockMode.DirectReplace,
                    Priority = 20,
                    IsEnabled = true
                }
            };

            await service.SaveProjectEntriesAsync(workspace, entries);
            var loaded = await service.LoadProjectEntriesAsync(workspace);

            loaded.Should().HaveCount(2);
            loaded.Should().Contain(entry => entry.Source == "萧炎" && entry.Type == DictionaryEntryType.Character && entry.Scope == DictionaryScope.Project);
            loaded.Should().Contain(entry => entry.Source == "灵气" && entry.LockMode == DictionaryLockMode.DirectReplace);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ProtectAsync_Should_UseProjectOverrideAndLongestMatchFirst()
    {
        var root = CreateProjectRoot();
        var service = CreateService(root);

        try
        {
            var workspace = CreateWorkspace(root);
            await service.SaveGlobalEntriesAsync(
            [
                new DictionaryEntry
                {
                    Source = "云岚宗",
                    Target = "Van Lam Sect",
                    Type = DictionaryEntryType.Faction,
                    LockMode = DictionaryLockMode.Token,
                    Scope = DictionaryScope.Global
                },
                new DictionaryEntry
                {
                    Source = "云岚",
                    Target = "Van Lam",
                    Type = DictionaryEntryType.Place,
                    LockMode = DictionaryLockMode.Token,
                    Scope = DictionaryScope.Global
                }
            ]);

            await service.SaveProjectEntriesAsync(workspace,
            [
                new DictionaryEntry
                {
                    Source = "云岚宗",
                    Target = "Vân Lam Tông",
                    Type = DictionaryEntryType.Faction,
                    LockMode = DictionaryLockMode.Token,
                    Scope = DictionaryScope.Project
                }
            ]);

            var protection = await service.ProtectAsync(workspace, "萧炎望着云岚宗。");
            var restored = service.Restore(protection, protection.ProtectedText);

            protection.ProtectedText.Should().Contain("[FACTION_0001]");
            protection.ProtectedText.Should().NotContain("云岚");
            restored.Should().Contain("Vân Lam Tông");
            protection.TokenMap.Should().ContainValue("Vân Lam Tông");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ProtectAsync_Should_SupportDirectReplaceHintOnlyAndTokenRestore()
    {
        var root = CreateProjectRoot();
        var service = CreateService(root);

        try
        {
            var workspace = CreateWorkspace(root);
            await service.SaveProjectEntriesAsync(workspace,
            [
                new DictionaryEntry { Source = "萧炎", Target = "Tiêu Viêm", Type = DictionaryEntryType.Character, LockMode = DictionaryLockMode.Token },
                new DictionaryEntry { Source = "灵气", Target = "Linh khí", Type = DictionaryEntryType.GeneralTerm, LockMode = DictionaryLockMode.DirectReplace },
                new DictionaryEntry { Source = "本座", Target = "Bổn tọa", Type = DictionaryEntryType.Pronoun, LockMode = DictionaryLockMode.HintOnly }
            ]);

            var protection = await service.ProtectAsync(workspace, "萧炎吸收灵气，本座旁观。");
            var validation = service.ValidateTokens(protection, "Dịch [CHAR_0001] và Linh khí.");
            var restored = service.Restore(protection, "Dịch [CHAR_0001] và Linh khí.");

            protection.ProtectedText.Should().Be("[CHAR_0001]吸收Linh khí，本座旁观。");
            protection.Hints.Should().ContainSingle(entry => entry.Source == "本座");
            validation.IsValid.Should().BeTrue();
            restored.Should().Be("Dịch Tiêu Viêm và Linh khí.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ValidateTokens_Should_ReportMissingDuplicatedUnexpectedAndBrokenTokens()
    {
        var root = CreateProjectRoot();
        var service = CreateService(root);

        try
        {
            var workspace = CreateWorkspace(root);
            await service.SaveProjectEntriesAsync(workspace,
            [
                new DictionaryEntry { Source = "萧炎", Target = "Tiêu Viêm", Type = DictionaryEntryType.Character, LockMode = DictionaryLockMode.Token }
            ]);

            var protection = await service.ProtectAsync(workspace, "萧炎");
            var result = service.ValidateTokens(protection, "[CHAR_0001] [CHAR_0001] [PLACE_0001] [CHAR-0001");

            result.IsValid.Should().BeFalse();
            result.DuplicatedTokens.Should().Contain("[CHAR_0001]");
            result.UnexpectedTokens.Should().Contain("[PLACE_0001]");
            result.BrokenTokens.Should().Contain("[CHAR-0001");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ImportAndExportProjectEntriesAsync_Should_MergeAndWriteTsv()
    {
        var root = CreateProjectRoot();
        var service = CreateService(root);

        try
        {
            var workspace = CreateWorkspace(root);
            var importPath = Path.Combine(root, "import.tsv");
            var exportPath = Path.Combine(root, "export.tsv");
            await File.WriteAllTextAsync(importPath, "source\ttarget\ttype\tlockMode\tpriority\tenabled\tnote\n药老\tDược Lão\tCharacter\ttoken\t50\ttrue\tMaster\n");

            await service.ImportProjectEntriesAsync(workspace, importPath);
            await service.ExportProjectEntriesAsync(workspace, exportPath);

            var exported = await File.ReadAllTextAsync(exportPath);
            exported.Should().Contain("药老\tDược Lão\tCharacter\ttoken\t50\ttrue\tMaster");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static FileSystemDictionaryService CreateService(string root)
    {
        return new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Test Project" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "dictionaries"));
        return root;
    }
}
