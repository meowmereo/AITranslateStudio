using AITranslateStudio.App.Services;
using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Core.Reviews;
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
    [NotifyCanExecuteChangedFor(nameof(CreateTranslateJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(PauseSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResumeSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportDictionaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportDictionaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDictionaryProtectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreDictionaryPreviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadReviewQueueCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenReviewChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApproveReviewChapterCommand))]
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

    [ObservableProperty]
    private DictionaryEntryRowViewModel? _selectedDictionaryEntry;

    [ObservableProperty]
    private string _dictionarySource = string.Empty;

    [ObservableProperty]
    private string _dictionaryTarget = string.Empty;

    [ObservableProperty]
    private string _dictionaryType = DictionaryEntryType.GeneralTerm.ToString();

    [ObservableProperty]
    private string _dictionaryLockMode = global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode.Token.ToString();

    [ObservableProperty]
    private int _dictionaryPriority;

    [ObservableProperty]
    private bool _dictionaryIsEnabled = true;

    [ObservableProperty]
    private string _dictionaryNote = string.Empty;

    [ObservableProperty]
    private string _dictionaryPreviewSource = "萧炎望着云岚宗。";

    [ObservableProperty]
    private string _dictionaryProtectedPreview = string.Empty;

    [ObservableProperty]
    private string _dictionaryTranslatedPreview = string.Empty;

    [ObservableProperty]
    private string _dictionaryRestoredPreview = string.Empty;

    [ObservableProperty]
    private string _translationStylePrompt = string.Empty;

    [ObservableProperty]
    private ReviewChapterRowViewModel? _selectedReviewChapter;

    [ObservableProperty]
    private string _reviewEditorTitle = "No chapter open";

    [ObservableProperty]
    private string _reviewEditorText = string.Empty;

    [ObservableProperty]
    private bool _reviewEditorIsReadOnly = true;

    [ObservableProperty]
    private string _reviewAutosaveStatus = string.Empty;

    private DictionaryProtectionResult? _lastDictionaryProtection;
    private ReviewChapter? _openReviewChapter;
    private CancellationTokenSource? _reviewAutosaveDebounce;

    private readonly IProjectService _projectService;
    private readonly IProviderRegistry _providerRegistry;
    private readonly IProviderProfileService _providerProfileService;
    private readonly IProviderProfileImportService _providerProfileImportService;
    private readonly IDictionaryService _dictionaryService;
    private readonly IReviewService _reviewService;
    private readonly IChapterService _chapterService;
    private readonly ISourceImportService _sourceImportService;
    private readonly ISegmentService _segmentService;
    private readonly ITranslationJobService _translationJobService;
    private readonly IProjectDialogService _projectDialogService;
    private readonly IAppSettingsService _settingsService;

    public MainWindowViewModel(
        INavigationService navigationService,
        IThemeService themeService,
        IProjectService projectService,
        IProviderRegistry providerRegistry,
        IProviderProfileService providerProfileService,
        IProviderProfileImportService providerProfileImportService,
        IDictionaryService dictionaryService,
        IReviewService reviewService,
        IChapterService chapterService,
        ISourceImportService sourceImportService,
        ISegmentService segmentService,
        ITranslationJobService translationJobService,
        IProjectDialogService projectDialogService,
        IAppSettingsService settingsService)
    {
        _projectService = projectService;
        _providerRegistry = providerRegistry;
        _providerProfileService = providerProfileService;
        _providerProfileImportService = providerProfileImportService;
        _dictionaryService = dictionaryService;
        _reviewService = reviewService;
        _chapterService = chapterService;
        _sourceImportService = sourceImportService;
        _segmentService = segmentService;
        _translationJobService = translationJobService;
        _projectDialogService = projectDialogService;
        _settingsService = settingsService;
        Pages = new ObservableCollection<ShellPageViewModel>(navigationService.CreateMilestonePages());
        RecentProjects = [];
        Chapters = [];
        ChapterWarnings = [];
        Segments = [];
        Providers = [];
        ProviderProfiles = [];
        Jobs = [];
        DictionaryEntries = [];
        ReviewChapters = [];
        ReviewVersions = [];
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

    public ObservableCollection<JobRowViewModel> Jobs { get; }

    public ObservableCollection<DictionaryEntryRowViewModel> DictionaryEntries { get; }

    public ObservableCollection<ReviewChapterRowViewModel> ReviewChapters { get; }

    public ObservableCollection<ReviewVersionRowViewModel> ReviewVersions { get; }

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

    public Visibility JobsVisibility => IsJobsPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility DictionaryVisibility => IsDictionaryPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility SettingsVisibility => IsSettingsPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ReviewVisibility => IsReviewPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility EditorVisibility => IsEditorPage ? Visibility.Visible : Visibility.Collapsed;

    public string ImportSummaryText => LastImportResult is null
        ? string.Empty
        : $"Imported {LastImportResult.ImportedCount} chapter file(s). Skipped {LastImportResult.SkippedCount} item(s).";

    private bool IsProjectsPage => string.Equals(CurrentPage.Title, "Projects", StringComparison.Ordinal);

    private bool IsImportPage => string.Equals(CurrentPage.Title, "Import", StringComparison.Ordinal);

    private bool IsChaptersPage => string.Equals(CurrentPage.Title, "Chapters", StringComparison.Ordinal);

    private bool IsProvidersPage => string.Equals(CurrentPage.Title, "Providers", StringComparison.Ordinal);

    private bool IsJobsPage => string.Equals(CurrentPage.Title, "Jobs", StringComparison.Ordinal);

    private bool IsDictionaryPage => string.Equals(CurrentPage.Title, "Dictionary", StringComparison.Ordinal);

    private bool IsSettingsPage => string.Equals(CurrentPage.Title, "Settings", StringComparison.Ordinal);

    private bool IsReviewPage => string.Equals(CurrentPage.Title, "Review", StringComparison.Ordinal);

    private bool IsEditorPage => string.Equals(CurrentPage.Title, "Editor", StringComparison.Ordinal);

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
        OnPropertyChanged(nameof(JobsVisibility));
        OnPropertyChanged(nameof(DictionaryVisibility));
        OnPropertyChanged(nameof(SettingsVisibility));
        OnPropertyChanged(nameof(ReviewVisibility));
        OnPropertyChanged(nameof(EditorVisibility));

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

        if (IsJobsPage && CurrentProject is not null)
        {
            _ = LoadJobsAsync();
        }

        if (IsDictionaryPage && CurrentProject is not null)
        {
            _ = LoadDictionaryEntriesAsync();
        }

        if (IsSettingsPage)
        {
            _ = LoadPromptSettingsAsync();
        }

        if (IsReviewPage && CurrentProject is not null)
        {
            _ = LoadReviewQueueAsync();
        }
    }

    partial void OnReviewEditorTextChanged(string value)
    {
        if (_openReviewChapter is null || ReviewEditorIsReadOnly)
        {
            return;
        }

        _reviewAutosaveDebounce?.Cancel();
        _reviewAutosaveDebounce = new CancellationTokenSource();
        var token = _reviewAutosaveDebounce.Token;
        ReviewAutosaveStatus = "Autosave pending";

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(900, token).ConfigureAwait(false);
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    await SaveOpenReviewChapterAsync("Autosaved");
                });
            }
            catch (OperationCanceledException)
            {
            }
        }, token);
    }

    partial void OnSelectedDictionaryEntryChanged(DictionaryEntryRowViewModel? value)
    {
        if (value is null)
        {
            return;
        }

        DictionarySource = value.Entry.Source;
        DictionaryTarget = value.Entry.Target;
        DictionaryType = value.Entry.Type.ToString();
        DictionaryLockMode = value.Entry.LockMode.ToString();
        DictionaryPriority = value.Entry.Priority;
        DictionaryIsEnabled = value.Entry.IsEnabled;
        DictionaryNote = value.Entry.Note;
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var settingsPage = Pages.First(page => page.Title == "Settings");
        Navigate(settingsPage);
    }

    [RelayCommand]
    private async Task ImportProviderProfilesAsync()
    {
        var configPath = _projectDialogService.ShowOpenProviderProfileConfigDialog();

        if (configPath is null)
        {
            return;
        }

        try
        {
            var result = await _providerProfileImportService.ImportDevProfilesAsync(configPath);
            await LoadProviderProfilesAsync();
            _projectDialogService.ShowInfo($"Imported {result.ProfilesImported} profile(s) and {result.KeysImported} protected key reference(s).", "Provider Profiles Imported");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Import Provider Profiles Failed");
        }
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

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SaveDictionaryEntryAsync()
    {
        if (CurrentProject is null || string.IsNullOrWhiteSpace(DictionarySource))
        {
            return;
        }

        try
        {
            var entries = (await _dictionaryService.LoadProjectEntriesAsync(CurrentProject)).ToList();
            var updatedEntry = new DictionaryEntry
            {
                Source = DictionarySource.Trim(),
                Target = DictionaryTarget.Trim(),
                Type = ParseEnum(DictionaryType, DictionaryEntryType.GeneralTerm),
                LockMode = ParseEnum(DictionaryLockMode, global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode.Token),
                Priority = DictionaryPriority,
                IsEnabled = DictionaryIsEnabled,
                Note = DictionaryNote.Trim(),
                Scope = DictionaryScope.Project
            };

            entries.RemoveAll(entry => string.Equals(entry.Source, updatedEntry.Source, StringComparison.Ordinal));
            entries.Add(updatedEntry);
            await _dictionaryService.SaveProjectEntriesAsync(CurrentProject, entries);
            await LoadDictionaryEntriesAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Dictionary Entry Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteDictionaryEntryAsync()
    {
        if (CurrentProject is null || SelectedDictionaryEntry is null)
        {
            return;
        }

        try
        {
            var entries = (await _dictionaryService.LoadProjectEntriesAsync(CurrentProject))
                .Where(entry => !string.Equals(entry.Source, SelectedDictionaryEntry.Entry.Source, StringComparison.Ordinal))
                .ToArray();

            await _dictionaryService.SaveProjectEntriesAsync(CurrentProject, entries);
            ClearDictionaryForm();
            await LoadDictionaryEntriesAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Dictionary Entry Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ImportDictionaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var importPath = _projectDialogService.ShowOpenDictionaryImportDialog();
        if (importPath is null)
        {
            return;
        }

        try
        {
            await _dictionaryService.ImportProjectEntriesAsync(CurrentProject, importPath);
            await LoadDictionaryEntriesAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Import Dictionary Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ExportDictionaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var exportPath = _projectDialogService.ShowSaveDictionaryExportDialog();
        if (exportPath is null)
        {
            return;
        }

        try
        {
            await _dictionaryService.ExportProjectEntriesAsync(CurrentProject, exportPath);
            _projectDialogService.ShowInfo("Project dictionary was exported.", "Export Dictionary");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Export Dictionary Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task PreviewDictionaryProtectionAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            _lastDictionaryProtection = await _dictionaryService.ProtectAsync(CurrentProject, DictionaryPreviewSource);
            DictionaryProtectedPreview = _lastDictionaryProtection.ProtectedText;
            DictionaryTranslatedPreview = _lastDictionaryProtection.ProtectedText;
            DictionaryRestoredPreview = string.Empty;
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Dictionary Preview Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private void RestoreDictionaryPreview()
    {
        if (_lastDictionaryProtection is null)
        {
            return;
        }

        try
        {
            var validation = _dictionaryService.ValidateTokens(_lastDictionaryProtection, DictionaryTranslatedPreview);
            var restored = _dictionaryService.Restore(_lastDictionaryProtection, DictionaryTranslatedPreview);
            DictionaryRestoredPreview = validation.IsValid
                ? restored
                : $"{restored}{Environment.NewLine}{Environment.NewLine}Token issues: {FormatTokenIssues(validation)}";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Dictionary Restore Failed");
        }
    }

    [RelayCommand]
    private async Task SavePromptSettingsAsync()
    {
        try
        {
            var settings = await _settingsService.LoadAsync();
            await _settingsService.SaveAsync(settings with { TranslationStylePrompt = TranslationStylePrompt.Trim() });
            _projectDialogService.ShowInfo("Translation style prompt was saved.", "Prompt Settings");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Prompt Settings Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task LoadReviewQueueAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            ReviewChapters.Clear();

            foreach (var chapter in await _reviewService.LoadReviewQueueAsync(CurrentProject))
            {
                ReviewChapters.Add(new ReviewChapterRowViewModel(chapter));
            }
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Load Review Queue Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task OpenReviewChapterAsync(ReviewChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            _openReviewChapter = chapter.Chapter;
            var text = await _reviewService.LoadDraftTextAsync(CurrentProject, chapter.Chapter.ChapterNumber);
            ReviewEditorTitle = $"{chapter.Number} - {chapter.Title}";
            ReviewEditorIsReadOnly = chapter.Chapter.IsApprovedLocked;
            ReviewAutosaveStatus = chapter.Chapter.IsApprovedLocked ? "Approved and locked" : "Ready";
            ReviewEditorText = text;
            await LoadReviewVersionsAsync(chapter.Chapter.ChapterNumber);
            NavigateTo("Editor");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open Review Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SaveReviewChapterAsync()
    {
        await SaveOpenReviewChapterAsync("Saved");
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ApproveReviewChapterAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        try
        {
            if (!ReviewEditorIsReadOnly)
            {
                await SaveOpenReviewChapterAsync("Saved before approval");
            }

            var approved = await _reviewService.ApproveChapterAsync(CurrentProject, _openReviewChapter.ChapterNumber);
            _openReviewChapter = approved;
            ReviewEditorIsReadOnly = true;
            ReviewAutosaveStatus = "Approved and locked";
            await LoadReviewVersionsAsync(approved.ChapterNumber);
            await LoadReviewQueueAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Approve Chapter Failed");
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
            await LoadJobsAsync();
            NavigateTo("Dashboard");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Project Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CreateTranslateJobAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var profiles = await _providerProfileService.LoadProfilesAsync();
            var profile = profiles.FirstOrDefault(profile => string.Equals(profile.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase))
                ?? await _providerProfileService.EnsureMockProfileAsync(ProviderModelId);

            var job = await _translationJobService.CreateTranslateJobAsync(CurrentProject, chapter.SourceFilePath, profile);
            Jobs.Insert(0, new JobRowViewModel(job));
            NavigateTo("Jobs");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Translate Job Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RunSelectedJobAsync(JobRowViewModel? job)
    {
        if (CurrentProject is null || job is null)
        {
            return;
        }

        try
        {
            var updatedJob = await _translationJobService.RunJobAsync(CurrentProject, job.Id);
            ReplaceJobRow(updatedJob);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Run Job Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task PauseSelectedJobAsync(JobRowViewModel? job)
    {
        if (CurrentProject is null || job is null)
        {
            return;
        }

        try
        {
            var updatedJob = await _translationJobService.PauseJobAsync(CurrentProject, job.Id);
            ReplaceJobRow(updatedJob);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Pause Job Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ResumeSelectedJobAsync(JobRowViewModel? job)
    {
        if (CurrentProject is null || job is null)
        {
            return;
        }

        try
        {
            var updatedJob = await _translationJobService.ResumeJobAsync(CurrentProject, job.Id);
            ReplaceJobRow(updatedJob);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Resume Job Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CancelSelectedJobAsync(JobRowViewModel? job)
    {
        if (CurrentProject is null || job is null)
        {
            return;
        }

        try
        {
            var updatedJob = await _translationJobService.CancelJobAsync(CurrentProject, job.Id);
            ReplaceJobRow(updatedJob);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Cancel Job Failed");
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
            await LoadJobsAsync();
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
            await LoadJobsAsync();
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

    private void ReplaceJobRow(AITranslateStudio.Core.Jobs.TranslationJob job)
    {
        var existing = Jobs.FirstOrDefault(row => row.Id == job.Id);

        if (existing is not null)
        {
            var index = Jobs.IndexOf(existing);
            Jobs[index] = new JobRowViewModel(job);
            return;
        }

        Jobs.Insert(0, new JobRowViewModel(job));
    }

    private async Task LoadJobsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        Jobs.Clear();

        foreach (var job in await _translationJobService.LoadJobsAsync(CurrentProject))
        {
            Jobs.Add(new JobRowViewModel(job));
        }
    }

    private async Task LoadDictionaryEntriesAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        DictionaryEntries.Clear();

        foreach (var entry in await _dictionaryService.LoadProjectEntriesAsync(CurrentProject))
        {
            DictionaryEntries.Add(new DictionaryEntryRowViewModel(entry));
        }
    }

    private async Task LoadPromptSettingsAsync()
    {
        var settings = await _settingsService.LoadAsync();
        TranslationStylePrompt = settings.TranslationStylePrompt;
    }

    private async Task SaveOpenReviewChapterAsync(string status)
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        try
        {
            _openReviewChapter = await _reviewService.SaveDraftTextAsync(CurrentProject, _openReviewChapter.ChapterNumber, ReviewEditorText, ReviewVersionType.ManualEdit);
            ReviewAutosaveStatus = $"{status} {DateTimeOffset.Now:t}";
            await LoadReviewVersionsAsync(_openReviewChapter.ChapterNumber);
        }
        catch (Exception ex)
        {
            ReviewAutosaveStatus = "Autosave failed";
            _projectDialogService.ShowError(ex.Message, "Save Review Chapter Failed");
        }
    }

    private async Task LoadReviewVersionsAsync(int chapterNumber)
    {
        if (CurrentProject is null)
        {
            return;
        }

        ReviewVersions.Clear();

        foreach (var version in await _reviewService.LoadVersionsAsync(CurrentProject, chapterNumber))
        {
            ReviewVersions.Add(new ReviewVersionRowViewModel(version));
        }
    }

    private void ClearDictionaryForm()
    {
        SelectedDictionaryEntry = null;
        DictionarySource = string.Empty;
        DictionaryTarget = string.Empty;
        DictionaryType = DictionaryEntryType.GeneralTerm.ToString();
        DictionaryLockMode = global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode.Token.ToString();
        DictionaryPriority = 0;
        DictionaryIsEnabled = true;
        DictionaryNote = string.Empty;
    }

    private static T ParseEnum<T>(string value, T fallback)
        where T : struct
    {
        return Enum.TryParse<T>(value, ignoreCase: true, out var parsed) ? parsed : fallback;
    }

    private static string FormatTokenIssues(DictionaryValidationResult validation)
    {
        var issues = new List<string>();

        if (validation.MissingTokens.Count > 0)
        {
            issues.Add($"missing {string.Join(", ", validation.MissingTokens)}");
        }

        if (validation.DuplicatedTokens.Count > 0)
        {
            issues.Add($"duplicated {string.Join(", ", validation.DuplicatedTokens)}");
        }

        if (validation.UnexpectedTokens.Count > 0)
        {
            issues.Add($"unexpected {string.Join(", ", validation.UnexpectedTokens)}");
        }

        if (validation.BrokenTokens.Count > 0)
        {
            issues.Add($"broken {string.Join(", ", validation.BrokenTokens)}");
        }

        return issues.Count == 0 ? "none" : string.Join("; ", issues);
    }
}
