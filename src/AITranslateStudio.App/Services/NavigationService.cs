using AITranslateStudio.App.ViewModels;

namespace AITranslateStudio.App.Services;

internal sealed class NavigationService : INavigationService
{
    public IReadOnlyList<ShellPageViewModel> CreatePages()
    {
        return
        [
            new("Dashboard", "Project overview.", "Open, inspect, and manage the active translation project.", "ViewDashboardOutline"),
            new("Projects", "Project management.", "Create, open, save, and switch recent project folders.", "FolderMultipleOutline"),
            new("Import", "Import source files into the current project.", "Open a project, then import TXT, Markdown, DOCX, EPUB, ZIP, or 7Z source material.", "FileImportOutline"),
            new("Chapters", "Chapter management.", "Review detected chapters, rename, renumber, and split merged source files.", "BookOpenPageVariantOutline"),
            new("Providers", "Provider profiles and connection checks.", "Configure real API-compatible provider profiles and protected keys.", "CloudCogOutline"),
            new("Prompts", "Prompt profiles.", "Manage translation prompt profiles, fallback style prompt, and translation presets.", "TextBoxEditOutline"),
            new("Dictionary", "Terminology management.", "Edit project dictionary entries and preview name locks.", "BookAlphabet"),
            new("Jobs", "Translation queue.", "Create and run sequential translation jobs.", "ProgressClock"),
            new("Review", "Review queue.", "Open translated chapters for review and approval.", "TextBoxCheckOutline"),
            new("Editor", "Chapter editor.", "Read, edit, autosave, and approve translated chapter drafts.", "FileDocumentEditOutline"),
            new("Export", "TXT and EPUB export.", "Export approved or translated chapters as TXT or EPUB deliverables.", "ExportVariant"),
            new("Settings", "App settings.", "Manage stabilization, logs, snapshots, and local app preferences.", "CogOutline")
        ];
    }
}
