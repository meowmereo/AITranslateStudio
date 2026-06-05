using AITranslateStudio.App.Services;
using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace AITranslateStudio.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private const double ExpandedSidebarWidth = 240;
    private const double CollapsedSidebarWidth = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecentProjectsVisibility))]
    [NotifyPropertyChangedFor(nameof(RecentProjectsEmptyVisibility))]
    [NotifyPropertyChangedFor(nameof(ImportActionsVisibility))]
    [NotifyPropertyChangedFor(nameof(ImportSummaryVisibility))]
    [NotifyPropertyChangedFor(nameof(ProviderSettingsVisibility))]
    private ShellPageViewModel _currentPage;

    [ObservableProperty]
    private bool _isSidebarExpanded = true;

    [ObservableProperty]
    private double _sidebarWidth = ExpandedSidebarWidth;

    [ObservableProperty]
    private Visibility _sidebarTextVisibility = Visibility.Visible;

    [ObservableProperty]
    private Visibility _sidebarContentVisibility = Visibility.Visible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentProjectTitle))]
    [NotifyPropertyChangedFor(nameof(CurrentProjectAuthor))]
    [NotifyPropertyChangedFor(nameof(CurrentProjectLanguages))]
    [NotifyPropertyChangedFor(nameof(CurrentProjectPath))]
    [NotifyPropertyChangedFor(nameof(ProjectSummaryVisibility))]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    [NotifyCanExecuteChangedFor(nameof(ImportSourceFilesCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportSourceFolderCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshChapterCatalogCommand))]
    [NotifyCanExecuteChangedFor(nameof(SplitMergedChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReorderChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateSegmentPlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadSegmentPlanCommand))]
    private ProjectWorkspace? _currentProject;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ImportSummaryVisibility))]
    [NotifyPropertyChangedFor(nameof(ImportSummaryText))]
    private ImportResult? _lastImportResult;

    [ObservableProperty]
    private int _segmentTargetTokens = 2500;

    [ObservableProperty]
    private int _segmentMaximumTokens = 3500;

    [ObservableProperty]
    private bool _segmentIncludeOverlapContext;

    [ObservableProperty]
    private int _segmentOverlapTokenLimit = 200;

    [ObservableProperty]
    private string _segmentPreviewHeader = "Segment Preview";

    [ObservableProperty]
    private string _providerModelId = "mock-model";

    [ObservableProperty]
    private string _providerTestSourceText = "Hello from AI Translate Studio.";

    [ObservableProperty]
    private string _providerTestResult = string.Empty;

    private readonly IProjectService _projectService;
    private readonly IProviderRegistry _providerRegistry;
    private readonly IProviderProfileService _providerProfileService;
    private readonly IChapterService _chapterService;
    private readonly ISourceImportService _sourceImportService;
    private readonly ISegmentService _segmentService;
    private readonly IProjectDialogService _projectDialogService;
    private readonly IAppSettingsService _settingsService;

    public MainWindowViewModel(
        INavigationService navigationService,
        IThemeService themeService,
        IProjectService projectService,
        IProviderRegistry providerRegistry,
        IProviderProfileService providerProfileService,
        IChapterService chapterService,
        ISourceImportService sourceImportService,
        ISegmentService segmentService,
        IProjectDialogService projectDialogService,
        IAppSettingsService settingsService)
    {
        _projectService = projectService;
        _providerRegistry = providerRegistry;
        _providerProfileService = providerProfileService;
        _chapterService = chapterService;
        _sourceImportService = sourceImportService;
        _segmentService = segmentService;
        _projectDialogService = projectDialogService;
        _settingsService = settingsService;
        Pages = new ObservableCollection<ShellPageViewModel>(navigationService.CreateMilestonePages());
        RecentProjects = [];
        Chapters = [];
        ChapterWarnings = [];
        Segments = [];
        Providers = [];
        ProviderProfiles = [];
        LoadProviders();
        CurrentPage = Pages[0];
        themeService.Apply(AppTheme.Dark);
    }

    public ObservableCollection<ShellPageViewModel> Pages { get; }

    public ObservableCollection<RecentProjectInfo> RecentProjects { get; }

    public ObservableCollection<ChapterRowViewModel> Chapters { get; }

    public ObservableCollection<ChapterWarningRowViewModel> ChapterWarnings { get; }

    public ObservableCollection<SegmentRowViewModel> Segments { get; }

    public ObservableCollection<ProviderRowViewModel> Providers { get; }

    public ObservableCollection<ProviderRowViewModel> ProviderProfiles { get; }

    public string WindowTitle => CurrentProject is null
        ? ProductInfo.Name
        : $"{ProductInfo.Name} - {CurrentProject.Metadata.Title}";

    public string CurrentProjectTitle => CurrentProject?.Metadata.Title ?? string.Empty;

    public string CurrentProjectAuthor => CurrentProject?.Metadata.Author ?? string.Empty;

    public string CurrentProjectTranslator => CurrentProject?.Metadata.Translator ?? string.Empty;

    public string CurrentProjectLanguages => CurrentProject is null
        ? string.Empty
        : $"{CurrentProject.Metadata.SourceLanguage} -> {CurrentProject.Metadata.TargetLanguage}";

    public string CurrentProjectPath => CurrentProject?.RootPath ?? string.Empty;

    public Visibility ProjectSummaryVisibility => CurrentProject is null ? Visibility.Collapsed : Visibility.Visible;

    public Visibility RecentProjectsVisibility => IsProjectsPage && RecentProjects.Count > 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility RecentProjectsEmptyVisibility => IsProjectsPage && RecentProjects.Count == 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ImportActionsVisibility => IsImportPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ImportSummaryVisibility => IsImportPage && LastImportResult is not null
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ChapterCatalogVisibility => IsChaptersPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ChapterWarningsVisibility => IsChaptersPage && ChapterWarnings.Count > 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ChapterEmptyVisibility => IsChaptersPage && Chapters.Count == 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility SegmentPreviewVisibility => IsChaptersPage && Segments.Count > 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ProviderSettingsVisibility => IsProvidersPage ? Visibility.Visible : Visibility.Collapsed;

    public string ImportSummaryText => LastImportResult is null
        ? string.Empty
        : $"Imported {LastImportResult.ImportedCount} chapter file(s). Skipped {LastImportResult.SkippedCount} item(s).";

    private bool IsProjectsPage => string.Equals(CurrentPage.Title, "Projects", StringComparison.Ordinal);

    private bool IsImportPage => string.Equals(CurrentPage.Title, "Import", StringComparison.Ordinal);

    private bool IsChaptersPage => string.Equals(CurrentPage.Title, "Chapters", StringComparison.Ordinal);

    private bool IsProvidersPage => string.Equals(CurrentPage.Title, "Providers", StringComparison.Ordinal);

    private bool HasCurrentProject => CurrentProject is not null;

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarExpanded = !IsSidebarExpanded;
        SidebarWidth = IsSidebarExpanded ? ExpandedSidebarWidth : CollapsedSidebarWidth;
        SidebarTextVisibility = IsSidebarExpanded ? Visibility.Visible : Visibility.Collapsed;
        SidebarContentVisibility = IsSidebarExpanded ? Visibility.Visible : Visibility.Collapsed;
    }

    [RelayCommand]
    private void Navigate(ShellPageViewModel page)
    {
        CurrentPage = page;
        OnPropertyChanged(nameof(ImportActionsVisibility));
        OnPropertyChanged(nameof(ImportSummaryVisibility));
        OnPropertyChanged(nameof(ChapterCatalogVisibility));
        OnPropertyChanged(nameof(ChapterWarningsVisibility));
        OnPropertyChanged(nameof(ChapterEmptyVisibility));
        OnPropertyChanged(nameof(SegmentPreviewVisibility));
        OnPropertyChanged(nameof(ProviderSettingsVisibility));

        if (IsProjectsPage)
        {
            _ = RefreshRecentProjectsAsync();
        }

        if (IsChaptersPage && CurrentProject is not null)
        {
            _ = RefreshChapterCatalogAsync();
        }

        if (IsProvidersPage)
        {
            _ = LoadProviderProfilesAsync();
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var settingsPage = Pages.First(page => page.Title == "Settings");
        Navigate(settingsPage);
    }

    [RelayCommand]
    private async Task TestMockProviderAsync()
    {
        try
        {
            var provider = _providerRegistry.GetProvider("mock.ai");
            var result = await provider.TestConnectionAsync(new TranslationProviderRequest
            {
                Profile = new AITranslateStudio.Core.Providers.ProviderProfile
                {
                    ProviderId = "mock.ai",
                    ModelId = ProviderModelId
                }
            });

            _projectDialogService.ShowInfo(result.Message, "Provider Test");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Provider Test Failed");
        }
    }

    [RelayCommand]
    private async Task EnsureMockProviderProfileAsync()
    {
        try
        {
            await _providerProfileService.EnsureMockProfileAsync(ProviderModelId);
            await LoadProviderProfilesAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Provider Profile Failed");
        }
    }

    [RelayCommand]
    private async Task TranslateMockProviderAsync()
    {
        try
        {
            var provider = _providerRegistry.GetProvider("mock.ai");
            var response = await provider.TranslateAsync(new TranslationProviderRequest
            {
                SourceText = ProviderTestSourceText,
                Profile = new AITranslateStudio.Core.Providers.ProviderProfile
                {
                    ProviderId = "mock.ai",
                    ModelId = ProviderModelId
                }
            });

            ProviderTestResult = response.TranslatedText;
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Mock Translation Failed");
        }
    }

    [RelayCommand]
    private async Task AddProviderKeyAsync(ProviderRowViewModel? profile)
    {
        if (profile?.ProfileId is null)
        {
            return;
        }

        var displayName = _projectDialogService.ShowTextInput("Add API Key", "Display name", "Key 1");

        if (displayName is null)
        {
            return;
        }

        var secret = _projectDialogService.ShowTextInput("Add API Key", "API key", string.Empty);

        if (secret is null)
        {
            return;
        }

        try
        {
            await _providerProfileService.AddProtectedKeyAsync(profile.ProfileId.Value, displayName, secret, 1);
            await LoadProviderProfilesAsync();
            _projectDialogService.ShowInfo("API key was saved as a protected reference.", "Add API Key");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Add API Key Failed");
        }
    }

    [RelayCommand]
    private async Task NewProjectAsync()
    {
        var request = _projectDialogService.ShowCreateProjectDialog();

        if (request is null)
        {
            return;
        }

        try
        {
            CurrentProject = await _projectService.CreateAsync(request);
            await LoadRecentProjectsAsync();
            NavigateTo("Dashboard");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Project Failed");
        }
    }

    [RelayCommand]
    private async Task OpenProjectAsync()
    {
        var projectPath = _projectDialogService.ShowOpenProjectDialog();

        if (projectPath is null)
        {
            return;
        }

        try
        {
            CurrentProject = await _projectService.OpenAsync(projectPath);
            await LoadRecentProjectsAsync();
            NavigateTo("Dashboard");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open Project Failed");
        }
    }

    [RelayCommand]
    private async Task OpenRecentProjectAsync(RecentProjectInfo? selectedProject)
    {
        try
        {
            if (RecentProjects.Count == 0)
            {
                await LoadRecentProjectsAsync();
            }

            var recentProject = selectedProject ?? RecentProjects.FirstOrDefault(project => Directory.Exists(project.Path));

            if (recentProject is null)
            {
                _projectDialogService.ShowError("No recent project folder was found.", "Open Recent Project");
                return;
            }

            CurrentProject = await _projectService.OpenAsync(recentProject.Path);
            await LoadRecentProjectsAsync();
            NavigateTo("Dashboard");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open Recent Project Failed");
        }
    }

    [RelayCommand]
    private async Task SaveProjectAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            await _projectService.SaveAsync(CurrentProject);
            await LoadRecentProjectsAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Project Failed");
        }
    }

    [RelayCommand]
    private async Task EditProjectPropertiesAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var metadata = _projectDialogService.ShowProjectPropertiesDialog(CurrentProject.Metadata);

        if (metadata is null)
        {
            return;
        }

        try
        {
            CurrentProject = CurrentProject with { Metadata = metadata };
            await _projectService.SaveAsync(CurrentProject);
            await LoadRecentProjectsAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Project Properties Failed");
        }
    }

    [RelayCommand]
    private void OpenProjectFolder()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = CurrentProject.RootPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open Project Folder Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ImportSourceFilesAsync()
    {
        var sourcePaths = _projectDialogService.ShowImportSourceFilesDialog();

        if (sourcePaths.Count == 0)
        {
            return;
        }

        await ImportSourceAsync(sourcePaths);
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ImportSourceFolderAsync()
    {
        var sourceFolder = _projectDialogService.ShowImportSourceFolderDialog();

        if (string.IsNullOrWhiteSpace(sourceFolder))
        {
            return;
        }

        await ImportSourceAsync([sourceFolder]);
    }

    private async Task ImportSourceAsync(IReadOnlyList<string> sourcePaths)
    {
        if (CurrentProject is null)
        {
            _projectDialogService.ShowError("Open or create a project before importing source files.", "Import Source");
            return;
        }

        try
        {
            LastImportResult = await _sourceImportService.ImportAsync(new ImportSourceRequest(CurrentProject, sourcePaths));
            NavigateTo("Import");
            await LoadChapterCatalogAsync();
            _projectDialogService.ShowInfo(ImportSummaryText, "Import Source");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Import Source Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RefreshChapterCatalogAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            await LoadChapterCatalogAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Refresh Chapters Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SplitMergedChapterAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var result = await _chapterService.SplitMergedChapterAsync(CurrentProject, chapter.SourceFilePath);
            await LoadChapterCatalogAsync();
            _projectDialogService.ShowInfo($"Created {result.CreatedChapters.Count} chapter file(s).", "Split Chapter");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Split Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RenameChapterAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        var title = _projectDialogService.ShowTextInput("Rename Chapter", "Chapter title", chapter.Title);

        if (title is null)
        {
            return;
        }

        try
        {
            await _chapterService.RenameChapterAsync(CurrentProject, chapter.SourceFilePath, title);
            await LoadChapterCatalogAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Rename Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ReorderChapterAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        var requestedNumber = _projectDialogService.ShowTextInput("Reorder Chapter", "Chapter number", chapter.Number);

        if (!int.TryParse(requestedNumber, out var chapterNumber))
        {
            return;
        }

        try
        {
            await _chapterService.ReorderChapterAsync(CurrentProject, chapter.SourceFilePath, chapterNumber);
            await LoadChapterCatalogAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reorder Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CreateSegmentPlanAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var plan = await _segmentService.CreatePlanAsync(CurrentProject, chapter.SourceFilePath, CreateSegmentSettings());
            ShowSegmentPlan(chapter, plan);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Segment Plan Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task LoadSegmentPlanAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var plan = await _segmentService.LoadPlanAsync(CurrentProject, chapter.SourceFilePath);

            if (plan is null)
            {
                _projectDialogService.ShowInfo("No current segment plan was found for this chapter.", "Load Segment Plan");
                return;
            }

            ShowSegmentPlan(chapter, plan);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Load Segment Plan Failed");
        }
    }

    private SegmentSettings CreateSegmentSettings()
    {
        return new SegmentSettings
        {
            TargetTokens = SegmentTargetTokens,
            MaximumTokens = SegmentMaximumTokens,
            IncludeOverlapContext = SegmentIncludeOverlapContext,
            OverlapTokenLimit = SegmentOverlapTokenLimit
        };
    }

    private void ShowSegmentPlan(ChapterRowViewModel chapter, SegmentPlan plan)
    {
        Segments.Clear();

        foreach (var segment in plan.Segments)
        {
            Segments.Add(new SegmentRowViewModel(segment));
        }

        SegmentPreviewHeader = $"{chapter.Number} - {chapter.Title} ({plan.Segments.Count} segments)";
        OnPropertyChanged(nameof(SegmentPreviewVisibility));
    }

    private async Task LoadChapterCatalogAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var catalog = await _chapterService.LoadCatalogAsync(CurrentProject);
        Chapters.Clear();
        ChapterWarnings.Clear();
        Segments.Clear();

        foreach (var chapter in catalog.Chapters)
        {
            Chapters.Add(new ChapterRowViewModel(chapter));
        }

        foreach (var warning in catalog.Warnings)
        {
            ChapterWarnings.Add(new ChapterWarningRowViewModel(warning));
        }

        OnPropertyChanged(nameof(ChapterWarningsVisibility));
        OnPropertyChanged(nameof(ChapterEmptyVisibility));
        OnPropertyChanged(nameof(SegmentPreviewVisibility));
    }

    private void NavigateTo(string title)
    {
        var page = Pages.First(page => page.Title == title);
        Navigate(page);
    }

    public async Task RefreshRecentProjectsAsync()
    {
        try
        {
            await LoadRecentProjectsAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Recent Projects Failed");
        }
    }

    private async Task LoadRecentProjectsAsync()
    {
        var settings = await _settingsService.LoadAsync();
        RecentProjects.Clear();

        foreach (var project in settings.RecentProjects.Where(project => Directory.Exists(project.Path)))
        {
            RecentProjects.Add(project);
        }

        OnPropertyChanged(nameof(RecentProjectsVisibility));
        OnPropertyChanged(nameof(RecentProjectsEmptyVisibility));
    }

    private void LoadProviders()
    {
        Providers.Clear();

        foreach (var descriptor in _providerRegistry.GetProviders())
        {
            Providers.Add(new ProviderRowViewModel(descriptor));
        }
    }

    private async Task LoadProviderProfilesAsync()
    {
        ProviderProfiles.Clear();

        foreach (var profile in await _providerProfileService.LoadProfilesAsync())
        {
            ProviderProfiles.Add(new ProviderRowViewModel(profile));
        }
    }
}
