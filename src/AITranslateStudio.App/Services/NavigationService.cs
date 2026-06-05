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
            new("Dictionary", "Terminology placeholder.", "Dictionary editing and matching begin in later milestones.", "BookAlphabet"),
            new("Jobs", "Queue placeholder.", "Translation job execution is outside Milestone 0.", "ProgressClock"),
            new("Review", "Review workflow placeholder.", "Patch review and approval will be added after translation output exists.", "TextBoxCheckOutline"),
            new("Editor", "Editor placeholder.", "AvalonEdit integration is prepared but no chapter editor is implemented yet.", "FileDocumentEditOutline"),
            new("Export", "Export placeholder.", "TXT and EPUB export are reserved for later milestones.", "ExportVariant"),
            new("Settings", "Settings placeholder.", "Settings infrastructure is registered and ready for future UI.", "CogOutline")
        ];
    }
}
