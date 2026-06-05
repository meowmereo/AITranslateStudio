using AITranslateStudio.App.ViewModels;

namespace AITranslateStudio.App.Services;

internal sealed class NavigationService : INavigationService
{
    public IReadOnlyList<ShellPageViewModel> CreateMilestonePages()
    {
        return
        [
            new("Dashboard", "Project overview placeholder.", "Dashboard content will be implemented with the project system.", "ViewDashboardOutline"),
            new("Projects", "Project list placeholder.", "Project creation and recent projects start in Milestone 1.", "FolderMultipleOutline"),
            new("Import", "Import source files into the current project.", "Open a project, then import TXT, Markdown, DOCX, EPUB, ZIP, or 7Z source material.", "FileImportOutline"),
            new("Chapters", "Chapter management placeholder.", "Chapter detection and ordering are intentionally not implemented yet.", "BookOpenPageVariantOutline"),
            new("Providers", "Provider profiles and connection checks.", "Configure provider model IDs and test local mock providers before queue integration.", "CloudCogOutline"),
            new("Dictionary", "Terminology management.", "Edit project dictionary entries and preview name locks.", "BookAlphabet"),
            new("Jobs", "Translation queue.", "Create and run sequential translation jobs.", "ProgressClock"),
            new("Review", "Review queue.", "Open translated chapters for review and approval.", "TextBoxCheckOutline"),
            new("Editor", "Chapter editor.", "Read, edit, autosave, and approve translated chapter drafts.", "FileDocumentEditOutline"),
            new("Export", "Export placeholder.", "TXT and EPUB export are reserved for later milestones.", "ExportVariant"),
            new("Settings", "Prompt and app settings.", "Edit translation style prompt and local app preferences.", "CogOutline")
        ];
    }
}
