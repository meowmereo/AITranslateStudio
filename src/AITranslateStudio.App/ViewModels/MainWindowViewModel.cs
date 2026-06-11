using AITranslateStudio.App.Services;
using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Exporting;
using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Stabilization;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Core.Exporting;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Reviews;
using AITranslateStudio.Core.Translation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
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
    [NotifyCanExecuteChangedFor(nameof(AutoProcessChaptersCommand))]
    [NotifyCanExecuteChangedFor(nameof(SplitMergedChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReorderChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateSegmentPlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadSegmentPlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateTranslateJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateTranslateJobsForAllChaptersCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(PauseSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResumeSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportDictionaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportDictionaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDictionaryProtectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreDictionaryPreviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadReviewQueueCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenReviewChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApproveReviewChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApproveReviewQueueChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(MarkReviewingCommand))]
    [NotifyCanExecuteChangedFor(nameof(RejectReviewChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReopenReviewChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteReviewChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearReviewQueueCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(AcceptReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(RejectReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenExternalEditorCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenHtmlReaderCommand))]
    [NotifyCanExecuteChangedFor(nameof(GenerateAiReviewPatchesCommand))]
    [NotifyCanExecuteChangedFor(nameof(CheckCurrentReviewQualityCommand))]
    [NotifyCanExecuteChangedFor(nameof(CheckAllReviewQualityCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreReviewVersionCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportTxtCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportEpubCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateProjectSnapshotCommand))]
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
    private bool _selectAllChapters;

    [ObservableProperty]
    private string _segmentPreviewHeader = "Segment Preview";

    [ObservableProperty]
    private string _providerModelId = string.Empty;

    [ObservableProperty]
    private string _providerTestSourceText = "Hello from AI Translate Studio.";

    [ObservableProperty]
    private string _providerTestResult = string.Empty;

    [ObservableProperty]
    private ProviderRowViewModel? _selectedProviderProfile;

    [ObservableProperty]
    private PromptProfileRowViewModel? _selectedPromptProfile;

    [ObservableProperty]
    private TranslationPresetRowViewModel? _selectedTranslationPreset;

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
    private string _promptProfileName = "Chinese Xianxia Vietnamese";

    [ObservableProperty]
    private string _promptProfileSourceLanguage = "zh-CN";

    [ObservableProperty]
    private string _promptProfileTargetLanguage = "vi-VN";

    [ObservableProperty]
    private string _promptProfileGenre = "Xianxia";

    [ObservableProperty]
    private string _promptProfileStylePrompt = "Use polished Vietnamese webnovel prose.";

    [ObservableProperty]
    private string _promptProfileTerminologyRules = "Respect glossary entries and protected tokens.";

    [ObservableProperty]
    private string _promptProfileOutputRules = "Return translated content only.";

    [ObservableProperty]
    private ReviewChapterRowViewModel? _selectedReviewChapter;

    [ObservableProperty]
    private ReviewChapterRowViewModel? _selectedReviewEditorChapter;

    [ObservableProperty]
    private string _reviewQueueSearchText = string.Empty;

    [ObservableProperty]
    private string _reviewQueueStatusFilter = "All";

    [ObservableProperty]
    private string _reviewEditorTitle = "No chapter open";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReviewEditorWordCount))]
    [NotifyPropertyChangedFor(nameof(ReviewEditorCharacterCount))]
    private string _reviewEditorText = string.Empty;

    [ObservableProperty]
    private bool _reviewEditorIsReadOnly = true;

    [ObservableProperty]
    private string _reviewAutosaveStatus = string.Empty;

    [ObservableProperty]
    private ReviewPatchRowViewModel? _selectedReviewPatch;

    [ObservableProperty]
    private string _reviewPatchFind = string.Empty;

    [ObservableProperty]
    private string _reviewPatchReplace = string.Empty;

    [ObservableProperty]
    private string _reviewPatchReason = string.Empty;

    [ObservableProperty]
    private string _reviewPatchSegment = string.Empty;

    [ObservableProperty]
    private string _reviewPatchPreview = string.Empty;

    [ObservableProperty]
    private ReviewVersionRowViewModel? _selectedReviewVersion;

    [ObservableProperty]
    private string _reviewFindText = string.Empty;

    [ObservableProperty]
    private string _reviewReplaceText = string.Empty;

    [ObservableProperty]
    private string _reviewEditorToolStatus = string.Empty;

    [ObservableProperty]
    private string _aiReviewStatus = string.Empty;

    [ObservableProperty]
    private string _reviewQualityStatus = string.Empty;

    [ObservableProperty]
    private bool _exportApprovedOnly = true;

    [ObservableProperty]
    private bool _exportAllTranslated;

    [ObservableProperty]
    private bool _exportPerChapterFiles = true;

    [ObservableProperty]
    private bool _exportMergedNovel = true;

    [ObservableProperty]
    private string _exportTargetDirectory = string.Empty;

    [ObservableProperty]
    private string _exportResultText = string.Empty;

    [ObservableProperty]
    private bool _exportEpubIncludeCover = true;

    [ObservableProperty]
    private string _stabilizationStatus = "Crash recovery is active.";

    [ObservableProperty]
    private string _appLogsText = string.Empty;

    private DictionaryProtectionResult? _lastDictionaryProtection;
    private ReviewChapter? _openReviewChapter;
    private CancellationTokenSource? _reviewAutosaveDebounce;
    private CancellationTokenSource? _externalEditorReloadDebounce;
    private FileSystemWatcher? _externalEditorWatcher;
    private bool _suppressReviewAutosave;
    private bool _suppressReviewEditorChapterSelection;
    private readonly List<ReviewChapter> _allReviewChapters = [];

    private readonly IProjectService _projectService;
    private readonly IProviderRegistry _providerRegistry;
    private readonly IProviderCatalogService _providerCatalogService;
    private readonly IProviderResolver _providerResolver;
    private readonly IProviderKeySelector _providerKeySelector;
    private readonly IProviderProfileService _providerProfileService;
    private readonly IProviderProfileImportService _providerProfileImportService;
    private readonly IPromptProfileService _promptProfileService;
    private readonly ITranslationPresetService _translationPresetService;
    private readonly IDictionaryService _dictionaryService;
    private readonly IEpubExportService _epubExportService;
    private readonly ITextExportService _textExportService;
    private readonly IReviewService _reviewService;
    private readonly IReviewQualityCheckService _reviewQualityCheckService;
    private readonly IProjectSnapshotService _projectSnapshotService;
    private readonly IAppLogService _appLogService;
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
        IProviderCatalogService providerCatalogService,
        IProviderResolver providerResolver,
        IProviderKeySelector providerKeySelector,
        IProviderProfileService providerProfileService,
        IProviderProfileImportService providerProfileImportService,
        IPromptProfileService promptProfileService,
        ITranslationPresetService translationPresetService,
        IDictionaryService dictionaryService,
        IEpubExportService epubExportService,
        ITextExportService textExportService,
        IReviewService reviewService,
        IReviewQualityCheckService reviewQualityCheckService,
        IProjectSnapshotService projectSnapshotService,
        IAppLogService appLogService,
        IChapterService chapterService,
        ISourceImportService sourceImportService,
        ISegmentService segmentService,
        ITranslationJobService translationJobService,
        IProjectDialogService projectDialogService,
        IAppSettingsService settingsService)
    {
        _projectService = projectService;
        _providerRegistry = providerRegistry;
        _providerCatalogService = providerCatalogService;
        _providerResolver = providerResolver;
        _providerKeySelector = providerKeySelector;
        _providerProfileService = providerProfileService;
        _providerProfileImportService = providerProfileImportService;
        _promptProfileService = promptProfileService;
        _translationPresetService = translationPresetService;
        _dictionaryService = dictionaryService;
        _epubExportService = epubExportService;
        _textExportService = textExportService;
        _reviewService = reviewService;
        _reviewQualityCheckService = reviewQualityCheckService;
        _projectSnapshotService = projectSnapshotService;
        _appLogService = appLogService;
        _chapterService = chapterService;
        _sourceImportService = sourceImportService;
        _segmentService = segmentService;
        _translationJobService = translationJobService;
        _projectDialogService = projectDialogService;
        _settingsService = settingsService;
        Pages = new ObservableCollection<ShellPageViewModel>(navigationService.CreatePages());
        RecentProjects = [];
        Chapters = [];
        ChapterWarnings = [];
        Segments = [];
        Providers = [];
        ProviderProfiles = [];
        PromptProfiles = [];
        TranslationPresets = [];
        Jobs = [];
        DictionaryEntries = [];
        ReviewChapters = [];
        ReviewEditorChapters = [];
        ReviewVersions = [];
        ReviewPatches = [];
        ReviewQualityIssues = [];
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

    public ObservableCollection<PromptProfileRowViewModel> PromptProfiles { get; }

    public ObservableCollection<TranslationPresetRowViewModel> TranslationPresets { get; }

    public ObservableCollection<JobRowViewModel> Jobs { get; }

    public ObservableCollection<DictionaryEntryRowViewModel> DictionaryEntries { get; }

    public ObservableCollection<ReviewChapterRowViewModel> ReviewChapters { get; }

    public ObservableCollection<ReviewChapterRowViewModel> ReviewEditorChapters { get; }

    public ObservableCollection<ReviewVersionRowViewModel> ReviewVersions { get; }

    public ObservableCollection<ReviewPatchRowViewModel> ReviewPatches { get; }

    public ObservableCollection<ReviewQualityIssueRowViewModel> ReviewQualityIssues { get; }

    public IReadOnlyList<string> ReviewQueueStatusFilters { get; } = ["All", "Translated", "Reviewing", "Approved", "Exported"];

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

    public string ReviewEditorWordCount => CountWords(ReviewEditorText).ToString("N0");

    public string ReviewEditorCharacterCount => ReviewEditorText.Length.ToString("N0");

    public Visibility ExportVisibility => IsExportPage ? Visibility.Visible : Visibility.Collapsed;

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

    private bool IsExportPage => string.Equals(CurrentPage.Title, "Export", StringComparison.Ordinal);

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
        OnPropertyChanged(nameof(ExportVisibility));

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
            _ = LoadPromptProfilesAsync();
            _ = LoadTranslationPresetsAsync();
        }

        if (IsJobsPage && CurrentProject is not null)
        {
            _ = LoadProviderProfilesAsync();
            _ = LoadPromptProfilesAsync();
            _ = LoadTranslationPresetsAsync();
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

        if (IsExportPage && CurrentProject is not null && string.IsNullOrWhiteSpace(ExportTargetDirectory))
        {
            ExportTargetDirectory = Path.Combine(CurrentProject.RootPath, "exports", "txt");
        }
    }

    partial void OnExportApprovedOnlyChanged(bool value)
    {
        if (value)
        {
            ExportAllTranslated = false;
        }
    }

    partial void OnExportAllTranslatedChanged(bool value)
    {
        if (value)
        {
            ExportApprovedOnly = false;
        }
    }

    partial void OnReviewQueueSearchTextChanged(string value)
    {
        ApplyReviewQueueFilter();
    }

    partial void OnReviewQueueStatusFilterChanged(string value)
    {
        ApplyReviewQueueFilter();
    }

    partial void OnSelectedReviewEditorChapterChanged(ReviewChapterRowViewModel? value)
    {
        if (_suppressReviewEditorChapterSelection || value is null)
        {
            return;
        }

        _ = OpenReviewChapterAsync(value);
    }

    partial void OnSelectAllChaptersChanged(bool value)
    {
        foreach (var chapter in Chapters)
        {
            chapter.IsSelected = value;
        }
    }

    partial void OnReviewEditorTextChanged(string value)
    {
        if (_suppressReviewAutosave || _openReviewChapter is null || ReviewEditorIsReadOnly)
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

    partial void OnSelectedReviewPatchChanged(ReviewPatchRowViewModel? value)
    {
        if (value is null)
        {
            return;
        }

        ReviewPatchFind = value.Patch.Find;
        ReviewPatchReplace = value.Patch.Replace;
        ReviewPatchReason = value.Patch.Reason;
        ReviewPatchSegment = value.Patch.SegmentIndex?.ToString() ?? string.Empty;
        ReviewPatchPreview = string.Empty;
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

    partial void OnSelectedPromptProfileChanged(PromptProfileRowViewModel? value)
    {
        if (value is null)
        {
            return;
        }

        PromptProfileName = value.Profile.Name;
        PromptProfileSourceLanguage = value.Profile.SourceLanguage;
        PromptProfileTargetLanguage = value.Profile.TargetLanguage;
        PromptProfileGenre = value.Profile.Genre;
        PromptProfileStylePrompt = value.Profile.StylePrompt;
        PromptProfileTerminologyRules = value.Profile.TerminologyRules;
        PromptProfileOutputRules = value.Profile.OutputRules;
    }

    partial void OnSelectedTranslationPresetChanged(TranslationPresetRowViewModel? value)
    {
        if (value is null)
        {
            return;
        }

        SelectedProviderProfile = ProviderProfiles.FirstOrDefault(profile => profile.ProfileId == value.Preset.ProviderProfileId) ?? SelectedProviderProfile;
        SelectedPromptProfile = PromptProfiles.FirstOrDefault(profile => profile.Id == value.Preset.PromptProfileId) ?? SelectedPromptProfile;
        SegmentTargetTokens = value.Preset.SegmentTargetTokens;
        SegmentMaximumTokens = value.Preset.SegmentMaximumTokens;
        SegmentIncludeOverlapContext = value.Preset.SegmentIncludeOverlapContext;
        SegmentOverlapTokenLimit = value.Preset.SegmentOverlapTokenLimit;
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
    private async Task TestSelectedProviderProfileAsync()
    {
        try
        {
            var profile = SelectedProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a provider profile first.");
            var provider = _providerResolver.Resolve(profile);
            var result = await provider.TestConnectionAsync(new TranslationProviderRequest
            {
                Profile = profile,
                KeyReference = _providerKeySelector.SelectKey(profile)
            });

            _projectDialogService.ShowInfo(result.Message, "Provider Test");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Provider Test Failed");
        }
    }

    [RelayCommand]
    private async Task AddOpenAiCompatibleProfileAsync()
    {
        await ManageSelectedProviderProfileAsync();
    }

    [RelayCommand]
    private async Task ManageSelectedProviderProfileAsync()
    {
        var result = _projectDialogService.ShowProviderProfileDialog(
            _providerCatalogService.GetCatalogs(),
            CreateProviderProfileDialogInitialValue());

        if (result is null)
        {
            return;
        }

        try
        {
            await _providerProfileService.SaveApiProfileAsync(result.ProviderId, result.Name, result.ModelId, result.BaseUrl, result.Temperature, result.MaxOutputTokens);
            await LoadProviderProfilesAsync();
            _projectDialogService.ShowInfo("Profile created. Add a protected API key before using it.", "API Profile");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "API Profile Failed");
        }
    }

    [RelayCommand]
    private async Task AddSelectedProviderKeyAsync()
    {
        await AddProviderKeyAsync(SelectedProviderProfile);
    }

    [RelayCommand]
    private async Task TranslateSelectedProviderProfileAsync()
    {
        try
        {
            var profile = SelectedProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a provider profile first.");
            var provider = _providerResolver.Resolve(profile);
            var response = await provider.TranslateAsync(new TranslationProviderRequest
            {
                SourceText = ProviderTestSourceText,
                Prompt = "Translate the user text into the project target language. Return only the translation.",
                Profile = profile,
                KeyReference = _providerKeySelector.SelectKey(profile)
            });

            ProviderTestResult = response.TranslatedText;
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Provider Translation Failed");
        }
    }

    [RelayCommand]
    private async Task AddProviderKeyAsync(ProviderRowViewModel? profile)
    {
        if (profile?.ProfileId is null)
        {
            return;
        }

        var result = _projectDialogService.ShowProviderKeyDialog(profile.ProviderId, profile.DisplayName);
        if (result is null)
        {
            return;
        }

        try
        {
            var displayName = $"{profile.DisplayName} Key {profile.Profile?.KeyPool.Count + 1 ?? 1}";
            await _providerProfileService.AddProtectedKeyAsync(profile.ProfileId.Value, displayName, result.Secret, 1);
            await LoadProviderProfilesAsync();
            _projectDialogService.ShowInfo("API key was saved as a protected reference.", "Add API Key");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Add API Key Failed");
        }
    }

    private ProviderProfileDialogResult CreateProviderProfileDialogInitialValue()
    {
        var profile = SelectedProviderProfile?.Profile;
        if (profile is null)
        {
            return new ProviderProfileDialogResult(
                "openai",
                "OpenAI",
                ProviderModelId,
                "https://api.openai.com/v1",
                null,
                null);
        }

        var settings = ParseProviderProfileSettings(profile.SettingsJson);
        return new ProviderProfileDialogResult(
            profile.ProviderId,
            profile.Name,
            string.IsNullOrWhiteSpace(profile.ModelId) ? ProviderModelId : profile.ModelId,
            string.IsNullOrWhiteSpace(settings.BaseUrl) ? GetDefaultProviderBaseUrl(profile.ProviderId) : settings.BaseUrl,
            settings.Temperature,
            settings.MaxOutputTokens);
    }

    private static string GetDefaultProviderBaseUrl(string providerId)
    {
        return providerId.Trim().ToLowerInvariant() switch
        {
            "gemini" => "https://generativelanguage.googleapis.com/v1beta",
            "baidu" => "https://fanyi-api.baidu.com",
            _ => "https://api.openai.com/v1"
        };
    }

    private static (string BaseUrl, double? Temperature, int? MaxOutputTokens) ParseProviderProfileSettings(string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return (string.Empty, null, null);
        }

        try
        {
            using var document = JsonDocument.Parse(settingsJson);
            var root = document.RootElement;
            var baseUrl = root.TryGetProperty("baseUrl", out var baseUrlProperty) && baseUrlProperty.ValueKind == JsonValueKind.String
                ? baseUrlProperty.GetString() ?? string.Empty
                : string.Empty;
            var temperature = root.TryGetProperty("temperature", out var temperatureProperty) && temperatureProperty.TryGetDouble(out var parsedTemperature)
                ? parsedTemperature
                : (double?)null;
            var maxOutputTokens = root.TryGetProperty("maxOutputTokens", out var maxOutputTokensProperty) && maxOutputTokensProperty.TryGetInt32(out var parsedMaxOutputTokens)
                ? parsedMaxOutputTokens
                : (int?)null;

            return (baseUrl, temperature, maxOutputTokens);
        }
        catch
        {
            return (string.Empty, null, null);
        }
    }

    [RelayCommand]
    private async Task DeleteProviderProfileAsync(ProviderRowViewModel? profile)
    {
        if (profile?.ProfileId is null)
        {
            return;
        }

        try
        {
            await _providerProfileService.DeleteProfileAsync(profile.ProfileId.Value);
            await LoadProviderProfilesAsync();
            ProviderTestResult = string.Empty;
            _projectDialogService.ShowInfo("Provider profile deleted.", "Delete Provider Profile");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Provider Profile Failed");
        }
    }

    [RelayCommand]
    private async Task SavePromptProfileAsync()
    {
        try
        {
            var profile = (SelectedPromptProfile?.Profile ?? new PromptProfile()) with
            {
                Name = PromptProfileName.Trim(),
                SourceLanguage = PromptProfileSourceLanguage.Trim(),
                TargetLanguage = PromptProfileTargetLanguage.Trim(),
                Genre = PromptProfileGenre.Trim(),
                StylePrompt = PromptProfileStylePrompt.Trim(),
                TerminologyRules = PromptProfileTerminologyRules.Trim(),
                OutputRules = PromptProfileOutputRules.Trim()
            };

            await _promptProfileService.SaveProfileAsync(profile);
            await LoadPromptProfilesAsync();
            _projectDialogService.ShowInfo("Prompt profile saved.", "Prompt Profiles");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Prompt Profile Failed");
        }
    }

    [RelayCommand]
    private async Task CreateTranslationPresetAsync()
    {
        try
        {
            var provider = SelectedProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a provider profile first.");
            var prompt = SelectedPromptProfile?.Profile
                ?? throw new InvalidOperationException("Select a prompt profile first.");

            var preset = new TranslationPreset
            {
                Name = $"{provider.Name} + {prompt.Name}",
                ProviderProfileId = provider.Id,
                PromptProfileId = prompt.Id,
                SegmentTargetTokens = SegmentTargetTokens,
                SegmentMaximumTokens = SegmentMaximumTokens,
                SegmentIncludeOverlapContext = SegmentIncludeOverlapContext,
                SegmentOverlapTokenLimit = SegmentOverlapTokenLimit,
                DictionarySettings = new DictionarySettings
                {
                    UseProjectDictionary = prompt.UseProjectDictionary,
                    UseContextHints = prompt.UseContextHints
                }
            };

            await _translationPresetService.SavePresetAsync(preset);
            await LoadTranslationPresetsAsync();
            _projectDialogService.ShowInfo("Translation preset saved.", "Translation Presets");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Translation Preset Failed");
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
            _projectDialogService.ShowInfo("Fallback style prompt was saved.", "Prompt Settings");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Prompt Settings Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CreateProjectSnapshotAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var snapshot = await _projectSnapshotService.CreateSnapshotAsync(CurrentProject);
            StabilizationStatus = $"Snapshot created: {snapshot.SnapshotPath} ({snapshot.FileCount} files).";
            _projectDialogService.ShowInfo("Project snapshot was created.", "Project Snapshot");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Snapshot Failed");
        }
    }

    [RelayCommand]
    private async Task LoadAppLogsAsync()
    {
        try
        {
            var logs = await _appLogService.LoadRecentLogsAsync(CurrentProject);
            AppLogsText = logs.Count == 0
                ? "No logs were found."
                : string.Join($"{Environment.NewLine}{Environment.NewLine}", logs.Select(log => $"== {log.DisplayName} =={Environment.NewLine}{log.Text.Trim()}"));
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Load Logs Failed");
        }
    }

    [RelayCommand]
    private async Task ResetSettingsAsync()
    {
        try
        {
            await _settingsService.ResetAsync();
            await LoadPromptSettingsAsync();
            StabilizationStatus = "Settings reset to defaults.";
            _projectDialogService.ShowInfo("Settings were reset to defaults.", "Reset Settings");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reset Settings Failed");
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
            _allReviewChapters.Clear();
            _allReviewChapters.AddRange(await _reviewService.LoadReviewQueueAsync(CurrentProject));
            RefreshReviewEditorChapterOptions();
            ApplyReviewQueueFilter();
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
            if (_openReviewChapter is not null
                && _openReviewChapter.ChapterNumber != chapter.Chapter.ChapterNumber
                && !ReviewEditorIsReadOnly)
            {
                CancelReviewAutosaveDebounce();
                await SaveOpenReviewChapterAsync("Saved before switching");
            }

            CancelReviewAutosaveDebounce();
            StopExternalEditorWatcher();
            _openReviewChapter = chapter.Chapter;
            await EnsureReviewEditorChapterOptionsAsync(chapter.Chapter);
            var text = await _reviewService.LoadDraftTextAsync(CurrentProject, chapter.Chapter.ChapterNumber);
            SyncSelectedReviewEditorChapter(chapter.Chapter.ChapterNumber);
            ReviewEditorTitle = $"{chapter.Number} - {chapter.Title}";
            ReviewEditorIsReadOnly = chapter.Chapter.IsApprovedLocked;
            ReviewAutosaveStatus = chapter.Chapter.IsApprovedLocked ? "Approved and locked" : "Ready";
            _suppressReviewAutosave = true;
            ReviewEditorText = text;
            _suppressReviewAutosave = false;
            ReviewEditorToolStatus = string.Empty;
            await LoadReviewVersionsAsync(chapter.Chapter.ChapterNumber);
            await LoadReviewPatchesAsync(chapter.Chapter.ChapterNumber);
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

            var quality = _reviewQualityCheckService.CheckText(_openReviewChapter.ChapterNumber, _openReviewChapter.Title, ReviewEditorText);
            ApplyReviewQualityResult(quality, "current chapter");
            if (quality.HasIssues && !_projectDialogService.ShowConfirmation(
                $"Quality check found {quality.IssueCount} possible leftover Chinese text issue(s). Approve anyway?",
                "Approve Chapter"))
            {
                return;
            }

            var approved = await _reviewService.ApproveChapterAsync(CurrentProject, _openReviewChapter.ChapterNumber);
            _openReviewChapter = approved;
            ReviewEditorIsReadOnly = true;
            ReviewAutosaveStatus = "Approved and locked";
            await LoadReviewVersionsAsync(approved.ChapterNumber);
            await LoadReviewQueueAsync();
            SyncSelectedReviewEditorChapter(approved.ChapterNumber);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Approve Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CheckCurrentReviewQualityAsync()
    {
        if (_openReviewChapter is null)
        {
            ReviewQualityStatus = "Open a review chapter before checking current text.";
            return;
        }

        try
        {
            var result = _reviewQualityCheckService.CheckText(_openReviewChapter.ChapterNumber, _openReviewChapter.Title, ReviewEditorText);
            ApplyReviewQualityResult(result, "current chapter");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Review Quality Check Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CheckAllReviewQualityAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var result = await _reviewQualityCheckService.CheckAllAsync(CurrentProject);
            ApplyReviewQualityResult(result, "review queue");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Review Quality Check Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task MarkReviewingAsync(ReviewChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var updated = await _reviewService.MarkReviewingAsync(CurrentProject, chapter.Chapter.ChapterNumber);
            ReplaceReviewChapter(updated);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Mark Reviewing Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ApproveReviewQueueChapterAsync(ReviewChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var approved = await _reviewService.ApproveChapterAsync(CurrentProject, chapter.Chapter.ChapterNumber);
            ReplaceReviewChapter(approved);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Approve Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RejectReviewChapterAsync(ReviewChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        var reason = _projectDialogService.ShowTextInput("Reject Chapter", "Reason", chapter.Chapter.ReviewNote);

        if (reason is null)
        {
            return;
        }

        try
        {
            var updated = await _reviewService.RejectChapterAsync(CurrentProject, chapter.Chapter.ChapterNumber, reason);
            ReplaceReviewChapter(updated);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reject Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ReopenReviewChapterAsync(ReviewChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var updated = await _reviewService.ReopenChapterAsync(CurrentProject, chapter.Chapter.ChapterNumber);
            ReplaceReviewChapter(updated);

            if (_openReviewChapter?.ChapterNumber == updated.ChapterNumber)
            {
                _openReviewChapter = updated;
                ReviewEditorIsReadOnly = false;
                ReviewAutosaveStatus = "Reopened";
                await LoadReviewVersionsAsync(updated.ChapterNumber);
            }
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reopen Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteReviewChapterAsync(ReviewChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Delete review chapter {chapter.Number} and its draft, final text, versions, and patches?", "Delete Review Chapter"))
        {
            return;
        }

        try
        {
            await _reviewService.DeleteReviewChapterAsync(CurrentProject, chapter.Chapter.ChapterNumber);
            RemoveReviewChapterFromUi(chapter.Chapter.ChapterNumber);
            _projectDialogService.ShowInfo("Review chapter deleted.", "Delete Review Chapter");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Review Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ClearReviewQueueAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation("Clear all review chapters, drafts, final texts, versions, and patches?", "Clear Review Queue"))
        {
            return;
        }

        try
        {
            await _reviewService.ClearReviewQueueAsync(CurrentProject);
            _allReviewChapters.Clear();
            ReviewChapters.Clear();
            ReviewEditorChapters.Clear();
            ClearOpenReviewEditor();
            _projectDialogService.ShowInfo("Review queue cleared.", "Clear Review Queue");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Clear Review Queue Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CreateReviewPatchAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        try
        {
            await _reviewService.CreatePatchAsync(CurrentProject, BuildReviewPatch(_openReviewChapter.ChapterNumber));
            ClearReviewPatchForm();
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Review Patch Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task UpdateReviewPatchAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || SelectedReviewPatch is null)
        {
            return;
        }

        try
        {
            await _reviewService.UpdatePatchAsync(CurrentProject, BuildReviewPatch(_openReviewChapter.ChapterNumber) with
            {
                Id = SelectedReviewPatch.Id,
                CreatedAtUtc = SelectedReviewPatch.Patch.CreatedAtUtc
            });
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Update Review Patch Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task PreviewReviewPatchAsync()
    {
        if (CurrentProject is null || SelectedReviewPatch is null)
        {
            return;
        }

        try
        {
            var preview = await _reviewService.PreviewPatchAsync(CurrentProject, SelectedReviewPatch.Id);
            ReviewPatchPreview = preview.Warnings.Count == 0
                ? preview.DiffText
                : $"{preview.DiffText}{Environment.NewLine}{Environment.NewLine}Warnings: {string.Join(" ", preview.Warnings)}";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Preview Review Patch Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task AcceptReviewPatchAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || SelectedReviewPatch is null)
        {
            return;
        }

        try
        {
            await _reviewService.AcceptPatchAsync(CurrentProject, SelectedReviewPatch.Id);
            ReviewEditorText = await _reviewService.LoadDraftTextAsync(CurrentProject, _openReviewChapter.ChapterNumber);
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
            await LoadReviewVersionsAsync(_openReviewChapter.ChapterNumber);
            ReviewPatchPreview = "Patch applied.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Accept Review Patch Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RejectReviewPatchAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || SelectedReviewPatch is null)
        {
            return;
        }

        try
        {
            await _reviewService.RejectPatchAsync(CurrentProject, SelectedReviewPatch.Id, "Rejected in editor.");
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
            ReviewPatchPreview = "Patch rejected.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reject Review Patch Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteReviewPatchAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || SelectedReviewPatch is null)
        {
            return;
        }

        try
        {
            await _reviewService.DeletePatchAsync(CurrentProject, SelectedReviewPatch.Id);
            ClearReviewPatchForm();
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
            ReviewPatchPreview = "Patch deleted.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Review Patch Failed");
        }
    }

    [RelayCommand]
    private void FindInReviewText()
    {
        if (string.IsNullOrWhiteSpace(ReviewFindText))
        {
            ReviewEditorToolStatus = "Enter text to find.";
            return;
        }

        var index = ReviewEditorText.IndexOf(ReviewFindText, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            ReviewEditorToolStatus = "No match.";
            return;
        }

        var line = ReviewEditorText[..index].Count(character => character == '\n') + 1;
        ReviewEditorToolStatus = $"Found at line {line}, character {index + 1}.";
    }

    [RelayCommand]
    private void ReplaceNextInReviewText()
    {
        if (ReviewEditorIsReadOnly || string.IsNullOrWhiteSpace(ReviewFindText))
        {
            return;
        }

        var index = ReviewEditorText.IndexOf(ReviewFindText, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            ReviewEditorToolStatus = "No match.";
            return;
        }

        ReviewEditorText = string.Concat(ReviewEditorText.AsSpan(0, index), ReviewReplaceText, ReviewEditorText.AsSpan(index + ReviewFindText.Length));
        ReviewEditorToolStatus = "Replaced 1 match.";
    }

    [RelayCommand]
    private void ReplaceAllInReviewText()
    {
        if (ReviewEditorIsReadOnly || string.IsNullOrWhiteSpace(ReviewFindText))
        {
            return;
        }

        var count = CountOccurrences(ReviewEditorText, ReviewFindText);
        if (count == 0)
        {
            ReviewEditorToolStatus = "No match.";
            return;
        }

        ReviewEditorText = ReviewEditorText.Replace(ReviewFindText, ReviewReplaceText, StringComparison.OrdinalIgnoreCase);
        ReviewEditorToolStatus = $"Replaced {count} match(es).";
    }

    [RelayCommand]
    private void GoToReviewLine()
    {
        var value = _projectDialogService.ShowTextInput("Go To Line", "Line number", "1");

        if (!int.TryParse(value, out var requestedLine) || requestedLine <= 0)
        {
            return;
        }

        var lines = ReviewEditorText.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var line = Math.Min(requestedLine, Math.Max(lines.Length, 1));
        var preview = lines.Length == 0 ? string.Empty : lines[line - 1].Trim();
        ReviewEditorToolStatus = $"Line {line}: {preview}";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RestoreReviewVersionAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || SelectedReviewVersion is null)
        {
            return;
        }

        try
        {
            var updated = await _reviewService.RestoreVersionAsync(CurrentProject, _openReviewChapter.ChapterNumber, SelectedReviewVersion.Version.Id);
            _openReviewChapter = updated;
            ReplaceReviewChapter(updated);
            _suppressReviewAutosave = true;
            ReviewEditorText = await _reviewService.LoadDraftTextAsync(CurrentProject, updated.ChapterNumber);
            _suppressReviewAutosave = false;
            ReviewEditorIsReadOnly = updated.IsApprovedLocked;
            ReviewAutosaveStatus = "Version restored";
            await LoadReviewVersionsAsync(updated.ChapterNumber);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Restore Version Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task OpenExternalEditorAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        try
        {
            await SaveOpenReviewChapterAsync("Saved before external edit");
            await _reviewService.CreateVersionAsync(CurrentProject, _openReviewChapter.ChapterNumber, ReviewVersionType.ManualEdit, "Before external editor launch", Environment.UserName);
            StartExternalEditorWatcher(_openReviewChapter);

            Process.Start(new ProcessStartInfo
            {
                FileName = _openReviewChapter.DraftPath,
                UseShellExecute = true
            });

            ReviewAutosaveStatus = "External editor opened";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open External Editor Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task OpenHtmlReaderAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        try
        {
            await SaveOpenReviewChapterAsync("Saved before reader");
            var readerPath = await WriteTemporaryReaderHtmlAsync(_openReviewChapter, ReviewEditorText);
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = readerPath,
                UseShellExecute = true
            });

            if (process is not null)
            {
                process.EnableRaisingEvents = true;
                process.Exited += (_, _) => DeleteTemporaryReaderFile(readerPath);
            }

            ReviewEditorToolStatus = "Opened reader HTML.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open Reader Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task GenerateAiReviewPatchesAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        try
        {
            var profile = SelectedProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a provider profile before running AI review.");
            var key = _providerKeySelector.SelectKey(profile)
                ?? throw new InvalidOperationException("No enabled provider key is available for this profile.");
            var provider = _providerResolver.Resolve(profile);
            AiReviewStatus = "AI review running...";

            var response = await provider.TranslateAsync(new TranslationProviderRequest
            {
                SourceText = ReviewEditorText,
                Prompt = BuildAiReviewPrompt(),
                Profile = profile,
                KeyReference = key,
                Temperature = profile.Temperature ?? 0.2,
                MaxOutputTokens = profile.MaxOutputTokens
            });

            var patches = ParseAiReviewPatches(response.TranslatedText, _openReviewChapter.ChapterNumber, ReviewEditorText);

            if (patches.Count == 0)
            {
                AiReviewStatus = "AI review returned no safe patch.";
                _projectDialogService.ShowInfo("AI review returned no patch whose find text exists in this chapter.", "AI Review");
                return;
            }

            foreach (var patch in patches)
            {
                await _reviewService.CreatePatchAsync(CurrentProject, patch);
            }

            await _reviewService.CreateVersionAsync(CurrentProject, _openReviewChapter.ChapterNumber, ReviewVersionType.AIReviewPatch, $"AI review generated {patches.Count} patch(es).", profile.Name);
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
            await LoadReviewVersionsAsync(_openReviewChapter.ChapterNumber);
            AiReviewStatus = $"AI review generated {patches.Count} patch(es).";
        }
        catch (Exception ex)
        {
            AiReviewStatus = "AI review failed.";
            _projectDialogService.ShowError(ex.Message, "AI Review Failed");
        }
    }

    [RelayCommand]
    private void SelectExportFolder()
    {
        var folder = _projectDialogService.ShowSelectExportFolderDialog();

        if (folder is not null)
        {
            ExportTargetDirectory = folder;
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ExportTxtAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var result = await _textExportService.ExportAsync(CurrentProject, new TextExportOptions
            {
                Scope = ExportAllTranslated ? TextExportScope.AllTranslated : TextExportScope.ApprovedOnly,
                ExportPerChapterFiles = ExportPerChapterFiles,
                ExportMergedNovel = ExportMergedNovel,
                TargetDirectory = string.IsNullOrWhiteSpace(ExportTargetDirectory) ? null : ExportTargetDirectory
            });

            ExportResultText = $"Exported {result.ChapterCount} chapter(s) to {result.ExportedFiles.Count} TXT file(s).{Environment.NewLine}{string.Join(Environment.NewLine, result.ExportedFiles)}";
            _projectDialogService.ShowInfo($"Exported {result.ChapterCount} chapter(s).", "TXT Export");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "TXT Export Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ExportEpubAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var exportRoot = string.IsNullOrWhiteSpace(ExportTargetDirectory)
                ? Path.Combine(CurrentProject.RootPath, "exports", "epub")
                : ExportTargetDirectory;
            var epubPath = Path.Combine(exportRoot, SanitizeExportFileName(CurrentProject.Metadata.Title) + ".epub");
            var result = await _epubExportService.ExportAsync(CurrentProject, new EpubExportOptions
            {
                TargetFilePath = epubPath,
                IncludeCoverIfValid = ExportEpubIncludeCover
            });

            ExportResultText = $"Exported EPUB for {result.ChapterCount} chapter(s).{Environment.NewLine}{string.Join(Environment.NewLine, result.ExportedFiles)}";

            if (result.Warnings.Count > 0)
            {
                ExportResultText += $"{Environment.NewLine}{Environment.NewLine}Warnings:{Environment.NewLine}{string.Join(Environment.NewLine, result.Warnings)}";
            }

            _projectDialogService.ShowInfo($"Exported EPUB for {result.ChapterCount} chapter(s).", "EPUB Export");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "EPUB Export Failed");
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
            var (profile, promptProfile) = await ResolveTranslationConfigurationAsync();
            var existingJobs = await _translationJobService.LoadJobsAsync(CurrentProject);
            if (HasExistingActiveOrCompletedTranslateJob(existingJobs, chapter.SourceFilePath))
            {
                _projectDialogService.ShowInfo("A pending, running, paused, failed, or completed translate job already exists for this chapter.", "Create Translate Job");
                return;
            }

            var job = await _translationJobService.CreateTranslateJobAsync(CurrentProject, chapter.SourceFilePath, profile, promptProfile);
            Jobs.Insert(0, new JobRowViewModel(job));
            NavigateTo("Jobs");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Translate Job Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CreateTranslateJobsForAllChaptersAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            if (Chapters.Count == 0)
            {
                await LoadChapterCatalogAsync();
            }

            if (Chapters.Count == 0)
            {
                throw new InvalidOperationException("Import and process chapters before creating translation jobs.");
            }

            var (profile, promptProfile) = await ResolveTranslationConfigurationAsync();
            var selectedChapters = Chapters.Where(chapter => chapter.IsSelected).ToList();
            if (selectedChapters.Count == 0)
            {
                selectedChapters = Chapters.ToList();
            }

            var existingJobs = await _translationJobService.LoadJobsAsync(CurrentProject);
            var skippedExisting = 0;
            var skippedMissingPlan = 0;
            var failed = new List<string>();
            var includedChapterPaths = new List<string>();

            foreach (var chapter in selectedChapters)
            {
                if (HasExistingActiveOrCompletedTranslateJob(existingJobs, chapter.SourceFilePath))
                {
                    skippedExisting++;
                    continue;
                }

                var plan = await _segmentService.LoadPlanAsync(CurrentProject, chapter.SourceFilePath);
                if (plan is null)
                {
                    skippedMissingPlan++;
                    continue;
                }

                includedChapterPaths.Add(chapter.SourceFilePath);
            }

            if (includedChapterPaths.Count > 0)
            {
                try
                {
                    _ = await _translationJobService.CreateTranslateJobAsync(CurrentProject, includedChapterPaths, profile, promptProfile);
                }
                catch (Exception ex)
                {
                    failed.Add(ex.Message);
                }
            }

            await LoadJobsAsync();
            NavigateTo("Jobs");

            var message = $"Created {(includedChapterPaths.Count > 0 && failed.Count == 0 ? 1 : 0)} translate job for {includedChapterPaths.Count} chapter(s). Skipped {skippedExisting} chapter(s) with existing jobs and {skippedMissingPlan} chapter(s) without current segment plans.";
            if (failed.Count > 0)
            {
                message += $"{Environment.NewLine}{Environment.NewLine}Failures:{Environment.NewLine}{string.Join(Environment.NewLine, failed.Take(10))}";
            }

            _projectDialogService.ShowInfo(message, "Create All Translate Jobs");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create All Translate Jobs Failed");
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

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteSelectedJobAsync(JobRowViewModel? job)
    {
        if (CurrentProject is null || job is null)
        {
            return;
        }

        try
        {
            await _translationJobService.DeleteJobAsync(CurrentProject, job.Id);
            Jobs.Remove(job);
            _projectDialogService.ShowInfo("Deleted the translation job and its generated segment output.", "Delete Job");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Job Failed");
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
    private async Task AutoProcessChaptersAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var result = await _chapterService.AutoProcessChaptersAsync(CurrentProject);
            await LoadChapterCatalogAsync();

            var segmentPlansCreated = 0;
            var segmentSettings = CreateSegmentSettings();

            foreach (var chapter in Chapters.ToList())
            {
                await _segmentService.CreatePlanAsync(CurrentProject, chapter.SourceFilePath, segmentSettings);
                segmentPlansCreated++;
            }

            _projectDialogService.ShowInfo(
                $"Processed {result.FinalChapterCount} chapter file(s). Split {result.MergedFilesSplit} merged file(s), created {result.CreatedChapterFiles} chapter file(s), renamed {result.RenamedChapterFiles} file(s), and generated {segmentPlansCreated} segment plan(s).",
                "Auto Process Chapters");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Auto Process Chapters Failed");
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
    private async Task DeleteChapterAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        try
        {
            var result = await _chapterService.DeleteChapterAsync(CurrentProject, chapter.SourceFilePath);
            await LoadChapterCatalogAsync();
            _projectDialogService.ShowInfo(
                $"Deleted {Path.GetFileName(result.DeletedFilePath)}. Backup saved to {result.BackupFilePath}.",
                "Delete Chapter");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Chapter Failed");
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

    private async Task<(AITranslateStudio.Core.Providers.ProviderProfile Profile, PromptProfile PromptProfile)> ResolveTranslationConfigurationAsync()
    {
        var profiles = await _providerProfileService.LoadProfilesAsync();
        var selectedProfileId = SelectedProviderProfile?.ProfileId;
        var profile = selectedProfileId is null
            ? profiles.FirstOrDefault(profile => profile.IsEnabled && !string.Equals(profile.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase))
            : profiles.FirstOrDefault(profile => profile.Id == selectedProfileId.Value);

        if (profile is null)
        {
            throw new InvalidOperationException("Create and select a real provider profile before creating translation jobs.");
        }

        if (string.Equals(profile.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Select a real provider profile before creating production translation jobs.");
        }

        var promptProfile = SelectedPromptProfile?.Profile
            ?? (await _promptProfileService.EnsureDefaultProfilesAsync()).First();

        return (profile, promptProfile);
    }

    private static bool HasExistingActiveOrCompletedTranslateJob(IReadOnlyList<AITranslateStudio.Core.Jobs.TranslationJob> jobs, string chapterSourceFilePath)
    {
        var fullPath = Path.GetFullPath(chapterSourceFilePath);
        return jobs.Any(job =>
            job.JobType == AITranslateStudio.Core.Jobs.TranslationJobType.Translate
            && job.Status != AITranslateStudio.Core.Jobs.TranslationJobStatus.Cancelled
            && GetJobChapterPaths(job).Any(path => string.Equals(Path.GetFullPath(path), fullPath, StringComparison.OrdinalIgnoreCase)));
    }

    private static IReadOnlyList<string> GetJobChapterPaths(AITranslateStudio.Core.Jobs.TranslationJob job)
    {
        if (job.ChapterSourceFilePaths.Count > 0)
        {
            return job.ChapterSourceFilePaths;
        }

        return string.IsNullOrWhiteSpace(job.ChapterSourceFilePath) ? [] : [job.ChapterSourceFilePath];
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
        var previousSelection = SelectedProviderProfile?.ProfileId;
        ProviderProfiles.Clear();

        foreach (var profile in await _providerProfileService.LoadProfilesAsync())
        {
            ProviderProfiles.Add(new ProviderRowViewModel(profile));
        }

        SelectedProviderProfile = ProviderProfiles.FirstOrDefault(profile => profile.ProfileId == previousSelection)
            ?? ProviderProfiles.FirstOrDefault();
    }

    private async Task LoadPromptProfilesAsync()
    {
        var previousSelection = SelectedPromptProfile?.Id;
        PromptProfiles.Clear();

        foreach (var profile in await _promptProfileService.EnsureDefaultProfilesAsync())
        {
            PromptProfiles.Add(new PromptProfileRowViewModel(profile));
        }

        SelectedPromptProfile = PromptProfiles.FirstOrDefault(profile => profile.Id == previousSelection)
            ?? PromptProfiles.FirstOrDefault();
    }

    private async Task LoadTranslationPresetsAsync()
    {
        var previousSelection = SelectedTranslationPreset?.Id;
        var providerProfiles = await _providerProfileService.LoadProfilesAsync();
        var promptProfiles = await _promptProfileService.EnsureDefaultProfilesAsync();
        TranslationPresets.Clear();

        foreach (var preset in await _translationPresetService.LoadPresetsAsync())
        {
            var providerName = providerProfiles.FirstOrDefault(profile => profile.Id == preset.ProviderProfileId)?.Name ?? "(missing provider)";
            var promptName = promptProfiles.FirstOrDefault(profile => profile.Id == preset.PromptProfileId)?.Name ?? "(missing prompt)";
            TranslationPresets.Add(new TranslationPresetRowViewModel(preset, providerName, promptName));
        }

        SelectedTranslationPreset = TranslationPresets.FirstOrDefault(preset => preset.Id == previousSelection)
            ?? TranslationPresets.FirstOrDefault();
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

    private void ApplyReviewQueueFilter()
    {
        var query = ReviewQueueSearchText.Trim();
        var statusFilter = ReviewQueueStatusFilter;
        ReviewChapters.Clear();

        foreach (var chapter in _allReviewChapters
            .Where(chapter => string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase)
                || string.Equals(chapter.Status.ToString(), statusFilter, StringComparison.OrdinalIgnoreCase))
            .Where(chapter => string.IsNullOrWhiteSpace(query)
                || chapter.ChapterNumber.ToString("0000").Contains(query, StringComparison.OrdinalIgnoreCase)
                || chapter.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || chapter.ReviewNote.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(chapter => chapter.ChapterNumber))
        {
            ReviewChapters.Add(new ReviewChapterRowViewModel(chapter));
        }
    }

    private void RefreshReviewEditorChapterOptions()
    {
        var selectedChapterNumber = _openReviewChapter?.ChapterNumber ?? SelectedReviewEditorChapter?.Chapter.ChapterNumber;
        _suppressReviewEditorChapterSelection = true;
        ReviewEditorChapters.Clear();

        foreach (var chapter in _allReviewChapters.OrderBy(chapter => chapter.ChapterNumber))
        {
            ReviewEditorChapters.Add(new ReviewChapterRowViewModel(chapter));
        }

        SelectedReviewEditorChapter = selectedChapterNumber is null
            ? null
            : ReviewEditorChapters.FirstOrDefault(chapter => chapter.Chapter.ChapterNumber == selectedChapterNumber);
        _suppressReviewEditorChapterSelection = false;
    }

    private async Task EnsureReviewEditorChapterOptionsAsync(ReviewChapter currentChapter)
    {
        if (CurrentProject is null)
        {
            return;
        }

        if (_allReviewChapters.Count <= 1
            || _allReviewChapters.All(chapter => chapter.ChapterNumber != currentChapter.ChapterNumber))
        {
            _allReviewChapters.Clear();
            _allReviewChapters.AddRange(await _reviewService.LoadReviewQueueAsync(CurrentProject));
            if (_allReviewChapters.All(chapter => chapter.ChapterNumber != currentChapter.ChapterNumber))
            {
                _allReviewChapters.Add(currentChapter);
            }

            ApplyReviewQueueFilter();
        }

        RefreshReviewEditorChapterOptions();
    }

    private void SyncSelectedReviewEditorChapter(int chapterNumber)
    {
        _suppressReviewEditorChapterSelection = true;
        SelectedReviewEditorChapter = ReviewEditorChapters.FirstOrDefault(chapter => chapter.Chapter.ChapterNumber == chapterNumber);
        _suppressReviewEditorChapterSelection = false;
    }

    private void ReplaceReviewChapter(ReviewChapter chapter)
    {
        var existing = _allReviewChapters.FindIndex(existing => existing.ChapterNumber == chapter.ChapterNumber);

        if (existing >= 0)
        {
            _allReviewChapters[existing] = chapter;
        }
        else
        {
            _allReviewChapters.Add(chapter);
        }

        ApplyReviewQueueFilter();
        RefreshReviewEditorChapterOptions();
    }

    private void RemoveReviewChapterFromUi(int chapterNumber)
    {
        _allReviewChapters.RemoveAll(chapter => chapter.ChapterNumber == chapterNumber);
        ApplyReviewQueueFilter();
        RefreshReviewEditorChapterOptions();

        if (_openReviewChapter?.ChapterNumber == chapterNumber)
        {
            ClearOpenReviewEditor();
        }
    }

    private void ClearOpenReviewEditor()
    {
        CancelReviewAutosaveDebounce();
        StopExternalEditorWatcher();
        _openReviewChapter = null;
        _suppressReviewAutosave = true;
        ReviewEditorTitle = "No chapter open";
        ReviewEditorText = string.Empty;
        _suppressReviewAutosave = false;
        ReviewEditorIsReadOnly = true;
        ReviewAutosaveStatus = string.Empty;
        ReviewEditorToolStatus = string.Empty;
        ReviewVersions.Clear();
        ReviewPatches.Clear();
        ReviewQualityIssues.Clear();
        ReviewQualityStatus = string.Empty;
        ClearReviewPatchForm();
        _suppressReviewEditorChapterSelection = true;
        SelectedReviewEditorChapter = null;
        _suppressReviewEditorChapterSelection = false;
    }

    private void ApplyReviewQualityResult(ReviewQualityCheckResult result, string scope)
    {
        ReviewQualityIssues.Clear();
        foreach (var issue in result.Issues.Take(200))
        {
            ReviewQualityIssues.Add(new ReviewQualityIssueRowViewModel(issue));
        }

        ReviewQualityStatus = result.HasIssues
            ? $"Checked {result.CheckedChapterCount} chapter(s) in {scope}. Found {result.IssueCount} possible leftover Chinese text issue(s). Showing first {ReviewQualityIssues.Count}."
            : $"Checked {result.CheckedChapterCount} chapter(s) in {scope}. No leftover Chinese text found.";
    }

    private void StartExternalEditorWatcher(ReviewChapter chapter)
    {
        StopExternalEditorWatcher();

        var directory = Path.GetDirectoryName(chapter.DraftPath);
        var fileName = Path.GetFileName(chapter.DraftPath);

        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        _externalEditorWatcher = new FileSystemWatcher(directory, fileName)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            EnableRaisingEvents = true
        };
        _externalEditorWatcher.Changed += OnExternalEditorFileChanged;
        _externalEditorWatcher.Renamed += OnExternalEditorFileChanged;
    }

    private void StopExternalEditorWatcher()
    {
        if (_externalEditorWatcher is null)
        {
            return;
        }

        _externalEditorWatcher.Changed -= OnExternalEditorFileChanged;
        _externalEditorWatcher.Renamed -= OnExternalEditorFileChanged;
        _externalEditorWatcher.Dispose();
        _externalEditorWatcher = null;
        _externalEditorReloadDebounce?.Cancel();
    }

    private void CancelReviewAutosaveDebounce()
    {
        _reviewAutosaveDebounce?.Cancel();
        _reviewAutosaveDebounce?.Dispose();
        _reviewAutosaveDebounce = null;
    }

    private void OnExternalEditorFileChanged(object sender, FileSystemEventArgs e)
    {
        _externalEditorReloadDebounce?.Cancel();
        _externalEditorReloadDebounce = new CancellationTokenSource();
        var token = _externalEditorReloadDebounce.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(700, token).ConfigureAwait(false);
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    await ReloadExternalEditorChangesAsync();
                });
            }
            catch (OperationCanceledException)
            {
            }
        }, token);
    }

    private async Task ReloadExternalEditorChangesAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || !File.Exists(_openReviewChapter.DraftPath))
        {
            return;
        }

        var text = await File.ReadAllTextAsync(_openReviewChapter.DraftPath);

        if (string.Equals(text, ReviewEditorText, StringComparison.Ordinal))
        {
            return;
        }

        _suppressReviewAutosave = true;
        ReviewEditorText = text;
        _suppressReviewAutosave = false;
        _openReviewChapter = await _reviewService.SaveDraftTextAsync(CurrentProject, _openReviewChapter.ChapterNumber, text, ReviewVersionType.ManualEdit);
        ReplaceReviewChapter(_openReviewChapter);
        await LoadReviewVersionsAsync(_openReviewChapter.ChapterNumber);
        ReviewAutosaveStatus = "Reloaded external editor changes";
    }

    private async Task<string> WriteTemporaryReaderHtmlAsync(ReviewChapter chapter, string text)
    {
        var readerRoot = Path.Combine(Path.GetTempPath(), "AITranslateStudio", "reader");
        Directory.CreateDirectory(readerRoot);
        var readerPath = Path.Combine(readerRoot, $"chapter-{chapter.ChapterNumber:0000}-{Guid.NewGuid():N}.html");
        var paragraphs = text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split(["\n\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(paragraph => $"<p>{WebUtility.HtmlEncode(paragraph.Trim()).Replace("\n", "<br />", StringComparison.Ordinal)}</p>");

        var html = $$"""
            <!doctype html>
            <html lang="vi">
            <head>
              <meta charset="utf-8" />
              <title>{{WebUtility.HtmlEncode(chapter.Title)}}</title>
              <style>
                :root { color-scheme: light dark; }
                body { max-width: 840px; margin: 40px auto; padding: 0 28px; font-family: Georgia, 'Times New Roman', serif; line-height: 1.78; font-size: 20px; background: #111; color: #eee; }
                h1 { font-size: 28px; line-height: 1.3; margin: 0 0 28px; text-align: center; }
                p { margin: 0 0 1.15em; text-indent: 1.8em; }
              </style>
            </head>
            <body>
              <h1>{{WebUtility.HtmlEncode(chapter.Title)}}</h1>
              {{string.Join(Environment.NewLine, paragraphs)}}
            </body>
            </html>
            """;

        await File.WriteAllTextAsync(readerPath, html, new UTF8Encoding(false));
        return readerPath;
    }

    private static void DeleteTemporaryReaderFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }

    private static string BuildAiReviewPrompt()
    {
        return """
            You are reviewing one translated novel chapter.
            Return only JSON, with no markdown and no explanation.
            The JSON must be an array of objects.
            Each object must have exactly these string fields: find, replace, reason.
            Suggest only small safe patches.
            The find value must be an exact substring from the provided chapter text.
            Do not rewrite the whole chapter.
            Do not invent plot details.
            Focus on grammar, readability, terminology consistency, and awkward translation.
            Return [] if no safe patch is needed.
            """;
    }

    private static IReadOnlyList<ReviewPatch> ParseAiReviewPatches(string text, int chapterNumber, string chapterText)
    {
        var json = ExtractJsonPayload(text);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var elements = root.ValueKind == JsonValueKind.Array
            ? root.EnumerateArray().ToArray()
            : root.ValueKind == JsonValueKind.Object
                ? [root]
                : [];
        var patches = new List<ReviewPatch>();

        foreach (var element in elements.Take(8))
        {
            var find = GetJsonString(element, "find");
            var replace = GetJsonString(element, "replace");
            var reason = GetJsonString(element, "reason");

            if (string.IsNullOrWhiteSpace(find)
                || string.Equals(find, replace, StringComparison.Ordinal)
                || !chapterText.Contains(find, StringComparison.Ordinal))
            {
                continue;
            }

            patches.Add(new ReviewPatch
            {
                ChapterNumber = chapterNumber,
                Find = find,
                Replace = replace,
                Reason = string.IsNullOrWhiteSpace(reason) ? "AI review suggestion" : reason,
                IsDictionarySafe = true
            });
        }

        return patches;
    }

    private static string ExtractJsonPayload(string text)
    {
        var trimmed = text.Trim();

        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = trimmed.IndexOf('\n');
            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);

            if (firstNewline >= 0 && lastFence > firstNewline)
            {
                trimmed = trimmed[(firstNewline + 1)..lastFence].Trim();
            }
        }

        var arrayStart = trimmed.IndexOf("[", StringComparison.Ordinal);
        var arrayEnd = trimmed.LastIndexOf("]", StringComparison.Ordinal);

        if (arrayStart >= 0 && arrayEnd > arrayStart)
        {
            return trimmed[arrayStart..(arrayEnd + 1)];
        }

        var objectStart = trimmed.IndexOf("{", StringComparison.Ordinal);
        var objectEnd = trimmed.LastIndexOf("}", StringComparison.Ordinal);

        if (objectStart >= 0 && objectEnd > objectStart)
        {
            return trimmed[objectStart..(objectEnd + 1)];
        }

        return trimmed;
    }

    private static string GetJsonString(JsonElement element, string propertyName)
    {
        return element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out var property)
            && property.ValueKind == JsonValueKind.String
            ? property.GetString()?.Trim() ?? string.Empty
            : string.Empty;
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

    private async Task LoadReviewPatchesAsync(int chapterNumber)
    {
        if (CurrentProject is null)
        {
            return;
        }

        ReviewPatches.Clear();

        foreach (var patch in await _reviewService.LoadPatchesAsync(CurrentProject, chapterNumber))
        {
            ReviewPatches.Add(new ReviewPatchRowViewModel(patch));
        }
    }

    private ReviewPatch BuildReviewPatch(int chapterNumber)
    {
        return new ReviewPatch
        {
            ChapterNumber = chapterNumber,
            SegmentIndex = int.TryParse(ReviewPatchSegment, out var segmentIndex) ? segmentIndex : null,
            Find = ReviewPatchFind,
            Replace = ReviewPatchReplace,
            Reason = ReviewPatchReason,
            IsDictionarySafe = true
        };
    }

    private void ClearReviewPatchForm()
    {
        SelectedReviewPatch = null;
        ReviewPatchFind = string.Empty;
        ReviewPatchReplace = string.Empty;
        ReviewPatchReason = string.Empty;
        ReviewPatchSegment = string.Empty;
        ReviewPatchPreview = string.Empty;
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

    private static string SanitizeExportFileName(string value)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var sanitized = new string(value.Select(character => invalidCharacters.Contains(character) ? '-' : character).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "book" : sanitized;
    }

    private static T ParseEnum<T>(string value, T fallback)
        where T : struct
    {
        return Enum.TryParse<T>(value, ignoreCase: true, out var parsed) ? parsed : fallback;
    }

    private static int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private static int CountOccurrences(string text, string value)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(value))
        {
            return 0;
        }

        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(value, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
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
