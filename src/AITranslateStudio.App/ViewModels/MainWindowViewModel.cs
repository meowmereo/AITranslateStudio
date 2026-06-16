using AITranslateStudio.App.Services;
using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Diagnostics;
using AITranslateStudio.Application.Exporting;
using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.PreTranslation;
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
using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Reviews;
using AITranslateStudio.Core.TextAnalysis;
using AITranslateStudio.Core.Translation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace AITranslateStudio.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private const double ExpandedSidebarWidth = 240;
    private const double CollapsedSidebarWidth = 0;
    private const string DefaultChapterSplitPattern = "^(?:Chương\\s+\\d+|Chapter\\s+\\d+|第\\s*\\d+\\s*章|第\\s*\\d+\\s*集|Tập\\s+\\d+|Quyển\\s+\\d+|卷\\s*\\d+)\\b";
    private static readonly JsonSerializerOptions GlossaryJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecentProjectsVisibility))]
    [NotifyPropertyChangedFor(nameof(RecentProjectsEmptyVisibility))]
    [NotifyPropertyChangedFor(nameof(ImportActionsVisibility))]
    [NotifyPropertyChangedFor(nameof(ImportSummaryVisibility))]
    [NotifyPropertyChangedFor(nameof(ProviderSettingsVisibility))]
    [NotifyPropertyChangedFor(nameof(PromptSettingsVisibility))]
    [NotifyPropertyChangedFor(nameof(ChapterRawPreviewVisibility))]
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
    [NotifyCanExecuteChangedFor(nameof(SplitChapterByPatternCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReorderChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteChapterCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewJobSegmentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateTranslateJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateTranslateJobsForAllChaptersCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(PauseSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResumeSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedJobCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenJobItemOutputCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveJobSettingsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetJobSettingsCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveDictionaryTableCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedDictionaryRowsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearDictionaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ViewChapterRawCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddDictionaryEntryToCustomGlossaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportDictionaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportDictionaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDictionaryProtectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreDictionaryPreviewCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunAiGlossaryBuilderCommand))]
    [NotifyCanExecuteChangedFor(nameof(SuggestGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(RetryGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApproveGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(IgnoreGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddApprovedGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddApprovedGlossarySuggestionsToCustomCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedCustomGlossaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateCustomGlossaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearCustomGlossaryDraftCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveSelectedCustomGlossaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddCustomGlossaryEntryCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedCustomGlossaryEntriesCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearGlossarySuggestionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveGlossarySuggestionRowsCommand))]
    [NotifyCanExecuteChangedFor(nameof(NormalizeCustomGlossaryTagsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportCustomGlossaryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportSelectedCustomGlossaryCommand))]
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
    [NotifyCanExecuteChangedFor(nameof(AcceptAllReviewPatchesCommand))]
    [NotifyCanExecuteChangedFor(nameof(RejectReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteReviewPatchCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearReviewPatchesCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenExternalEditorCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenHtmlReaderCommand))]
    [NotifyCanExecuteChangedFor(nameof(GenerateAiReviewPatchesCommand))]
    [NotifyCanExecuteChangedFor(nameof(CheckCurrentReviewQualityCommand))]
    [NotifyCanExecuteChangedFor(nameof(CheckAllReviewQualityCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreReviewVersionCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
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
    [NotifyPropertyChangedFor(nameof(JobAdvancedOptionsVisibility))]
    [NotifyPropertyChangedFor(nameof(JobAdvancedOptionsButtonText))]
    private bool _jobAdvancedOptionsVisible;

    [ObservableProperty]
    private string _selectedJobSpeedMode = "Safe sequential";

    [ObservableProperty]
    private JobRowViewModel? _selectedJob;

    [ObservableProperty]
    private JobItemRowViewModel? _selectedJobItem;

    [ObservableProperty]
    private string _jobItemStatus = "Select a job to inspect segment progress.";

    [ObservableProperty]
    private string _jobGlossaryReportStatus = "Select a job to inspect glossary snapshot and apply report.";

    [ObservableProperty]
    private int _jobTimeoutSeconds = 120;

    [ObservableProperty]
    private int _jobRetryCount = 3;

    [ObservableProperty]
    private bool _jobEnableApiRateLimit;

    [ObservableProperty]
    private int _jobRequestsPerMinute;

    [ObservableProperty]
    private int _jobTokensPerMinute;

    [ObservableProperty]
    private int _jobRequestsPerDay;

    [ObservableProperty]
    private bool _jobEnableTranslatedChapterTitle;

    [ObservableProperty]
    private string _jobChapterTitlePrompt = "Translate and normalize the chapter title into Vietnamese. Return exactly one line using this format: Chương {number}: <translated title>. Do not add notes.";

    [ObservableProperty]
    private string _jobSettingsStatus = "Job settings use defaults until a provider profile is selected.";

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
    [NotifyCanExecuteChangedFor(nameof(SaveJobSettingsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetJobSettingsCommand))]
    private ProviderRowViewModel? _selectedProviderProfile;

    [ObservableProperty]
    private ProviderRowViewModel? _selectedGlossaryProviderProfile;

    [ObservableProperty]
    private ProviderRowViewModel? _selectedAiReviewProviderProfile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProviderKeysVisibility))]
    [NotifyPropertyChangedFor(nameof(ProviderKeyPanelTitle))]
    private ProviderRowViewModel? _managedProviderProfile;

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
    [NotifyPropertyChangedFor(nameof(ChapterRawPreviewVisibility))]
    private string _chapterRawPreviewText = string.Empty;

    [ObservableProperty]
    private string _chapterRawPreviewTitle = "Raw chapter preview";

    [ObservableProperty]
    private int _glossaryBuilderMinOccurrences = 3;

    [ObservableProperty]
    private int _glossaryBuilderMaxCandidates = 100;

    [ObservableProperty]
    private int _glossaryBuilderBatchSize = 30;

    [ObservableProperty]
    private bool _glossaryBuilderUseAiClassification = true;

    [ObservableProperty]
    private bool _glossaryBuilderUseSelectedChaptersOnly;

    [ObservableProperty]
    private bool _selectAllGlossarySuggestions;

    [ObservableProperty]
    private string _glossaryBuilderStatus = "AI Glossary Builder is ready.";

    [ObservableProperty]
    private string _customGlossaryName = "Main Glossary";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CustomGlossaryStatsText))]
    private string _customGlossarySearchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CustomGlossaryStatsText))]
    private string _customGlossaryFilter = "All";

    [ObservableProperty]
    private bool _selectAllCustomGlossaryEntries;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CustomGlossaryStatsText))]
    private CustomGlossaryRowViewModel? _selectedCustomGlossary;

    [ObservableProperty]
    private bool _jobEnablePreTranslationGlossary;

    [ObservableProperty]
    private bool _jobUseSelectedPreTranslationGlossaryEntriesOnly;

    [ObservableProperty]
    private bool _jobReplaceGlossaryRawWithTags;

    [ObservableProperty]
    private bool _jobRestoreGlossaryTagsAfterTranslation;

    [ObservableProperty]
    private CustomGlossaryRowViewModel? _selectedJobCustomGlossary;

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

    public IReadOnlyList<string> ExportFormats { get; } = ["TXT", "EPUB"];

    public IReadOnlyList<string> ExportChapterTitleModes { get; } = ["Review title", "First line", "Pattern"];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextExportOptionsVisibility))]
    [NotifyPropertyChangedFor(nameof(EpubExportOptionsVisibility))]
    private string _selectedExportFormat = "TXT";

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
    [NotifyPropertyChangedFor(nameof(ExportCoverPathVisibility))]
    private bool _exportEpubIncludeCover = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExportCoverPathVisibility))]
    private string _exportEpubCoverImagePath = string.Empty;

    [ObservableProperty]
    private string _exportEpubBookTitle = string.Empty;

    [ObservableProperty]
    private string _exportEpubAuthor = string.Empty;

    [ObservableProperty]
    private string _exportEpubTranslator = string.Empty;

    [ObservableProperty]
    private string _exportEpubLanguage = string.Empty;

    [ObservableProperty]
    private string _exportEpubDescription = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExportChapterPatternVisibility))]
    private string _selectedExportChapterTitleMode = "Review title";

    [ObservableProperty]
    private string _exportEpubChapterTitlePattern = "{number:0000} - {title}";

    [ObservableProperty]
    private bool _exportEpubRemoveFirstLineWhenUsedAsTitle = true;

    [ObservableProperty]
    private double _exportEpubMarginTopPercent = 5;

    [ObservableProperty]
    private double _exportEpubMarginRightPercent = 5;

    [ObservableProperty]
    private double _exportEpubMarginBottomPercent = 5;

    [ObservableProperty]
    private double _exportEpubMarginLeftPercent = 5;

    [ObservableProperty]
    private double _exportEpubLineHeight = 1.65;

    [ObservableProperty]
    private double _exportEpubParagraphIndentEm = 1.5;

    [ObservableProperty]
    private double _exportEpubParagraphSpacingEm = 0.35;

    [ObservableProperty]
    private double _exportEpubTitleFontSizeEm = 1.45;

    [ObservableProperty]
    private double _exportEpubTitleBottomMarginEm = 1.8;

    [ObservableProperty]
    private string _stabilizationStatus = "Crash recovery is active.";

    [ObservableProperty]
    private string _appLogsText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(JobDebugConsoleVisibility))]
    private bool _jobDebugModeEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(JobDebugConsoleVisibility))]
    private bool _jobDebugConsoleVisible;

    private DictionaryProtectionResult? _lastDictionaryProtection;
    private ReviewChapter? _openReviewChapter;
    private CancellationTokenSource? _reviewAutosaveDebounce;
    private CancellationTokenSource? _externalEditorReloadDebounce;
    private FileSystemWatcher? _externalEditorWatcher;
    private bool _suppressReviewAutosave;
    private bool _suppressReviewEditorChapterSelection;
    private bool _suppressJobDebugModeSave;
    private object? _lastRangeSelectionAnchor;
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
    private readonly IRepeatedPhraseAnalyzer _phraseAnalyzer;
    private readonly IPhraseCandidateFilter _phraseCandidateFilter;
    private readonly IAiGlossarySuggestionService _aiGlossarySuggestionService;
    private readonly IGlossarySuggestionStore _glossarySuggestionStore;
    private readonly ICustomGlossaryStore _customGlossaryStore;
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
    private readonly IJobDebugLogSink _jobDebugLogSink;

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
        IRepeatedPhraseAnalyzer phraseAnalyzer,
        IPhraseCandidateFilter phraseCandidateFilter,
        IAiGlossarySuggestionService aiGlossarySuggestionService,
        IGlossarySuggestionStore glossarySuggestionStore,
        ICustomGlossaryStore customGlossaryStore,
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
        IAppSettingsService settingsService,
        IJobDebugLogSink jobDebugLogSink)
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
        _phraseAnalyzer = phraseAnalyzer;
        _phraseCandidateFilter = phraseCandidateFilter;
        _aiGlossarySuggestionService = aiGlossarySuggestionService;
        _glossarySuggestionStore = glossarySuggestionStore;
        _customGlossaryStore = customGlossaryStore;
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
        _jobDebugLogSink = jobDebugLogSink;
        _jobDebugLogSink.EntryWritten += OnJobDebugEntryWritten;
        Pages = new ObservableCollection<ShellPageViewModel>(navigationService.CreatePages());
        RecentProjects = [];
        Chapters = [];
        ChapterWarnings = [];
        Segments = [];
        Providers = [];
        ProviderProfiles = [];
        ProviderKeys = [];
        PromptProfiles = [];
        TranslationPresets = [];
        Jobs = [];
        JobChapterProgress = [];
        JobItems = [];
        JobDebugLines = [];
        JobGlossaryReportLines = [];
        DictionaryEntries = [];
        GlossarySuggestions = [];
        CustomGlossaries = [];
        CustomGlossaryEntries = [];
        FilteredCustomGlossaryEntries = [];
        ReviewChapters = [];
        ReviewEditorChapters = [];
        ReviewVersions = [];
        ReviewPatches = [];
        ReviewQualityIssues = [];
        LoadProviders();
        CurrentPage = Pages[0];
        themeService.Apply(AppTheme.Dark);
        _ = LoadJobDebugModeAsync();
    }

    public ObservableCollection<ShellPageViewModel> Pages { get; }

    public ObservableCollection<RecentProjectInfo> RecentProjects { get; }

    public ObservableCollection<ChapterRowViewModel> Chapters { get; }

    public ObservableCollection<ChapterWarningRowViewModel> ChapterWarnings { get; }

    public ObservableCollection<SegmentRowViewModel> Segments { get; }

    public IReadOnlyList<string> JobSpeedModes { get; } = ["Safe sequential"];

    public ObservableCollection<ProviderRowViewModel> Providers { get; }

    public ObservableCollection<ProviderRowViewModel> ProviderProfiles { get; }

    public IReadOnlyList<string> DictionaryTypes { get; } = Enum.GetNames<DictionaryEntryType>();

    public IReadOnlyList<string> DictionaryLockModes { get; } = Enum.GetNames<global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode>();

    public IReadOnlyList<string> GlossaryEntryTypes { get; } = Enum.GetNames<GlossaryEntryType>();

    public IReadOnlyList<string> GlossaryStrategies { get; } = Enum.GetNames<GlossaryStrategy>();

    public ObservableCollection<ProviderKeyRowViewModel> ProviderKeys { get; }

    public Visibility ProviderKeysVisibility => ManagedProviderProfile is null ? Visibility.Collapsed : Visibility.Visible;

    public string ProviderKeyPanelTitle => ManagedProviderProfile is null ? "Provider Keys" : $"Keys - {ManagedProviderProfile.DisplayName}";

    public Visibility JobAdvancedOptionsVisibility => JobAdvancedOptionsVisible ? Visibility.Visible : Visibility.Collapsed;

    public string JobAdvancedOptionsButtonText => JobAdvancedOptionsVisible ? "Hide Advanced" : "Advanced Options";

    public ObservableCollection<PromptProfileRowViewModel> PromptProfiles { get; }

    public ObservableCollection<TranslationPresetRowViewModel> TranslationPresets { get; }

    public ObservableCollection<JobRowViewModel> Jobs { get; }

    public ObservableCollection<JobChapterProgressRowViewModel> JobChapterProgress { get; }

    public ObservableCollection<JobItemRowViewModel> JobItems { get; }

    public ObservableCollection<string> JobDebugLines { get; }

    public ObservableCollection<string> JobGlossaryReportLines { get; }

    public ObservableCollection<DictionaryEntryRowViewModel> DictionaryEntries { get; }

    public ObservableCollection<GlossarySuggestionRowViewModel> GlossarySuggestions { get; }

    public ObservableCollection<CustomGlossaryRowViewModel> CustomGlossaries { get; }

    public ObservableCollection<CustomGlossaryEntryRowViewModel> CustomGlossaryEntries { get; }

    public ObservableCollection<CustomGlossaryEntryRowViewModel> FilteredCustomGlossaryEntries { get; }

    public string CustomGlossaryStatsText
    {
        get
        {
            var selectedSaved = SelectedCustomGlossary?.Glossary.Entries.Count ?? 0;
            var draftRows = CustomGlossaryEntries.Count(entry => !string.IsNullOrWhiteSpace(entry.RawText));
            var visibleRows = FilteredCustomGlossaryEntries.Count(entry => !string.IsNullOrWhiteSpace(entry.RawText));
            var warnings = CustomGlossaryEntries.Count(entry => entry.HasLibraryWarning);
            var totalSaved = CustomGlossaries.Sum(glossary => glossary.Glossary.Entries.Count);
            return $"Selected: {selectedSaved:N0} saved | Visible: {visibleRows:N0}/{draftRows:N0} | Warnings: {warnings:N0} | All glossary: {totalSaved:N0}";
        }
    }

    public IReadOnlyList<string> CustomGlossaryFilters { get; } = ["All", "Warnings", "Duplicates", "Missing target", "Missing tag"];

    public IReadOnlyList<GlossaryEntryType> GlossaryEntryTypeOptions { get; } = Enum.GetValues<GlossaryEntryType>();

    public IReadOnlyList<GlossaryStrategy> GlossaryStrategyOptions { get; } = Enum.GetValues<GlossaryStrategy>();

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

    public Visibility JobSetupChapterVisibility => IsJobsPage && Chapters.Count > 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility JobSetupEmptyVisibility => IsJobsPage && Chapters.Count == 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility SegmentPreviewVisibility => IsJobsPage && Segments.Count > 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ChapterRawPreviewVisibility => IsChaptersPage && !string.IsNullOrWhiteSpace(ChapterRawPreviewText)
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ProviderSettingsVisibility => IsProvidersPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility PromptSettingsVisibility => IsPromptsPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility JobsVisibility => IsJobsPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility JobDebugConsoleVisibility => IsJobsPage && JobDebugConsoleVisible
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility DictionaryVisibility => IsDictionaryPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility SettingsVisibility => IsSettingsPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ReviewVisibility => IsReviewPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility EditorVisibility => IsEditorPage ? Visibility.Visible : Visibility.Collapsed;

    public string ReviewEditorWordCount => CountWords(ReviewEditorText).ToString("N0");

    public string ReviewEditorCharacterCount => ReviewEditorText.Length.ToString("N0");

    public Visibility ExportVisibility => IsExportPage ? Visibility.Visible : Visibility.Collapsed;

    public Visibility TextExportOptionsVisibility => string.Equals(SelectedExportFormat, "TXT", StringComparison.OrdinalIgnoreCase)
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility EpubExportOptionsVisibility => string.Equals(SelectedExportFormat, "EPUB", StringComparison.OrdinalIgnoreCase)
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ExportChapterPatternVisibility => string.Equals(SelectedExportChapterTitleMode, "Pattern", StringComparison.OrdinalIgnoreCase)
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility ExportCoverPathVisibility => ExportEpubIncludeCover
        ? Visibility.Visible
        : Visibility.Collapsed;

    public string ImportSummaryText => LastImportResult is null
        ? string.Empty
        : $"Imported {LastImportResult.ImportedCount} chapter file(s). Skipped {LastImportResult.SkippedCount} item(s).";

    private bool IsProjectsPage => string.Equals(CurrentPage.Title, "Projects", StringComparison.Ordinal);

    private bool IsImportPage => string.Equals(CurrentPage.Title, "Import", StringComparison.Ordinal);

    private bool IsChaptersPage => string.Equals(CurrentPage.Title, "Chapters", StringComparison.Ordinal);

    private bool IsProvidersPage => string.Equals(CurrentPage.Title, "Providers", StringComparison.Ordinal);

    private bool IsPromptsPage => string.Equals(CurrentPage.Title, "Prompts", StringComparison.Ordinal);

    private bool IsJobsPage => string.Equals(CurrentPage.Title, "Jobs", StringComparison.Ordinal);

    private bool IsDictionaryPage => string.Equals(CurrentPage.Title, "Dictionary", StringComparison.Ordinal);

    private bool IsSettingsPage => string.Equals(CurrentPage.Title, "Settings", StringComparison.Ordinal);

    private bool IsReviewPage => string.Equals(CurrentPage.Title, "Review", StringComparison.Ordinal);

    private bool IsEditorPage => string.Equals(CurrentPage.Title, "Editor", StringComparison.Ordinal);

    private bool IsExportPage => string.Equals(CurrentPage.Title, "Export", StringComparison.Ordinal);

    private bool HasCurrentProject => CurrentProject is not null;

    private bool HasSelectedProviderProfile => SelectedProviderProfile?.Profile is not null;

    partial void OnCurrentProjectChanged(ProjectWorkspace? oldValue, ProjectWorkspace? newValue)
    {
        if (string.Equals(oldValue?.RootPath, newValue?.RootPath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        ClearProjectScopedCaches();
    }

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
        OnPropertyChanged(nameof(JobSetupChapterVisibility));
        OnPropertyChanged(nameof(JobSetupEmptyVisibility));
        OnPropertyChanged(nameof(SegmentPreviewVisibility));
        OnPropertyChanged(nameof(ProviderSettingsVisibility));
        OnPropertyChanged(nameof(PromptSettingsVisibility));
        OnPropertyChanged(nameof(JobsVisibility));
        OnPropertyChanged(nameof(JobDebugConsoleVisibility));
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
        }

        if (IsPromptsPage)
        {
            _ = LoadProviderProfilesAsync();
            _ = LoadPromptProfilesAsync();
            _ = LoadTranslationPresetsAsync();
            _ = LoadPromptSettingsAsync();
        }

        if (IsJobsPage && CurrentProject is not null)
        {
            _ = LoadJobsPageCachesAsync();
        }

        if (IsSettingsPage)
        {
            _ = LoadJobDebugModeAsync();
        }

        if (IsDictionaryPage && CurrentProject is not null)
        {
            _ = LoadProviderProfilesAsync();
            _ = LoadDictionaryEntriesAsync();
            _ = LoadGlossarySuggestionsAsync();
            _ = LoadCustomGlossariesAsync();
        }

        if (IsReviewPage && CurrentProject is not null)
        {
            _ = LoadReviewQueueAsync();
        }

        if (IsExportPage && CurrentProject is not null)
        {
            if (string.IsNullOrWhiteSpace(ExportTargetDirectory))
            {
                ExportTargetDirectory = Path.Combine(CurrentProject.RootPath, "exports");
            }

            PopulateExportMetadataDefaults();
        }
    }

    partial void OnSelectedExportFormatChanged(string value)
    {
        if (CurrentProject is not null && string.IsNullOrWhiteSpace(ExportTargetDirectory))
        {
            ExportTargetDirectory = Path.Combine(CurrentProject.RootPath, "exports");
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

    partial void OnSelectedProviderProfileChanged(ProviderRowViewModel? value)
    {
        if (ManagedProviderProfile?.ProfileId == value?.ProfileId)
        {
            RefreshProviderKeys(value?.Profile);
        }

        _ = LoadJobSettingsForSelectedProviderAsync();
    }

    partial void OnJobDebugModeEnabledChanged(bool value)
    {
        _jobDebugLogSink.IsEnabled = value;
        if (value)
        {
            JobDebugConsoleVisible = true;
        }

        if (!_suppressJobDebugModeSave)
        {
            _ = SaveJobDebugModeAsync(value);
        }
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

    partial void OnSelectAllGlossarySuggestionsChanged(bool value)
    {
        foreach (var suggestion in GlossarySuggestions)
        {
            suggestion.IsSelected = value;
        }
    }

    partial void OnSelectAllCustomGlossaryEntriesChanged(bool value)
    {
        foreach (var entry in FilteredCustomGlossaryEntries)
        {
            entry.IsSelected = value;
        }
    }

    partial void OnCustomGlossarySearchTextChanged(string value)
    {
        RefreshCustomGlossaryLibraryView();
    }

    partial void OnCustomGlossaryFilterChanged(string value)
    {
        RefreshCustomGlossaryLibraryView();
    }

    partial void OnSelectedCustomGlossaryChanged(CustomGlossaryRowViewModel? value)
    {
        if (value is not null)
        {
            CustomGlossaryName = value.Name;
            SelectedJobCustomGlossary ??= value;
            LoadCustomGlossaryEntries(value.Glossary);
            NotifyCustomGlossaryStatsChanged();
            return;
        }

        ClearCustomGlossaryEntryRows();
        NotifyCustomGlossaryStatsChanged();
    }

    partial void OnSelectedJobCustomGlossaryChanged(CustomGlossaryRowViewModel? value)
    {
        if (value is not null && !string.Equals(SelectedCustomGlossary?.Id, value.Id, StringComparison.Ordinal))
        {
            SelectedCustomGlossary = value;
        }
    }

    public void RecordRangeSelectionAnchor(object? row)
    {
        if (row is ChapterRowViewModel or CustomGlossaryEntryRowViewModel or GlossarySuggestionRowViewModel or DictionaryEntryRowViewModel)
        {
            _lastRangeSelectionAnchor = row;
        }
    }

    public void ApplyRangeSelection(object? row, bool isSelected)
    {
        switch (row)
        {
            case ChapterRowViewModel chapter:
                ApplyRangeSelection(Chapters, _lastRangeSelectionAnchor as ChapterRowViewModel, chapter, isSelected);
                break;
            case CustomGlossaryEntryRowViewModel customEntry:
                ApplyRangeSelection(CustomGlossaryEntries, _lastRangeSelectionAnchor as CustomGlossaryEntryRowViewModel, customEntry, isSelected);
                break;
            case GlossarySuggestionRowViewModel suggestion:
                ApplyRangeSelection(GlossarySuggestions, _lastRangeSelectionAnchor as GlossarySuggestionRowViewModel, suggestion, isSelected);
                break;
            case DictionaryEntryRowViewModel dictionaryEntry:
                ApplyRangeSelection(DictionaryEntries, _lastRangeSelectionAnchor as DictionaryEntryRowViewModel, dictionaryEntry, isSelected);
                break;
        }

        _lastRangeSelectionAnchor = row;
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

    partial void OnSelectedJobChanged(JobRowViewModel? value)
    {
        _ = LoadSelectedJobItemsAsync(value);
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
        await CreateProviderProfileAsync();
    }

    [RelayCommand]
    private async Task CreateProviderProfileAsync()
    {
        await SaveProviderProfileFromDialogAsync(CreateNewProviderProfileDialogInitialValue(), isCreate: true);
    }

    [RelayCommand]
    private async Task ManageSelectedProviderProfileAsync()
    {
        if (SelectedProviderProfile?.Profile is null)
        {
            _projectDialogService.ShowInfo("Select a provider profile before editing config.", "Provider Config");
            return;
        }

        await SaveProviderProfileFromDialogAsync(CreateEditProviderProfileDialogInitialValue(SelectedProviderProfile.Profile), isCreate: false);
    }

    private async Task SaveProviderProfileFromDialogAsync(ProviderProfileDialogResult initialValue, bool isCreate)
    {
        var result = _projectDialogService.ShowProviderProfileDialog(
            _providerCatalogService.GetCatalogs(),
            initialValue);
        if (result is null)
        {
            return;
        }

        try
        {
            await _providerProfileService.SaveApiProfileAsync(result.ProfileId, result.ProviderId, result.Name, result.ModelId, result.BaseUrl, result.Temperature, result.MaxOutputTokens, result.ApiKeyRequired);
            await LoadProviderProfilesAsync();
            var message = isCreate
                ? result.ApiKeyRequired
                    ? "Profile created. Add a protected API key before using it."
                    : "Profile created. This profile can run without an API key."
                : "Provider profile updated.";
            _projectDialogService.ShowInfo(message, isCreate ? "Create Provider Profile" : "Provider Config");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, isCreate ? "Create Provider Profile Failed" : "Provider Config Failed");
        }
    }

    [RelayCommand]
    private async Task AddSelectedProviderKeyAsync()
    {
        await AddProviderKeyAsync(SelectedProviderProfile);
    }

    [RelayCommand]
    private void ShowProviderKeys(ProviderRowViewModel? profile)
    {
        if (profile?.Profile is null)
        {
            return;
        }

        ManagedProviderProfile = profile;
        RefreshProviderKeys(profile.Profile);
    }

    [RelayCommand]
    private void CloseProviderKeys()
    {
        ManagedProviderProfile = null;
        ProviderKeys.Clear();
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
            RefreshManagedProviderAfterProfileReload(profile.ProfileId.Value);
            _projectDialogService.ShowInfo("API key was saved as a protected reference.", "Add API Key");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Add API Key Failed");
        }
    }

    [RelayCommand]
    private async Task DeleteProviderKeyAsync(ProviderKeyRowViewModel? key)
    {
        if (key is null)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Delete key '{key.DisplayName}' from {key.ProfileName}?", "Delete Provider Key"))
        {
            return;
        }

        try
        {
            await _providerProfileService.DeleteKeyAsync(key.ProfileId, key.KeyId);
            await LoadProviderProfilesAsync();
            RefreshManagedProviderAfterProfileReload(key.ProfileId);
            _projectDialogService.ShowInfo("Provider key deleted.", "Delete Provider Key");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Provider Key Failed");
        }
    }

    private ProviderProfileDialogResult CreateNewProviderProfileDialogInitialValue()
    {
        return new ProviderProfileDialogResult(
            null,
            "openai",
            "OpenAI Compatible",
            ProviderModelId,
            "https://api.openai.com/v1",
            null,
            null,
            true);
    }

    private ProviderProfileDialogResult CreateEditProviderProfileDialogInitialValue(AITranslateStudio.Core.Providers.ProviderProfile profile)
    {
        var settings = ParseProviderProfileSettings(profile.SettingsJson);
        return new ProviderProfileDialogResult(
            profile.Id,
            profile.ProviderId,
            profile.Name,
            string.IsNullOrWhiteSpace(profile.ModelId) ? ProviderModelId : profile.ModelId,
            string.IsNullOrWhiteSpace(settings.BaseUrl) ? GetDefaultProviderBaseUrl(profile.ProviderId) : settings.BaseUrl,
            profile.Temperature ?? settings.Temperature,
            profile.MaxOutputTokens ?? settings.MaxOutputTokens,
            settings.ApiKeyRequired);
    }

    private static string GetDefaultProviderBaseUrl(string providerId)
    {
        return ProviderProfileDefaults.Resolve(providerId).BaseUrl;
    }

    private static (string BaseUrl, double? Temperature, int? MaxOutputTokens, bool ApiKeyRequired) ParseProviderProfileSettings(string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return (string.Empty, null, null, true);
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
            var apiKeyRequired = !root.TryGetProperty("apiKeyRequired", out var apiKeyRequiredProperty)
                || apiKeyRequiredProperty.ValueKind != JsonValueKind.False;

            return (baseUrl, temperature, maxOutputTokens, apiKeyRequired);
        }
        catch
        {
            return (string.Empty, null, null, true);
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
            if (ManagedProviderProfile?.ProfileId == profile.ProfileId)
            {
                CloseProviderKeys();
            }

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

    [RelayCommand]
    private async Task DeleteTranslationPresetAsync(TranslationPresetRowViewModel? preset)
    {
        if (preset is null)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Delete preset '{preset.DisplayName}'?", "Delete Translation Preset"))
        {
            return;
        }

        try
        {
            await _translationPresetService.DeletePresetAsync(preset.Id);
            await LoadTranslationPresetsAsync();
            _projectDialogService.ShowInfo("Translation preset deleted.", "Delete Translation Preset");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Translation Preset Failed");
        }
    }

    [RelayCommand]
    private void ToggleJobAdvancedOptions()
    {
        JobAdvancedOptionsVisible = !JobAdvancedOptionsVisible;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProviderProfile))]
    private async Task SaveJobSettingsAsync()
    {
        var profile = SelectedProviderProfile?.Profile;
        if (profile is null)
        {
            return;
        }

        try
        {
            var settings = await _settingsService.LoadAsync();
            var key = CreateJobProviderSettingsKey(profile);
            var jobSettings = new JobProviderSettings
            {
                Key = key,
                ProviderProfileId = profile.Id,
                ProviderId = profile.ProviderId,
                ModelId = profile.ModelId,
                ProviderSettingsHash = CreateProviderSettingsHash(profile),
                SegmentSettings = CreateSegmentSettings(),
                ExecutionOptions = CreatePortableJobExecutionOptionsForSettings(),
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            var savedSettings = settings.JobProviderSettings
                .Where(existing => !string.Equals(existing.Key, key, StringComparison.Ordinal))
                .Append(jobSettings)
                .OrderBy(existing => existing.ProviderId, StringComparer.OrdinalIgnoreCase)
                .ThenBy(existing => existing.ModelId, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            await _settingsService.SaveAsync(settings with { JobProviderSettings = savedSettings });
            JobSettingsStatus = $"Saved job settings for {profile.Name}.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Job Settings Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProviderProfile))]
    private async Task ResetJobSettingsAsync()
    {
        var profile = SelectedProviderProfile?.Profile;
        if (profile is null)
        {
            return;
        }

        try
        {
            var settings = await _settingsService.LoadAsync();
            var key = CreateJobProviderSettingsKey(profile);
            var savedSettings = settings.JobProviderSettings
                .Where(existing => !string.Equals(existing.Key, key, StringComparison.Ordinal))
                .ToArray();

            await _settingsService.SaveAsync(settings with { JobProviderSettings = savedSettings });
            ApplyDefaultJobSettings();
            JobSettingsStatus = $"Reset job settings for {profile.Name} to defaults.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reset Job Settings Failed");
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

            entries.RemoveAll(entry =>
                string.Equals(entry.Source, updatedEntry.Source, StringComparison.Ordinal)
                || SelectedDictionaryEntry is not null && string.Equals(entry.Source, SelectedDictionaryEntry.Entry.Source, StringComparison.Ordinal));
            entries.Add(updatedEntry);
            await _dictionaryService.SaveProjectEntriesAsync(CurrentProject, entries);
            await LoadDictionaryEntriesAsync();
            SelectedDictionaryEntry = DictionaryEntries.FirstOrDefault(entry => string.Equals(entry.Source, updatedEntry.Source, StringComparison.Ordinal));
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
    private async Task SaveDictionaryTableAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var entries = DictionaryEntries
                .Where(row => !string.IsNullOrWhiteSpace(row.Source))
                .Select(row => row.ToEntry() with { Scope = DictionaryScope.Project })
                .GroupBy(entry => entry.Source.Trim(), StringComparer.Ordinal)
                .Select(group => group.Last())
                .OrderBy(entry => entry.Source, StringComparer.Ordinal)
                .ToArray();

            await _dictionaryService.SaveProjectEntriesAsync(CurrentProject, entries);
            await LoadDictionaryEntriesAsync();
            _projectDialogService.ShowInfo($"Saved {entries.Length} dictionary entry(s).", "Save Dictionary Table");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Dictionary Table Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteSelectedDictionaryRowsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var selected = DictionaryEntries.Where(entry => entry.IsSelected).ToArray();
        if (selected.Length == 0)
        {
            _projectDialogService.ShowInfo("Select at least one dictionary row first.", "Delete Dictionary Rows");
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Delete {selected.Length} selected dictionary row(s)?", "Delete Dictionary Rows"))
        {
            return;
        }

        try
        {
            var selectedSources = selected
                .Select(entry => entry.Source.Trim())
                .Where(source => source.Length > 0)
                .ToHashSet(StringComparer.Ordinal);
            var entries = DictionaryEntries
                .Where(row => !row.IsSelected && !selectedSources.Contains(row.Entry.Source))
                .Where(row => !string.IsNullOrWhiteSpace(row.Source))
                .Select(row => row.ToEntry() with { Scope = DictionaryScope.Project })
                .ToArray();

            await _dictionaryService.SaveProjectEntriesAsync(CurrentProject, entries);
            ClearDictionaryForm();
            await LoadDictionaryEntriesAsync();
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Dictionary Rows Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private void ClearDictionaryEntry()
    {
        SelectedDictionaryEntry = null;
        ClearDictionaryForm();
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task AddDictionaryEntryToCustomGlossaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var rawText = string.IsNullOrWhiteSpace(DictionarySource)
            ? SelectedDictionaryEntry?.Entry.Source
            : DictionarySource;
        var targetText = string.IsNullOrWhiteSpace(DictionaryTarget)
            ? SelectedDictionaryEntry?.Entry.Target
            : DictionaryTarget;

        if (string.IsNullOrWhiteSpace(rawText))
        {
            _projectDialogService.ShowInfo("Fill Source or select a dictionary entry first.", "Add To Custom Glossy");
            return;
        }

        var name = SelectedCustomGlossary?.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = string.IsNullOrWhiteSpace(CustomGlossaryName) ? "Main Glossary" : CustomGlossaryName;
        }

        try
        {
            var glossary = SelectedCustomGlossary?.Glossary ?? new CustomGlossary
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                Name = name.Trim()
            };
            var entries = glossary.Entries.ToList();
            var existingIndex = entries.FindIndex(entry => string.Equals(entry.RawText, rawText.Trim(), StringComparison.Ordinal));
            var dictionaryType = MapDictionaryTypeToGlossaryType(ParseEnum(DictionaryType, DictionaryEntryType.GeneralTerm));
            var entry = new CustomGlossaryEntry
            {
                RawText = rawText.Trim(),
                TargetText = (targetText ?? string.Empty).Trim(),
                Tag = NormalizeCustomGlossaryTag(string.Empty, dictionaryType, entries.Count + 1),
                Type = dictionaryType,
                Strategy = GlossaryStrategy.ProtectThenReplace,
                Priority = Math.Max(0, DictionaryPriority),
                Note = string.IsNullOrWhiteSpace(DictionaryNote) ? null : DictionaryNote.Trim()
            };

            if (existingIndex >= 0)
            {
                entries[existingIndex] = entries[existingIndex] with
                {
                    TargetText = entry.TargetText,
                    Tag = string.IsNullOrWhiteSpace(entries[existingIndex].Tag) ? entry.Tag : entries[existingIndex].Tag,
                    Type = entry.Type,
                    Strategy = entry.Strategy,
                    Priority = Math.Max(entries[existingIndex].Priority, entry.Priority),
                    Note = entry.Note ?? entries[existingIndex].Note
                };
            }
            else
            {
                entries.Add(entry);
            }

            var saved = await _customGlossaryStore.SaveAsync(CurrentProject, glossary with
            {
                Name = name.Trim(),
                Entries = entries
            });
            await LoadCustomGlossariesAsync(saved.Id);
            GlossaryBuilderStatus = $"{(existingIndex >= 0 ? "Updated" : "Added")} dictionary entry '{entry.RawText}' in custom glossary '{saved.Name}'. Total: {saved.Entries.Count:N0}.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Add To Custom Glossy Failed");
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
    private async Task RunAiGlossaryBuilderAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var provider = SelectedGlossaryProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a real provider profile before running AI Glossary Builder.");

            if (string.Equals(provider.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Select a real provider profile before running AI Glossary Builder.");
            }

            GlossaryBuilderStatus = "Analyzing repeated phrases...";
            if (Chapters.Count == 0)
            {
                await LoadChapterCatalogAsync();
            }

            var selectedChapterPaths = GlossaryBuilderUseSelectedChaptersOnly
                ? Chapters
                    .Where(chapter => chapter.IsSelected)
                    .Select(chapter => chapter.SourceFilePath)
                    .ToArray()
                : [];
            if (GlossaryBuilderUseSelectedChaptersOnly && selectedChapterPaths.Length == 0)
            {
                throw new InvalidOperationException("Select at least one chapter or turn off Selected chapters.");
            }

            var config = new GlossaryBuildJobConfig
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                ChapterSourceFilePaths = selectedChapterPaths,
                MinOccurrences = Math.Max(1, GlossaryBuilderMinOccurrences),
                MaxCandidates = Math.Max(1, GlossaryBuilderMaxCandidates),
                BatchSize = Math.Max(1, GlossaryBuilderBatchSize),
                UseAiClassification = GlossaryBuilderUseAiClassification
            };
            var candidates = await _phraseAnalyzer.AnalyzeAsync(CurrentProject, config);
            var filtered = await _phraseCandidateFilter.FilterAsync(CurrentProject, candidates, config);

            if (filtered.Count == 0)
            {
                GlossarySuggestions.Clear();
                GlossaryBuilderStatus = "No glossary candidates found.";
                return;
            }

            GlossaryBuilderStatus = config.UseAiClassification
                ? $"Sending {filtered.Count} candidate(s) to AI for classification..."
                : $"Translating {filtered.Count} candidate(s) without classification...";
            var suggestions = await _aiGlossarySuggestionService.SuggestAsync(CurrentProject, config, filtered, provider);
            GlossarySuggestions.Clear();
            foreach (var suggestion in suggestions.OrderByDescending(suggestion => suggestion.OccurrenceCount).ThenBy(suggestion => suggestion.SourceText, StringComparer.Ordinal))
            {
                GlossarySuggestions.Add(new GlossarySuggestionRowViewModel(suggestion));
            }

            await SaveGlossarySuggestionsAsync();
            var scopeText = GlossaryBuilderUseSelectedChaptersOnly
                ? $" from {selectedChapterPaths.Length} selected chapter(s)"
                : " from all chapters";
            GlossaryBuilderStatus = $"AI Glossary Builder returned {GlossarySuggestions.Count} suggestion(s){scopeText}.";
        }
        catch (Exception ex)
        {
            GlossaryBuilderStatus = "AI Glossary Builder failed.";
            _projectDialogService.ShowError(ex.Message, "AI Glossary Builder Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SuggestGlossarySuggestionsAsync()
    {
        await RefreshSelectedGlossarySuggestionsAsync(useAiClassification: true, title: "Suggest Glossary Suggestions");
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task RetryGlossarySuggestionsAsync()
    {
        await RefreshSelectedGlossarySuggestionsAsync(useAiClassification: GlossaryBuilderUseAiClassification, title: "Retry Glossary Suggestions");
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ApproveGlossarySuggestionsAsync()
    {
        foreach (var suggestion in SelectedGlossarySuggestions())
        {
            suggestion.SetStatus(GlossarySuggestionStatus.Approved);
        }

        await SaveGlossarySuggestionsAsync();
        GlossaryBuilderStatus = $"Approved {SelectedGlossarySuggestions().Count} selected suggestion(s).";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task IgnoreGlossarySuggestionsAsync()
    {
        foreach (var suggestion in SelectedGlossarySuggestions())
        {
            suggestion.SetStatus(GlossarySuggestionStatus.Ignored);
        }

        await SaveGlossarySuggestionsAsync();
        GlossaryBuilderStatus = $"Ignored {SelectedGlossarySuggestions().Count} selected suggestion(s).";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task AddApprovedGlossarySuggestionsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var approved = GlossaryRowsReadyForManualAdd()
                .Where(row => !string.IsNullOrWhiteSpace(row.TargetText))
                .ToList();

            if (approved.Count == 0)
            {
                _projectDialogService.ShowInfo("Select at least one suggestion with target text before adding to the project dictionary.", "AI Glossary Builder");
                return;
            }

            var entries = (await _dictionaryService.LoadProjectEntriesAsync(CurrentProject)).ToList();
            var added = 0;
            var conflicts = 0;
            foreach (var row in approved)
            {
                var suggestion = row.ToSuggestion();
                if (entries.Any(entry => string.Equals(entry.Source, row.SourceText, StringComparison.Ordinal)))
                {
                    row.SetStatus(GlossarySuggestionStatus.Conflict);
                    conflicts++;
                    continue;
                }

                entries.Add(new DictionaryEntry
                {
                    Source = row.SourceText.Trim(),
                    Target = row.TargetText.Trim(),
                    Type = MapGlossaryType(suggestion.Type),
                    LockMode = MapGlossaryStrategy(suggestion.Strategy),
                    Priority = Math.Max(0, suggestion.OccurrenceCount),
                    IsEnabled = true,
                    Note = string.IsNullOrWhiteSpace(row.Note)
                        ? $"AI Glossary Builder occurrence count: {suggestion.OccurrenceCount}"
                        : row.Note.Trim(),
                    Scope = DictionaryScope.Project
                });
                added++;
            }

            await _dictionaryService.SaveProjectEntriesAsync(CurrentProject, entries);
            await LoadDictionaryEntriesAsync();
            await SaveGlossarySuggestionsAsync();
            GlossaryBuilderStatus = $"Added {added} suggestion(s) to the project dictionary. {conflicts} conflict(s).";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Add Glossary Suggestions Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task AddApprovedGlossarySuggestionsToCustomAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var approved = GlossaryRowsReadyForManualAdd()
                .Where(row => !string.IsNullOrWhiteSpace(row.TargetText))
                .ToList();

            if (approved.Count == 0)
            {
                _projectDialogService.ShowInfo("Select at least one suggestion with target text before adding to a custom glossary.", "AI Glossary Builder");
                return;
            }

            var name = SelectedCustomGlossary?.Name;
            if (string.IsNullOrWhiteSpace(name))
            {
                name = CustomGlossaryName;
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                name = _projectDialogService.ShowTextInput("Custom Glossary", "Glossary name", "Main Glossary");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            var glossary = SelectedCustomGlossary?.Glossary ?? new CustomGlossary
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                Name = name.Trim()
            };
            var entries = glossary.Entries.ToList();
            var added = 0;
            var updated = 0;

            foreach (var row in approved)
            {
                var suggestion = row.ToSuggestion();
                var rawText = row.SourceText.Trim();
                var targetText = row.TargetText.Trim();
                var tag = NormalizeCustomGlossaryTag(row.Tag, suggestion.Type, entries.Count + added + updated + 1);
                var existingIndex = entries.FindIndex(entry => string.Equals(entry.RawText, rawText, StringComparison.Ordinal));
                var entry = new CustomGlossaryEntry
                {
                    RawText = rawText,
                    TargetText = targetText,
                    Tag = tag,
                    Type = suggestion.Type,
                    Strategy = suggestion.Strategy,
                    Priority = Math.Max(0, suggestion.OccurrenceCount),
                    OccurrenceCount = Math.Max(0, suggestion.OccurrenceCount),
                    Note = string.IsNullOrWhiteSpace(row.Note) ? suggestion.Note : row.Note.Trim(),
                    CreatedFromSuggestionId = suggestion.Id,
                    SampleContexts = suggestion.SampleContexts
                };

                if (existingIndex >= 0)
                {
                    entries[existingIndex] = entries[existingIndex] with
                    {
                        TargetText = targetText,
                        Tag = tag,
                        Type = suggestion.Type,
                        Strategy = suggestion.Strategy,
                        Priority = Math.Max(entries[existingIndex].Priority, entry.Priority),
                        OccurrenceCount = Math.Max(entries[existingIndex].OccurrenceCount, entry.OccurrenceCount),
                        Note = entry.Note ?? entries[existingIndex].Note,
                        CreatedFromSuggestionId = entries[existingIndex].CreatedFromSuggestionId ?? entry.CreatedFromSuggestionId,
                        SampleContexts = entry.SampleContexts.Count > 0 ? entry.SampleContexts : entries[existingIndex].SampleContexts
                    };
                    updated++;
                }
                else
                {
                    entries.Add(entry);
                    added++;
                }

                row.Tag = tag;
            }

            var saved = await _customGlossaryStore.SaveAsync(CurrentProject, glossary with
            {
                Name = name.Trim(),
                Entries = entries
            });
            await SaveGlossarySuggestionsAsync();
            await LoadCustomGlossariesAsync(saved.Id);
            LoadCustomGlossaryEntries(saved);
            NotifyCustomGlossaryStatsChanged();
            GlossaryBuilderStatus = $"Added {added} and updated {updated} item(s) in custom glossary '{saved.Name}'. Total: {saved.Entries.Count:N0}.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Add Custom Glossary Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task CreateCustomGlossaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(CustomGlossaryName) ? "Main Glossary" : CustomGlossaryName.Trim();
        try
        {
            var saved = await _customGlossaryStore.SaveAsync(CurrentProject, new CustomGlossary
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                Name = name
            });
            await LoadCustomGlossariesAsync(saved.Id);
            GlossaryBuilderStatus = $"Created custom glossary '{saved.Name}'. Total: {saved.Entries.Count:N0}.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Create Custom Glossary Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SaveSelectedCustomGlossaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        try
        {
            var saved = await SaveCustomGlossaryDraftAsync();
            GlossaryBuilderStatus = $"Saved custom glossary '{saved.Name}' with {saved.Entries.Count:N0} item(s).";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Custom Glossary Failed");
        }
    }

    private async Task<CustomGlossary> SaveCustomGlossaryDraftAsync()
    {
        if (CurrentProject is null)
        {
            throw new InvalidOperationException("Open a project before saving a glossary.");
        }

        var glossary = SelectedCustomGlossary?.Glossary ?? new CustomGlossary
        {
            ProjectId = CurrentProject.Metadata.Id.ToString("N")
        };
        var name = string.IsNullOrWhiteSpace(CustomGlossaryName) ? "Custom Glossary" : CustomGlossaryName.Trim();
        var selectedEntryIds = CustomGlossaryEntries
            .Where(entry => entry.IsSelected)
            .Select(entry => entry.Id)
            .ToHashSet(StringComparer.Ordinal);
        var entries = MergeCustomGlossaryEntries(CustomGlossaryEntries.Select(row => row.ToEntry()));
        var saved = await _customGlossaryStore.SaveAsync(CurrentProject, glossary with
        {
            Name = name,
            Entries = entries
        });
        await LoadCustomGlossariesAsync(saved.Id);
        RestoreCustomGlossaryEntrySelection(selectedEntryIds);
        return saved;
    }

    private async Task SaveSelectedCustomGlossaryForJobSnapshotAsync()
    {
        if (CurrentProject is null || !JobEnablePreTranslationGlossary || SelectedJobCustomGlossary is null)
        {
            return;
        }

        if (SelectedCustomGlossary is null || !string.Equals(SelectedCustomGlossary.Id, SelectedJobCustomGlossary.Id, StringComparison.Ordinal))
        {
            SelectedCustomGlossary = SelectedJobCustomGlossary;
        }

        CustomGlossaryName = string.IsNullOrWhiteSpace(CustomGlossaryName) ? SelectedJobCustomGlossary.Name : CustomGlossaryName.Trim();
        var saved = await SaveCustomGlossaryDraftAsync();
        GlossaryBuilderStatus = $"Saved glossary '{saved.Name}' before creating the job snapshot.";
    }

    private void RestoreCustomGlossaryEntrySelection(IReadOnlySet<string> selectedEntryIds)
    {
        if (selectedEntryIds.Count > 0)
        {
            foreach (var row in CustomGlossaryEntries)
            {
                row.IsSelected = selectedEntryIds.Contains(row.Id);
            }
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ImportCustomGlossaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var path = _projectDialogService.ShowOpenGlossaryImportDialog();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var imported = await ReadCustomGlossaryImportAsync(path);
            if (imported.Entries.Count == 0)
            {
                _projectDialogService.ShowInfo("The selected glossary file does not contain any entries.", "Import Glossary");
                return;
            }

            var currentDraftEntries = CustomGlossaryEntries.Select(row => row.ToEntry()).ToArray();
            var target = SelectedCustomGlossary?.Glossary ?? imported;
            var targetName = SelectedCustomGlossary is not null
                ? string.IsNullOrWhiteSpace(CustomGlossaryName) ? SelectedCustomGlossary.Name : CustomGlossaryName.Trim()
                : string.IsNullOrWhiteSpace(imported.Name) ? Path.GetFileNameWithoutExtension(path) : imported.Name.Trim();
            var baseEntries = SelectedCustomGlossary is not null ? currentDraftEntries : [];
            var mergedEntries = MergeCustomGlossaryEntries(baseEntries.Concat(imported.Entries));
            var saved = await _customGlossaryStore.SaveAsync(CurrentProject, target with
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                Name = targetName,
                Entries = mergedEntries
            });

            await LoadCustomGlossariesAsync(saved.Id);
            GlossaryBuilderStatus = $"Imported {imported.Entries.Count:N0} glossary item(s) into '{saved.Name}'. Total: {saved.Entries.Count:N0}.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Import Glossary Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ExportSelectedCustomGlossaryAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(CustomGlossaryName)
            ? SelectedCustomGlossary?.Name ?? "glossary"
            : CustomGlossaryName.Trim();
        var path = _projectDialogService.ShowSaveGlossaryExportDialog($"{SanitizeExportFileName(name)}.json");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var glossary = (SelectedCustomGlossary?.Glossary ?? new CustomGlossary()) with
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                Name = name,
                Entries = MergeCustomGlossaryEntries(CustomGlossaryEntries.Select(row => row.ToEntry()))
            };

            await WriteCustomGlossaryExportAsync(path, glossary);
            GlossaryBuilderStatus = $"Exported glossary '{glossary.Name}' with {glossary.Entries.Count:N0} item(s).";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Export Glossary Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private void AddCustomGlossaryEntry()
    {
        var index = CustomGlossaryEntries.Count + 1;
        AddCustomGlossaryEntryRow(new CustomGlossaryEntry
        {
            Tag = $"term{index}"
        });
        NotifyCustomGlossaryStatsChanged();
        GlossaryBuilderStatus = $"Added an empty custom glossary row. Draft rows: {CustomGlossaryEntries.Count:N0}.";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteSelectedCustomGlossaryEntriesAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var selected = CustomGlossaryEntries.Where(entry => entry.IsSelected).ToArray();
        if (selected.Length == 0)
        {
            _projectDialogService.ShowInfo("Select at least one custom glossary row first.", "Delete Custom Glossary Rows");
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Delete {selected.Length} selected custom glossary row(s)?", "Delete Custom Glossary Rows"))
        {
            return;
        }

        var removedRows = selected
            .Select(row => new { Row = row, Index = CustomGlossaryEntries.IndexOf(row) })
            .OrderBy(item => item.Index)
            .ToArray();

        foreach (var row in selected)
        {
            row.PropertyChanged -= OnCustomGlossaryEntryRowPropertyChanged;
            CustomGlossaryEntries.Remove(row);
        }

        try
        {
            SelectAllCustomGlossaryEntries = false;
            RefreshCustomGlossaryLibraryView();
            var saved = await SaveCustomGlossaryDraftAsync();
            GlossaryBuilderStatus = $"Deleted {selected.Length:N0} row(s) from '{saved.Name}'.";
        }
        catch (Exception ex)
        {
            foreach (var item in removedRows)
            {
                item.Row.PropertyChanged += OnCustomGlossaryEntryRowPropertyChanged;
                CustomGlossaryEntries.Insert(Math.Clamp(item.Index, 0, CustomGlossaryEntries.Count), item.Row);
            }

            RefreshCustomGlossaryLibraryView();
            _projectDialogService.ShowError(ex.Message, "Delete Custom Glossary Rows Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task NormalizeCustomGlossaryTagsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var selected = CustomGlossaryEntries.Where(entry => entry.IsSelected).ToArray();
        var targetRows = selected.Length > 0
            ? selected
            : FilteredCustomGlossaryEntries.ToArray();
        if (targetRows.Length == 0)
        {
            _projectDialogService.ShowInfo("No visible glossary rows to normalize.", "Normalize Glossary Tags");
            return;
        }

        var counters = new Dictionary<GlossaryEntryType, int>();
        var previousTags = targetRows.ToDictionary(row => row.Id, row => row.Tag, StringComparer.Ordinal);
        foreach (var row in CustomGlossaryEntries.Where(row => !targetRows.Contains(row)))
        {
            var type = row.Type;
            counters[type] = Math.Max(counters.GetValueOrDefault(type), ExtractTagNumber(row.Tag));
        }

        foreach (var row in targetRows)
        {
            counters[row.Type] = counters.GetValueOrDefault(row.Type) + 1;
            row.Tag = NormalizeCustomGlossaryTag(string.Empty, row.Type, counters[row.Type]);
        }

        RefreshCustomGlossaryLibraryView();
        try
        {
            var saved = await SaveCustomGlossaryDraftAsync();
            GlossaryBuilderStatus = $"Normalized tags for {targetRows.Length:N0} row(s) in '{saved.Name}'.";
        }
        catch (Exception ex)
        {
            foreach (var row in targetRows)
            {
                if (previousTags.TryGetValue(row.Id, out var tag))
                {
                    row.Tag = tag;
                }
            }

            RefreshCustomGlossaryLibraryView();
            _projectDialogService.ShowError(ex.Message, "Normalize Glossary Tags Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteSelectedGlossarySuggestionsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var selected = SelectedGlossarySuggestions();
        if (selected.Count == 0)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Delete {selected.Count} selected glossary suggestion(s)?", "Delete Glossary Suggestions"))
        {
            return;
        }

        foreach (var row in selected)
        {
            GlossarySuggestions.Remove(row);
        }

        await SaveGlossarySuggestionsAsync();
        GlossaryBuilderStatus = $"Deleted {selected.Count} selected suggestion(s).";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task DeleteSelectedCustomGlossaryAsync()
    {
        if (CurrentProject is null || SelectedCustomGlossary is null)
        {
            return;
        }

        var selected = SelectedCustomGlossary;
        if (!_projectDialogService.ShowConfirmation($"Delete custom glossary '{selected.Name}'?", "Delete Custom Glossary"))
        {
            return;
        }

        await _customGlossaryStore.DeleteAsync(CurrentProject, selected.Id);
        if (SelectedJobCustomGlossary is not null && string.Equals(SelectedJobCustomGlossary.Id, selected.Id, StringComparison.Ordinal))
        {
            SelectedJobCustomGlossary = null;
        }

        ClearCustomGlossaryEntryRows();
        await LoadCustomGlossariesAsync();
        NotifyCustomGlossaryStatsChanged();
        GlossaryBuilderStatus = $"Deleted custom glossary '{selected.Name}'.";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ClearGlossarySuggestionsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation("Clear AI Glossary Builder suggestions?", "Clear Glossary Suggestions"))
        {
            return;
        }

        GlossarySuggestions.Clear();
        await _glossarySuggestionStore.ClearAsync(CurrentProject);
        GlossaryBuilderStatus = "AI Glossary Builder suggestions cleared.";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SaveGlossarySuggestionRowsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        await SaveGlossarySuggestionsAsync();
        GlossaryBuilderStatus = $"Saved {GlossarySuggestions.Count:N0} glossary suggestion row(s).";
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private void ClearCustomGlossaryDraft()
    {
        SelectedCustomGlossary = null;
        CustomGlossaryName = string.Empty;
        ClearCustomGlossaryEntryRows();
        SelectAllCustomGlossaryEntries = false;
        NotifyCustomGlossaryStatsChanged();
        GlossaryBuilderStatus = "Custom glossary draft cleared.";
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
    private void ClearJobDebugConsole()
    {
        JobDebugLines.Clear();
    }

    [RelayCommand]
    private void ToggleJobDebugConsole()
    {
        JobDebugConsoleVisible = !JobDebugConsoleVisible;
    }

    [RelayCommand]
    private async Task ResetSettingsAsync()
    {
        try
        {
            await _settingsService.ResetAsync();
            await LoadPromptSettingsAsync();
            await LoadJobDebugModeAsync();
            StabilizationStatus = "Settings reset to defaults.";
            _projectDialogService.ShowInfo("Settings were reset to defaults.", "Reset Settings");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Reset Settings Failed");
        }
    }

    private async Task LoadJobDebugModeAsync()
    {
        try
        {
            var settings = await _settingsService.LoadAsync();
            _suppressJobDebugModeSave = true;
            JobDebugModeEnabled = settings.JobDebugModeEnabled;
            JobDebugConsoleVisible = settings.JobDebugModeEnabled;
            _jobDebugLogSink.IsEnabled = settings.JobDebugModeEnabled;
        }
        finally
        {
            _suppressJobDebugModeSave = false;
        }
    }

    private async Task SaveJobDebugModeAsync(bool isEnabled)
    {
        try
        {
            var settings = await _settingsService.LoadAsync();
            await _settingsService.SaveAsync(settings with { JobDebugModeEnabled = isEnabled });
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Save Debug Mode Failed");
        }
    }

    private void OnJobDebugEntryWritten(object? sender, JobDebugEvent entry)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            AppendJobDebugLine(entry);
            return;
        }

        _ = dispatcher.BeginInvoke(new Action(() => AppendJobDebugLine(entry)));
    }

    private void AppendJobDebugLine(JobDebugEvent entry)
    {
        if (entry.Category == "debug" && entry.Message.Contains("cleared", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        JobDebugConsoleVisible = true;
        var localTime = entry.TimestampUtc.ToLocalTime().ToString("HH:mm:ss");
        var job = entry.JobId is null ? string.Empty : $" [{entry.JobId.Value.ToString("N")[..8]}]";
        var detail = string.IsNullOrWhiteSpace(entry.Detail)
            ? string.Empty
            : $"{Environment.NewLine}    {entry.Detail.Replace(Environment.NewLine, $"{Environment.NewLine}    ", StringComparison.Ordinal)}";
        JobDebugLines.Add($"{localTime} {entry.Category.ToUpperInvariant()}{job} {entry.Message}{detail}");

        while (JobDebugLines.Count > 500)
        {
            JobDebugLines.RemoveAt(0);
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
            await RefreshOpenReviewEditorAfterQueueLoadAsync();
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
    private async Task AcceptAllReviewPatchesAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || ReviewPatches.Count == 0)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Apply all {ReviewPatches.Count} review patch(es) for this chapter?", "Apply All Review Patches"))
        {
            return;
        }

        var applied = 0;
        var failed = new List<string>();
        try
        {
            foreach (var patch in ReviewPatches.ToArray())
            {
                try
                {
                    await _reviewService.AcceptPatchAsync(CurrentProject, patch.Id);
                    applied++;
                }
                catch (Exception ex)
                {
                    failed.Add($"{patch.Find}: {ex.Message}");
                }
            }

            ReviewEditorText = await _reviewService.LoadDraftTextAsync(CurrentProject, _openReviewChapter.ChapterNumber);
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
            await LoadReviewVersionsAsync(_openReviewChapter.ChapterNumber);
            ReviewPatchPreview = failed.Count == 0
                ? $"Applied {applied} patch(es)."
                : $"Applied {applied} patch(es). Failed {failed.Count}: {string.Join("; ", failed.Take(5))}";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Apply All Review Patches Failed");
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

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ClearReviewPatchesAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null || ReviewPatches.Count == 0)
        {
            return;
        }

        if (!_projectDialogService.ShowConfirmation($"Clear all {ReviewPatches.Count} review patch(es) for this chapter?", "Clear Review Patches"))
        {
            return;
        }

        try
        {
            foreach (var patch in ReviewPatches.ToArray())
            {
                await _reviewService.DeletePatchAsync(CurrentProject, patch.Id);
            }

            ClearReviewPatchForm();
            await LoadReviewPatchesAsync(_openReviewChapter.ChapterNumber);
            ReviewPatchPreview = "All patches cleared.";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Clear Review Patches Failed");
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
            var profile = SelectedAiReviewProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a provider profile before running AI review.");
            var key = _providerKeySelector.SelectKey(profile);
            if (ProviderProfileRuntimeOptions.IsApiKeyRequired(profile) && key is null)
            {
                throw new InvalidOperationException("No enabled provider key is available for this profile.");
            }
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

    [RelayCommand]
    private void SelectExportCoverImage()
    {
        var path = _projectDialogService.ShowOpenCoverImageDialog();

        if (path is not null)
        {
            ExportEpubCoverImagePath = path;
            ExportEpubIncludeCover = true;
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task ExportAsync()
    {
        if (string.Equals(SelectedExportFormat, "EPUB", StringComparison.OrdinalIgnoreCase))
        {
            await ExportEpubAsync();
            return;
        }

        await ExportTxtAsync();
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
                Scope = ExportAllTranslated ? TextExportScope.AllTranslated : TextExportScope.ApprovedOnly,
                IncludeCoverIfValid = ExportEpubIncludeCover,
                CoverImagePath = string.IsNullOrWhiteSpace(ExportEpubCoverImagePath) ? null : ExportEpubCoverImagePath,
                BookTitle = string.IsNullOrWhiteSpace(ExportEpubBookTitle) ? null : ExportEpubBookTitle,
                Author = string.IsNullOrWhiteSpace(ExportEpubAuthor) ? null : ExportEpubAuthor,
                Translator = string.IsNullOrWhiteSpace(ExportEpubTranslator) ? null : ExportEpubTranslator,
                Language = string.IsNullOrWhiteSpace(ExportEpubLanguage) ? null : ExportEpubLanguage,
                Description = string.IsNullOrWhiteSpace(ExportEpubDescription) ? null : ExportEpubDescription,
                ChapterTitleMode = MapEpubTitleMode(SelectedExportChapterTitleMode),
                ChapterTitlePattern = ExportEpubChapterTitlePattern,
                RemoveFirstLineWhenUsedAsTitle = ExportEpubRemoveFirstLineWhenUsedAsTitle,
                IncludeEpub3Navigation = true,
                BodyMarginTopPercent = ExportEpubMarginTopPercent,
                BodyMarginRightPercent = ExportEpubMarginRightPercent,
                BodyMarginBottomPercent = ExportEpubMarginBottomPercent,
                BodyMarginLeftPercent = ExportEpubMarginLeftPercent,
                LineHeight = ExportEpubLineHeight,
                ParagraphIndentEm = ExportEpubParagraphIndentEm,
                ParagraphSpacingEm = ExportEpubParagraphSpacingEm,
                ChapterTitleFontSizeEm = ExportEpubTitleFontSizeEm,
                ChapterTitleBottomMarginEm = ExportEpubTitleBottomMarginEm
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

    private void PopulateExportMetadataDefaults()
    {
        if (CurrentProject is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ExportEpubBookTitle))
        {
            ExportEpubBookTitle = CurrentProject.Metadata.Title;
        }

        if (string.IsNullOrWhiteSpace(ExportEpubAuthor))
        {
            ExportEpubAuthor = CurrentProject.Metadata.Author;
        }

        if (string.IsNullOrWhiteSpace(ExportEpubTranslator))
        {
            ExportEpubTranslator = CurrentProject.Metadata.Translator;
        }

        if (string.IsNullOrWhiteSpace(ExportEpubLanguage))
        {
            ExportEpubLanguage = string.IsNullOrWhiteSpace(CurrentProject.Metadata.TargetLanguage)
                ? "vi-VN"
                : CurrentProject.Metadata.TargetLanguage;
        }

        if (string.IsNullOrWhiteSpace(ExportEpubDescription))
        {
            ExportEpubDescription = CurrentProject.Metadata.Description;
        }
    }

    private static EpubChapterTitleMode MapEpubTitleMode(string value)
    {
        return value switch
        {
            "First line" => EpubChapterTitleMode.FirstLine,
            "Pattern" => EpubChapterTitleMode.Pattern,
            _ => EpubChapterTitleMode.ReviewTitle
        };
    }

    private void ClearProjectScopedCaches()
    {
        LastImportResult = null;
        Chapters.Clear();
        ChapterWarnings.Clear();
        Segments.Clear();
        Jobs.Clear();
        JobChapterProgress.Clear();
        JobItems.Clear();
        JobItemStatus = "Select a job to inspect segment progress.";
        JobGlossaryReportLines.Clear();
        JobGlossaryReportStatus = "Select a job to inspect glossary snapshot and apply report.";
        DictionaryEntries.Clear();
        GlossarySuggestions.Clear();
        CustomGlossaries.Clear();
        ClearCustomGlossaryEntryRows();
        ReviewChapters.Clear();
        ReviewEditorChapters.Clear();
        ReviewVersions.Clear();
        ReviewPatches.Clear();
        ReviewQualityIssues.Clear();
        _allReviewChapters.Clear();
        SelectedJob = null;
        SelectedJobItem = null;
        SelectedDictionaryEntry = null;
        SelectedCustomGlossary = null;
        SelectedJobCustomGlossary = null;
        SelectedReviewChapter = null;
        SelectedReviewEditorChapter = null;
        ClearOpenReviewEditor();
        ClearReviewPatchForm();
        OnPropertyChanged(nameof(ChapterWarningsVisibility));
        OnPropertyChanged(nameof(ChapterEmptyVisibility));
        OnPropertyChanged(nameof(JobSetupChapterVisibility));
        OnPropertyChanged(nameof(JobSetupEmptyVisibility));
        OnPropertyChanged(nameof(SegmentPreviewVisibility));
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
            if (HasExistingActiveOrCompletedTranslateJob(existingJobs, chapter.SourceFilePath, profile, promptProfile))
            {
                _projectDialogService.ShowInfo("A pending, running, paused, failed, or completed translate job already exists for this chapter with the same provider and prompt profile.", "Create Translate Job");
                return;
            }

            await SaveSelectedCustomGlossaryForJobSnapshotAsync();
            var job = await _translationJobService.CreateTranslateJobAsync(CurrentProject, chapter.SourceFilePath, profile, promptProfile, CreateSegmentSettings(), CreateJobExecutionOptions());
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
            var failed = new List<string>();
            var includedChapterPaths = new List<string>();

            foreach (var chapter in selectedChapters)
            {
                if (HasExistingActiveOrCompletedTranslateJob(existingJobs, chapter.SourceFilePath, profile, promptProfile))
                {
                    skippedExisting++;
                    continue;
                }

                includedChapterPaths.Add(chapter.SourceFilePath);
            }

            if (includedChapterPaths.Count > 0)
            {
                try
                {
                    await SaveSelectedCustomGlossaryForJobSnapshotAsync();
                    _ = await _translationJobService.CreateTranslateJobAsync(CurrentProject, includedChapterPaths, profile, promptProfile, CreateSegmentSettings(), CreateJobExecutionOptions());
                }
                catch (Exception ex)
                {
                    failed.Add(ex.Message);
                }
            }

            await LoadJobsAsync();
            NavigateTo("Jobs");

            var message = $"Created {(includedChapterPaths.Count > 0 && failed.Count == 0 ? 1 : 0)} translate job for {includedChapterPaths.Count} chapter(s). Skipped {skippedExisting} chapter(s) with existing jobs for the same provider and prompt profile. Segment plans are generated automatically as part of the job.";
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
            await LoadJobDebugModeAsync();
            if (JobDebugModeEnabled)
            {
                JobDebugConsoleVisible = true;
                AppendJobDebugLine(new JobDebugEvent
                {
                    JobId = job.Id,
                    Category = "debug",
                    Message = "Run command sent from UI."
                });
            }

            using var refreshCts = new CancellationTokenSource();
            var refreshTask = MonitorRunningJobReviewQueueAsync(CurrentProject, job.Id, refreshCts.Token);
            AITranslateStudio.Core.Jobs.TranslationJob updatedJob;
            try
            {
                updatedJob = await _translationJobService.RunJobAsync(CurrentProject, job.Id);
            }
            finally
            {
                refreshCts.Cancel();
                await IgnoreCancellationAsync(refreshTask);
            }

            ReplaceJobRow(updatedJob);
            LoadJobItems(updatedJob);
            await RefreshReviewQueueForTranslatedJobAsync(updatedJob);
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
            LoadJobItems(updatedJob);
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
            using var refreshCts = new CancellationTokenSource();
            var refreshTask = MonitorRunningJobReviewQueueAsync(CurrentProject, job.Id, refreshCts.Token);
            AITranslateStudio.Core.Jobs.TranslationJob updatedJob;
            try
            {
                updatedJob = await _translationJobService.ResumeJobAsync(CurrentProject, job.Id);
            }
            finally
            {
                refreshCts.Cancel();
                await IgnoreCancellationAsync(refreshTask);
            }

            ReplaceJobRow(updatedJob);
            LoadJobItems(updatedJob);
            await RefreshReviewQueueForTranslatedJobAsync(updatedJob);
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
            LoadJobItems(updatedJob);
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
            if (SelectedJob?.Id == job.Id)
            {
                SelectedJob = Jobs.FirstOrDefault();
                if (SelectedJob is null)
                {
                    JobChapterProgress.Clear();
                    JobItems.Clear();
                    JobItemStatus = "Select a job to inspect segment progress.";
                    JobGlossaryReportLines.Clear();
                    JobGlossaryReportStatus = "Select a job to inspect glossary snapshot and apply report.";
                }
            }
            _projectDialogService.ShowInfo("Deleted the translation job and its generated segment output.", "Delete Job");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Delete Job Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private void OpenJobItemOutput(JobItemRowViewModel? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.OutputPath) || !File.Exists(item.OutputPath))
        {
            _projectDialogService.ShowInfo("This segment does not have translated output yet.", "Open Segment Output");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = item.OutputPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Open Segment Output Failed");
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

            _projectDialogService.ShowInfo(
                $"Processed {result.FinalChapterCount} chapter file(s). Split {result.MergedFilesSplit} merged file(s), created {result.CreatedChapterFiles} chapter file(s), and renamed {result.RenamedChapterFiles} file(s). Translation jobs will generate segment plans automatically.",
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
    private async Task ViewChapterRawAsync(ChapterRowViewModel? chapter)
    {
        if (chapter is null)
        {
            return;
        }

        try
        {
            ChapterRawPreviewText = await File.ReadAllTextAsync(chapter.SourceFilePath, Encoding.UTF8);
            ChapterRawPreviewTitle = $"{chapter.Number} - {chapter.Title} ({chapter.SourceFileName})";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "View Raw Chapter Failed");
        }
    }

    [RelayCommand(CanExecute = nameof(HasCurrentProject))]
    private async Task SplitChapterByPatternAsync(ChapterRowViewModel? chapter)
    {
        if (CurrentProject is null || chapter is null)
        {
            return;
        }

        var pattern = _projectDialogService.ShowTextInput(
            "Split Chapter By Pattern",
            "Heading regex pattern",
            DefaultChapterSplitPattern,
            isMultiline: true);
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return;
        }

        try
        {
            var result = await _chapterService.SplitMergedChapterByPatternAsync(CurrentProject, chapter.SourceFilePath, pattern);
            await LoadChapterCatalogAsync();
            _projectDialogService.ShowInfo(
                result.CreatedChapters.Count == 0
                    ? "Pattern did not find more than one chapter heading."
                    : $"Created {result.CreatedChapters.Count} chapter file(s). Original file backup: {result.OriginalFilePath}",
                "Split Chapter By Pattern");
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Split Chapter By Pattern Failed");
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
    private async Task PreviewJobSegmentsAsync()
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

            var chapter = Chapters.FirstOrDefault(chapter => chapter.IsSelected) ?? Chapters.FirstOrDefault();
            if (chapter is null)
            {
                _projectDialogService.ShowInfo("Import or process chapters before previewing job segments.", "Segment Preview");
                return;
            }

            var plan = await _segmentService.CreatePlanAsync(CurrentProject, chapter.SourceFilePath, CreateSegmentSettings());
            ShowSegmentPlan(chapter, plan);
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, "Segment Preview Failed");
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

    private static bool HasExistingActiveOrCompletedTranslateJob(
        IReadOnlyList<AITranslateStudio.Core.Jobs.TranslationJob> jobs,
        string chapterSourceFilePath,
        AITranslateStudio.Core.Providers.ProviderProfile providerProfile,
        PromptProfile promptProfile)
    {
        var fullPath = Path.GetFullPath(chapterSourceFilePath);
        return jobs.Any(job =>
            job.JobType == AITranslateStudio.Core.Jobs.TranslationJobType.Translate
            && job.Status != AITranslateStudio.Core.Jobs.TranslationJobStatus.Cancelled
            && IsSameTranslationConfig(job, providerProfile, promptProfile)
            && GetJobChapterPaths(job).Any(path => string.Equals(Path.GetFullPath(path), fullPath, StringComparison.OrdinalIgnoreCase)));
    }

    private static bool IsSameTranslationConfig(
        AITranslateStudio.Core.Jobs.TranslationJob job,
        AITranslateStudio.Core.Providers.ProviderProfile providerProfile,
        PromptProfile promptProfile)
    {
        var providerMatches = job.ProviderProfile.Id == providerProfile.Id
            && string.Equals(job.ProviderProfile.ProviderId, providerProfile.ProviderId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(job.ProviderProfile.ModelId, providerProfile.ModelId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(job.ProviderProfile.SettingsJson, providerProfile.SettingsJson, StringComparison.Ordinal)
            && string.Equals(job.ProviderProfile.ExtraProviderSettingsJson, providerProfile.ExtraProviderSettingsJson, StringComparison.Ordinal)
            && Nullable.Equals(job.ProviderProfile.Temperature, providerProfile.Temperature)
            && Nullable.Equals(job.ProviderProfile.MaxOutputTokens, providerProfile.MaxOutputTokens);
        if (!providerMatches)
        {
            return false;
        }

        if (!ProviderUsesPrompt(providerProfile) || !ProviderUsesPrompt(job.ProviderProfile))
        {
            return true;
        }

        return job.PromptProfile.Id == promptProfile.Id
            && string.Equals(job.PromptProfile.SourceLanguage, promptProfile.SourceLanguage, StringComparison.OrdinalIgnoreCase)
            && string.Equals(job.PromptProfile.TargetLanguage, promptProfile.TargetLanguage, StringComparison.OrdinalIgnoreCase)
            && string.Equals(job.PromptProfile.Genre, promptProfile.Genre, StringComparison.Ordinal)
            && string.Equals(job.PromptProfile.StylePrompt, promptProfile.StylePrompt, StringComparison.Ordinal)
            && string.Equals(job.PromptProfile.CorePromptId, promptProfile.CorePromptId, StringComparison.Ordinal)
            && string.Equals(job.PromptProfile.ReviewPrompt, promptProfile.ReviewPrompt, StringComparison.Ordinal)
            && string.Equals(job.PromptProfile.PolishPrompt, promptProfile.PolishPrompt, StringComparison.Ordinal)
            && string.Equals(job.PromptProfile.TerminologyRules, promptProfile.TerminologyRules, StringComparison.Ordinal)
            && string.Equals(job.PromptProfile.OutputRules, promptProfile.OutputRules, StringComparison.Ordinal)
            && job.PromptProfile.UseProjectDictionary == promptProfile.UseProjectDictionary
            && job.PromptProfile.UseContextHints == promptProfile.UseContextHints;
    }

    private static bool ProviderUsesPrompt(AITranslateStudio.Core.Providers.ProviderProfile providerProfile)
    {
        return providerProfile.Category != AITranslateStudio.Core.Providers.ProviderCategory.MachineTranslation;
    }

    private static IReadOnlyList<string> GetJobChapterPaths(AITranslateStudio.Core.Jobs.TranslationJob job)
    {
        if (job.ChapterSourceFilePaths.Count > 0)
        {
            return job.ChapterSourceFilePaths;
        }

        return string.IsNullOrWhiteSpace(job.ChapterSourceFilePath) ? [] : [job.ChapterSourceFilePath];
    }

    private async Task RefreshReviewQueueForTranslatedJobAsync(AITranslateStudio.Core.Jobs.TranslationJob job)
    {
        if (CurrentProject is null || job.CompletedSegments == 0)
        {
            return;
        }

        await LoadReviewQueueAsync();
    }

    private async Task MonitorRunningJobReviewQueueAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            var job = await _translationJobService.LoadJobAsync(workspace, jobId, cancellationToken);
            if (job is null)
            {
                return;
            }

            var reviewQueue = job.CompletedSegments == 0
                ? null
                : await _reviewService.LoadReviewQueueAsync(workspace, cancellationToken);
            await UpdateRunningJobUiAsync(workspace, job, reviewQueue, cancellationToken);

            if (job.Status is AITranslateStudio.Core.Jobs.TranslationJobStatus.Completed
                or AITranslateStudio.Core.Jobs.TranslationJobStatus.Failed
                or AITranslateStudio.Core.Jobs.TranslationJobStatus.Cancelled
                or AITranslateStudio.Core.Jobs.TranslationJobStatus.Paused)
            {
                return;
            }
        }
    }

    private Task UpdateRunningJobUiAsync(
        ProjectWorkspace workspace,
        AITranslateStudio.Core.Jobs.TranslationJob job,
        IReadOnlyList<ReviewChapter>? reviewQueue,
        CancellationToken cancellationToken)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            ApplyRunningJobUiUpdate(workspace, job, reviewQueue);
            return Task.CompletedTask;
        }

        return dispatcher.InvokeAsync(() => ApplyRunningJobUiUpdate(workspace, job, reviewQueue), System.Windows.Threading.DispatcherPriority.Background, cancellationToken).Task;
    }

    private void ApplyRunningJobUiUpdate(ProjectWorkspace workspace, AITranslateStudio.Core.Jobs.TranslationJob job, IReadOnlyList<ReviewChapter>? reviewQueue)
    {
        if (!string.Equals(CurrentProject?.RootPath, workspace.RootPath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        ReplaceJobRow(job);
        if (SelectedJob?.Id == job.Id)
        {
            LoadJobItems(job);
        }

        if (reviewQueue is null)
        {
            return;
        }

        _allReviewChapters.Clear();
        _allReviewChapters.AddRange(reviewQueue);
        ApplyReviewQueueFilter();
        RefreshReviewEditorChapterOptions();
    }

    private static async Task IgnoreCancellationAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private SegmentSettings CreateSegmentSettings()
    {
        var targetTokens = Math.Max(1, SegmentTargetTokens);
        var maximumTokens = Math.Max(targetTokens, SegmentMaximumTokens);

        return new SegmentSettings
        {
            TargetTokens = targetTokens,
            MaximumTokens = maximumTokens,
            IncludeOverlapContext = SegmentIncludeOverlapContext,
            OverlapTokenLimit = SegmentIncludeOverlapContext ? Math.Max(0, SegmentOverlapTokenLimit) : 0
        };
    }

    private async Task LoadJobSettingsForSelectedProviderAsync()
    {
        var profile = SelectedProviderProfile?.Profile;
        if (profile is null)
        {
            ApplyDefaultJobSettings();
            JobSettingsStatus = "Job settings use defaults until a provider profile is selected.";
            return;
        }

        try
        {
            var settings = await _settingsService.LoadAsync();
            var key = CreateJobProviderSettingsKey(profile);
            var saved = settings.JobProviderSettings.FirstOrDefault(existing => string.Equals(existing.Key, key, StringComparison.Ordinal));
            if (saved is null)
            {
                ApplyDefaultJobSettings();
                JobSettingsStatus = $"Using default job settings for {profile.Name}.";
                return;
            }

            ApplyJobSettings(saved.SegmentSettings, saved.ExecutionOptions);
            JobSettingsStatus = $"Loaded saved job settings for {profile.Name}.";
        }
        catch (Exception ex)
        {
            JobSettingsStatus = "Failed to load job settings.";
            _projectDialogService.ShowError(ex.Message, "Load Job Settings Failed");
        }
    }

    private void ApplyDefaultJobSettings()
    {
        ApplyJobSettings(new SegmentSettings(), new AITranslateStudio.Core.Jobs.JobExecutionOptions
        {
            EnablePreTranslationGlossary = false,
            UseSelectedPreTranslationGlossaryEntriesOnly = false,
            ReplaceGlossaryRawWithTags = false,
            RestoreGlossaryTagsAfterTranslation = false,
            EnableTranslatedChapterTitle = false
        });
    }

    private void ApplyJobSettings(SegmentSettings segmentSettings, AITranslateStudio.Core.Jobs.JobExecutionOptions executionOptions)
    {
        SegmentTargetTokens = segmentSettings.TargetTokens;
        SegmentMaximumTokens = segmentSettings.MaximumTokens;
        SegmentIncludeOverlapContext = segmentSettings.IncludeOverlapContext;
        SegmentOverlapTokenLimit = segmentSettings.OverlapTokenLimit;
        SelectedJobSpeedMode = string.IsNullOrWhiteSpace(executionOptions.SpeedMode) ? "Safe sequential" : executionOptions.SpeedMode;
        JobTimeoutSeconds = executionOptions.TimeoutSeconds;
        JobRetryCount = executionOptions.RetryCount;
        JobEnableApiRateLimit = executionOptions.EnableApiRateLimit;
        JobRequestsPerMinute = executionOptions.RequestsPerMinute;
        JobTokensPerMinute = executionOptions.TokensPerMinute;
        JobRequestsPerDay = executionOptions.RequestsPerDay;
        JobEnablePreTranslationGlossary = executionOptions.EnablePreTranslationGlossary;
        JobUseSelectedPreTranslationGlossaryEntriesOnly = executionOptions.UseSelectedPreTranslationGlossaryEntriesOnly;
        JobReplaceGlossaryRawWithTags = executionOptions.ReplaceGlossaryRawWithTags;
        JobRestoreGlossaryTagsAfterTranslation = executionOptions.RestoreGlossaryTagsAfterTranslation;
        JobEnableTranslatedChapterTitle = executionOptions.EnableTranslatedChapterTitle;
        JobChapterTitlePrompt = string.IsNullOrWhiteSpace(executionOptions.ChapterTitlePrompt)
            ? "Translate and normalize the chapter title into Vietnamese. Return exactly one line using this format: Chương {number}: <translated title>. Do not add notes."
            : executionOptions.ChapterTitlePrompt;
        if (!string.IsNullOrWhiteSpace(executionOptions.PreTranslationGlossaryId))
        {
            SelectedJobCustomGlossary = CustomGlossaries.FirstOrDefault(glossary => string.Equals(glossary.Id, executionOptions.PreTranslationGlossaryId, StringComparison.Ordinal))
                ?? SelectedJobCustomGlossary;
        }
        else
        {
            SelectedJobCustomGlossary = null;
        }
    }

    private AITranslateStudio.Core.Jobs.JobExecutionOptions CreateJobExecutionOptions()
    {
        var baseOptions = CreateBaseJobExecutionOptions();
        var selectedPreTranslationEntryIds = JobUseSelectedPreTranslationGlossaryEntriesOnly
            ? CustomGlossaryEntries
                .Where(entry => entry.IsSelected)
                .Select(entry => entry.Id)
                .ToArray()
            : [];
        if (JobEnablePreTranslationGlossary
            && JobUseSelectedPreTranslationGlossaryEntriesOnly
            && selectedPreTranslationEntryIds.Length == 0)
        {
            throw new InvalidOperationException("Select at least one custom glossy entry or turn off Selected only.");
        }

        return baseOptions with
        {
            EnablePreTranslationGlossary = JobEnablePreTranslationGlossary && SelectedJobCustomGlossary is not null,
            PreTranslationGlossaryId = SelectedJobCustomGlossary?.Id,
            PreTranslationGlossaryName = SelectedJobCustomGlossary?.Name,
            UseSelectedPreTranslationGlossaryEntriesOnly = JobUseSelectedPreTranslationGlossaryEntriesOnly,
            SelectedPreTranslationGlossaryEntryIds = selectedPreTranslationEntryIds,
            ReplaceGlossaryRawWithTags = JobReplaceGlossaryRawWithTags,
            RestoreGlossaryTagsAfterTranslation = JobRestoreGlossaryTagsAfterTranslation,
            EnableTranslatedChapterTitle = JobEnableTranslatedChapterTitle,
            ChapterTitlePrompt = JobChapterTitlePrompt.Trim()
        };
    }

    private AITranslateStudio.Core.Jobs.JobExecutionOptions CreatePortableJobExecutionOptionsForSettings()
    {
        return CreateBaseJobExecutionOptions() with
        {
            EnablePreTranslationGlossary = false,
            PreTranslationGlossaryId = null,
            PreTranslationGlossaryName = null,
            UseSelectedPreTranslationGlossaryEntriesOnly = false,
            SelectedPreTranslationGlossaryEntryIds = [],
            ReplaceGlossaryRawWithTags = false,
            RestoreGlossaryTagsAfterTranslation = false,
            EnableTranslatedChapterTitle = false,
            ChapterTitlePrompt = string.Empty
        };
    }

    private AITranslateStudio.Core.Jobs.JobExecutionOptions CreateBaseJobExecutionOptions()
    {
        var requestsPerMinute = Math.Max(0, JobRequestsPerMinute);
        var tokensPerMinute = Math.Max(0, JobTokensPerMinute);
        var requestsPerDay = Math.Max(0, JobRequestsPerDay);
        var hasRateLimit = requestsPerMinute > 0 || tokensPerMinute > 0 || requestsPerDay > 0;

        return new AITranslateStudio.Core.Jobs.JobExecutionOptions
        {
            TimeoutSeconds = Math.Clamp(JobTimeoutSeconds, 1, 3600),
            RetryCount = Math.Clamp(JobRetryCount, 1, 20),
            SpeedMode = string.IsNullOrWhiteSpace(SelectedJobSpeedMode) ? "Safe sequential" : SelectedJobSpeedMode,
            EnableApiRateLimit = JobEnableApiRateLimit && hasRateLimit,
            RequestsPerMinute = requestsPerMinute,
            TokensPerMinute = tokensPerMinute,
            RequestsPerDay = requestsPerDay
        };
    }

    private static string CreateJobProviderSettingsKey(AITranslateStudio.Core.Providers.ProviderProfile profile)
    {
        return $"{profile.Id:N}:{CreateProviderSettingsHash(profile)}";
    }

    private static string CreateProviderSettingsHash(AITranslateStudio.Core.Providers.ProviderProfile profile)
    {
        var raw = string.Join("\n",
        [
            profile.ProviderId,
            profile.ModelId,
            profile.SettingsJson,
            profile.ExtraProviderSettingsJson
        ]);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private void ShowSegmentPlan(ChapterRowViewModel chapter, SegmentPlan plan)
    {
        Segments.Clear();

        foreach (var segment in plan.Segments)
        {
            Segments.Add(new SegmentRowViewModel(segment));
        }

        SegmentPreviewHeader = $"Job preview: {chapter.Number} - {chapter.Title} ({plan.Segments.Count} segments)";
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
        OnPropertyChanged(nameof(JobSetupChapterVisibility));
        OnPropertyChanged(nameof(JobSetupEmptyVisibility));
        OnPropertyChanged(nameof(SegmentPreviewVisibility));
    }

    private void NavigateTo(string title)
    {
        var page = Pages.First(page => page.Title == title);
        Navigate(page);
    }

    private async Task LoadJobsPageCachesAsync()
    {
        await LoadProviderProfilesAsync();
        await LoadPromptProfilesAsync();
        await LoadTranslationPresetsAsync();
        await LoadChapterCatalogAsync();
        await LoadJobsAsync();
        await LoadCustomGlossariesAsync();
        await LoadJobSettingsForSelectedProviderAsync();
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
        var previousGlossarySelection = SelectedGlossaryProviderProfile?.ProfileId;
        var previousAiReviewSelection = SelectedAiReviewProviderProfile?.ProfileId;
        ProviderProfiles.Clear();

        foreach (var profile in await _providerProfileService.LoadProfilesAsync())
        {
            ProviderProfiles.Add(new ProviderRowViewModel(profile));
        }

        SelectedProviderProfile = ProviderProfiles.FirstOrDefault(profile => profile.ProfileId == previousSelection)
            ?? ProviderProfiles.FirstOrDefault();
        SelectedGlossaryProviderProfile = ProviderProfiles.FirstOrDefault(profile => profile.ProfileId == previousGlossarySelection)
            ?? SelectedProviderProfile;
        SelectedAiReviewProviderProfile = ProviderProfiles.FirstOrDefault(profile => profile.ProfileId == previousAiReviewSelection)
            ?? SelectedProviderProfile;
        if (ManagedProviderProfile?.ProfileId is Guid managedProfileId)
        {
            RefreshManagedProviderAfterProfileReload(managedProfileId);
        }
    }

    private void RefreshManagedProviderAfterProfileReload(Guid profileId)
    {
        var reloadedProfile = ProviderProfiles.FirstOrDefault(profile => profile.ProfileId == profileId);
        if (ManagedProviderProfile?.ProfileId == profileId)
        {
            ManagedProviderProfile = reloadedProfile;
        }

        RefreshProviderKeys(reloadedProfile?.Profile);
    }

    private void RefreshProviderKeys(AITranslateStudio.Core.Providers.ProviderProfile? profile = null)
    {
        ProviderKeys.Clear();
        profile ??= ManagedProviderProfile?.Profile;
        if (profile is null)
        {
            return;
        }

        foreach (var key in profile.KeyPool.OrderBy(key => key.Priority).ThenBy(key => key.DisplayName, StringComparer.OrdinalIgnoreCase))
        {
            ProviderKeys.Add(new ProviderKeyRowViewModel(profile.Id, profile.Name, key));
        }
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
        var row = new JobRowViewModel(job);

        if (existing is not null)
        {
            var index = Jobs.IndexOf(existing);
            Jobs[index] = row;
            if (SelectedJob?.Id == job.Id)
            {
                SelectedJob = row;
            }
            return;
        }

        Jobs.Insert(0, row);
        SelectedJob = row;
    }

    private async Task LoadJobsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var selectedJobId = SelectedJob?.Id;
        Jobs.Clear();

        foreach (var job in await _translationJobService.LoadJobsAsync(CurrentProject))
        {
            Jobs.Add(new JobRowViewModel(job));
        }

        SelectedJob = Jobs.FirstOrDefault(job => job.Id == selectedJobId) ?? Jobs.FirstOrDefault();
        if (SelectedJob is null)
        {
            JobItems.Clear();
            JobChapterProgress.Clear();
            JobItemStatus = "No translation jobs yet.";
            JobGlossaryReportLines.Clear();
            JobGlossaryReportStatus = "No translation jobs yet.";
        }
    }

    private async Task LoadSelectedJobItemsAsync(JobRowViewModel? job)
    {
        if (CurrentProject is null || job is null)
        {
            JobItems.Clear();
            JobChapterProgress.Clear();
            JobGlossaryReportLines.Clear();
            JobItemStatus = "Select a job to inspect segment progress.";
            JobGlossaryReportStatus = "Select a job to inspect glossary snapshot and apply report.";
            return;
        }

        try
        {
            var loadedJob = await _translationJobService.LoadJobAsync(CurrentProject, job.Id);
            if (loadedJob is null)
            {
                JobItems.Clear();
                JobChapterProgress.Clear();
                JobGlossaryReportLines.Clear();
                JobItemStatus = "Selected job was not found.";
                JobGlossaryReportStatus = "Selected job was not found.";
                return;
            }

            LoadJobItems(loadedJob);
        }
        catch (Exception ex)
        {
            JobItemStatus = $"Could not load job progress: {ex.Message}";
        }
    }

    private void LoadJobItems(AITranslateStudio.Core.Jobs.TranslationJob job)
    {
        JobChapterProgress.Clear();
        foreach (var group in job.Items
            .GroupBy(item => string.IsNullOrWhiteSpace(item.ChapterSourceFilePath) ? job.ChapterSourceFilePath : item.ChapterSourceFilePath)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            JobChapterProgress.Add(new JobChapterProgressRowViewModel(group.Key, group.ToArray()));
        }

        JobItems.Clear();
        foreach (var item in job.Items
            .OrderBy(item => item.ChapterSourceFilePath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.SegmentIndex))
        {
            JobItems.Add(new JobItemRowViewModel(item));
        }

        JobItemStatus = job.Items.Count == 0
            ? "This job has no segment items yet. Run it once to generate job-owned segment plans."
            : $"{job.CompletedSegments}/{job.TotalSegments} segment(s) completed, {job.FailedSegments} failed.";

        LoadJobGlossaryReport(job);
    }

    private void LoadJobGlossaryReport(AITranslateStudio.Core.Jobs.TranslationJob job)
    {
        JobGlossaryReportLines.Clear();
        if (CurrentProject is null)
        {
            JobGlossaryReportStatus = "Open a project to inspect glossary reports.";
            return;
        }

        var snapshotText = string.IsNullOrWhiteSpace(job.GlossarySnapshotName)
            ? "No glossary snapshot"
            : $"Snapshot: {job.GlossarySnapshotName} ({job.GlossarySnapshotEntryCount:N0} entries)";
        var reportPath = GetJobGlossaryApplyReportPath(CurrentProject, job.Id);
        if (!File.Exists(reportPath))
        {
            JobGlossaryReportStatus = $"{snapshotText}. No apply report yet.";
            return;
        }

        try
        {
            var applied = 0;
            var skipped = 0;
            var missing = 0;
            var unrestored = 0;
            var recentReports = new Queue<GlossaryApplyReport>();
            foreach (var line in File.ReadLines(reportPath, Encoding.UTF8).Where(line => !string.IsNullOrWhiteSpace(line)))
            {
                var report = JsonSerializer.Deserialize<GlossaryApplyReport>(line, GlossaryJsonOptions);
                if (report is null)
                {
                    continue;
                }

                applied += report.AppliedCount;
                skipped += report.SkippedOverlapCount;
                missing += report.MissingTargetTexts.Count;
                unrestored += report.UnrestoredTokens.Count;
                recentReports.Enqueue(report);
                while (recentReports.Count > 40)
                {
                    recentReports.Dequeue();
                }
            }

            JobGlossaryReportStatus = $"{snapshotText}. Applied {applied:N0}, skipped overlaps {skipped:N0}, missing targets {missing:N0}, unrestored tokens {unrestored:N0}.";

            foreach (var report in recentReports.OrderBy(report => report.CreatedAtUtc))
            {
                var sourceName = Path.GetFileName(report.ChapterSourceFilePath);
                JobGlossaryReportLines.Add($"{sourceName} seg {report.SegmentIndex:0000}: applied {report.AppliedCount}, skipped {report.SkippedOverlapCount}");
                foreach (var match in report.Matches.Take(6))
                {
                    JobGlossaryReportLines.Add($"  {match.RawText} -> {match.Token}");
                }

                foreach (var match in report.SkippedOverlaps.Take(3))
                {
                    JobGlossaryReportLines.Add($"  skipped overlap: {match.RawText}");
                }

                foreach (var target in report.MissingTargetTexts.Take(4))
                {
                    JobGlossaryReportLines.Add($"  missing target: {target}");
                }

                foreach (var token in report.UnrestoredTokens.Take(4))
                {
                    JobGlossaryReportLines.Add($"  unrestored token: {token}");
                }
            }
        }
        catch (Exception ex)
        {
            JobGlossaryReportStatus = $"Could not read glossary apply report: {ex.Message}";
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

    private async Task RefreshOpenReviewEditorAfterQueueLoadAsync()
    {
        if (CurrentProject is null || _openReviewChapter is null)
        {
            return;
        }

        var refreshed = _allReviewChapters.FirstOrDefault(chapter => chapter.ChapterNumber == _openReviewChapter.ChapterNumber);
        if (refreshed is null)
        {
            ClearOpenReviewEditor();
            return;
        }

        if (refreshed.UpdatedAtUtc <= _openReviewChapter.UpdatedAtUtc)
        {
            return;
        }

        var canReloadMachineDraft =
            _openReviewChapter.Status == ReviewChapterStatus.Translated
            && refreshed.Status == ReviewChapterStatus.Translated
            && !ReviewEditorIsReadOnly;

        _openReviewChapter = refreshed;
        ReviewEditorTitle = $"{refreshed.ChapterNumber:0000} - {refreshed.Title}";
        ReviewEditorIsReadOnly = refreshed.IsApprovedLocked;

        if (!canReloadMachineDraft)
        {
            RefreshReviewEditorChapterOptions();
            return;
        }

        CancelReviewAutosaveDebounce();
        var text = await _reviewService.LoadDraftTextAsync(CurrentProject, refreshed.ChapterNumber);
        _suppressReviewAutosave = true;
        ReviewEditorText = text;
        _suppressReviewAutosave = false;
        ReviewAutosaveStatus = "Updated from latest job output";
        await LoadReviewVersionsAsync(refreshed.ChapterNumber);
        await LoadReviewPatchesAsync(refreshed.ChapterNumber);
        RefreshReviewEditorChapterOptions();
        SyncSelectedReviewEditorChapter(refreshed.ChapterNumber);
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
            ReplaceReviewChapter(_openReviewChapter);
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

    private IReadOnlyList<GlossarySuggestionRowViewModel> SelectedGlossarySuggestions()
    {
        return GlossarySuggestions.Where(suggestion => suggestion.IsSelected).ToArray();
    }

    private IReadOnlyList<GlossarySuggestionRowViewModel> GlossaryRowsReadyForManualAdd()
    {
        var selected = SelectedGlossarySuggestions();
        return selected.Count > 0
            ? selected
            : GlossarySuggestions.Where(row => !string.IsNullOrWhiteSpace(row.TargetText)).ToArray();
    }

    private async Task RefreshSelectedGlossarySuggestionsAsync(bool useAiClassification, string title)
    {
        if (CurrentProject is null)
        {
            return;
        }

        var selected = SelectedGlossarySuggestions();
        if (selected.Count == 0)
        {
            _projectDialogService.ShowInfo("Select at least one glossary suggestion first.", title);
            return;
        }

        try
        {
            var provider = SelectedGlossaryProviderProfile?.Profile
                ?? throw new InvalidOperationException("Select a real provider profile before refreshing glossary suggestions.");

            if (string.Equals(provider.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Select a real provider profile before refreshing glossary suggestions.");
            }

            var config = new GlossaryBuildJobConfig
            {
                ProjectId = CurrentProject.Metadata.Id.ToString("N"),
                BatchSize = Math.Max(1, GlossaryBuilderBatchSize),
                MaxCandidates = selected.Count,
                UseAiClassification = useAiClassification
            };
            var candidates = selected
                .Select(row => row.ToSuggestion())
                .Select(suggestion => new PhraseCandidate
                {
                    ProjectId = config.ProjectId,
                    SourceText = suggestion.SourceText,
                    OccurrenceCount = suggestion.OccurrenceCount,
                    PhraseLength = suggestion.SourceText.Length,
                    SampleContexts = suggestion.SampleContexts
                })
                .ToArray();

            GlossaryBuilderStatus = useAiClassification
                ? $"Classifying {selected.Count} selected suggestion(s)..."
                : $"Retrying translation for {selected.Count} selected suggestion(s)...";
            var refreshed = await _aiGlossarySuggestionService.SuggestAsync(CurrentProject, config, candidates, provider);
            foreach (var suggestion in refreshed)
            {
                var row = GlossarySuggestions.FirstOrDefault(existing => string.Equals(existing.SourceText, suggestion.SourceText, StringComparison.Ordinal));
                row?.ReplaceSuggestion(suggestion);
            }

            await SaveGlossarySuggestionsAsync();
            GlossaryBuilderStatus = $"Refreshed {refreshed.Count} selected suggestion(s).";
        }
        catch (Exception ex)
        {
            _projectDialogService.ShowError(ex.Message, $"{title} Failed");
        }
    }

    private async Task LoadGlossarySuggestionsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        var suggestions = await _glossarySuggestionStore.LoadAsync(CurrentProject);
        GlossarySuggestions.Clear();
        foreach (var suggestion in suggestions.OrderByDescending(suggestion => suggestion.OccurrenceCount).ThenBy(suggestion => suggestion.SourceText, StringComparer.Ordinal))
        {
            GlossarySuggestions.Add(new GlossarySuggestionRowViewModel(suggestion));
        }

        GlossaryBuilderStatus = suggestions.Count == 0
            ? "AI Glossary Builder is ready."
            : $"Loaded {suggestions.Count} saved glossary suggestion(s).";
    }

    private async Task SaveGlossarySuggestionsAsync()
    {
        if (CurrentProject is null)
        {
            return;
        }

        await _glossarySuggestionStore.SaveAsync(CurrentProject, GlossarySuggestions.Select(row => row.ToSuggestion()).ToArray());
    }

    private async Task LoadCustomGlossariesAsync(string? selectGlossaryId = null)
    {
        if (CurrentProject is null)
        {
            return;
        }

        var glossaries = await _customGlossaryStore.LoadAllAsync(CurrentProject);
        var selectedId = selectGlossaryId ?? SelectedCustomGlossary?.Id ?? SelectedJobCustomGlossary?.Id;
        CustomGlossaries.Clear();
        foreach (var glossary in glossaries)
        {
            CustomGlossaries.Add(new CustomGlossaryRowViewModel(glossary));
        }

        SelectedCustomGlossary = CustomGlossaries.FirstOrDefault(glossary => string.Equals(glossary.Id, selectedId, StringComparison.Ordinal))
            ?? CustomGlossaries.FirstOrDefault();
        SelectedJobCustomGlossary = CustomGlossaries.FirstOrDefault(glossary => string.Equals(glossary.Id, selectedId, StringComparison.Ordinal))
            ?? SelectedCustomGlossary;
        if (SelectedCustomGlossary is not null)
        {
            CustomGlossaryName = SelectedCustomGlossary.Name;
        }

        LoadCustomGlossaryEntries(SelectedCustomGlossary?.Glossary);
        NotifyCustomGlossaryStatsChanged();
    }

    private void LoadCustomGlossaryEntries(CustomGlossary? glossary)
    {
        ClearCustomGlossaryEntryRows();
        if (glossary is null)
        {
            NotifyCustomGlossaryStatsChanged();
            return;
        }

        foreach (var entry in glossary.Entries.OrderBy(entry => entry.RawText, StringComparer.Ordinal))
        {
            AddCustomGlossaryEntryRow(entry, refreshView: false);
        }

        RefreshCustomGlossaryLibraryView();
    }

    private void AddCustomGlossaryEntryRow(CustomGlossaryEntry entry, bool refreshView = true)
    {
        var row = new CustomGlossaryEntryRowViewModel(entry);
        row.PropertyChanged += OnCustomGlossaryEntryRowPropertyChanged;
        CustomGlossaryEntries.Add(row);
        if (refreshView)
        {
            RefreshCustomGlossaryLibraryView();
        }
    }

    private void ClearCustomGlossaryEntryRows()
    {
        foreach (var row in CustomGlossaryEntries)
        {
            row.PropertyChanged -= OnCustomGlossaryEntryRowPropertyChanged;
        }

        CustomGlossaryEntries.Clear();
        FilteredCustomGlossaryEntries.Clear();
    }

    private void OnCustomGlossaryEntryRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, nameof(CustomGlossaryEntryRowViewModel.RawText), StringComparison.Ordinal)
            || string.Equals(e.PropertyName, nameof(CustomGlossaryEntryRowViewModel.TargetText), StringComparison.Ordinal)
            || string.Equals(e.PropertyName, nameof(CustomGlossaryEntryRowViewModel.Tag), StringComparison.Ordinal)
            || string.Equals(e.PropertyName, nameof(CustomGlossaryEntryRowViewModel.Type), StringComparison.Ordinal)
            || string.Equals(e.PropertyName, nameof(CustomGlossaryEntryRowViewModel.Strategy), StringComparison.Ordinal))
        {
            RefreshCustomGlossaryLibraryView();
        }
    }

    private void NotifyCustomGlossaryStatsChanged()
    {
        OnPropertyChanged(nameof(CustomGlossaryStatsText));
    }

    private void RefreshCustomGlossaryLibraryView()
    {
        UpdateCustomGlossaryEntryStatuses();
        FilteredCustomGlossaryEntries.Clear();
        foreach (var row in CustomGlossaryEntries.Where(IsCustomGlossaryEntryVisible))
        {
            FilteredCustomGlossaryEntries.Add(row);
        }

        NotifyCustomGlossaryStatsChanged();
    }

    private void UpdateCustomGlossaryEntryStatuses()
    {
        var rawCounts = CustomGlossaryEntries
            .Select(row => row.RawText.Trim())
            .Where(raw => !string.IsNullOrWhiteSpace(raw))
            .GroupBy(raw => raw, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        var tagCounts = CustomGlossaryEntries
            .Select(row => row.Tag.Trim())
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .GroupBy(tag => tag, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        foreach (var row in CustomGlossaryEntries)
        {
            var raw = row.RawText.Trim();
            var tag = row.Tag.Trim();
            var issues = new List<string>();
            if (string.IsNullOrWhiteSpace(raw))
            {
                issues.Add("Missing raw");
            }
            else if (rawCounts.TryGetValue(raw, out var rawCount) && rawCount > 1)
            {
                issues.Add("Duplicate raw");
            }

            if (string.IsNullOrWhiteSpace(row.TargetText))
            {
                issues.Add("Missing target");
            }

            if (string.IsNullOrWhiteSpace(tag))
            {
                issues.Add("Missing tag");
            }
            else if (tagCounts.TryGetValue(tag, out var tagCount) && tagCount > 1)
            {
                issues.Add("Duplicate tag");
            }

            row.SetLibraryStatus(issues.Count == 0 ? "Ready" : string.Join(", ", issues), issues.Count > 0);
        }
    }

    private bool IsCustomGlossaryEntryVisible(CustomGlossaryEntryRowViewModel row)
    {
        var searchText = CustomGlossarySearchText.Trim();
        if (!string.IsNullOrWhiteSpace(searchText)
            && !ContainsIgnoreCase(row.RawText, searchText)
            && !ContainsIgnoreCase(row.TargetText, searchText)
            && !ContainsIgnoreCase(row.Tag, searchText)
            && !ContainsIgnoreCase(row.Note ?? string.Empty, searchText)
            && !ContainsIgnoreCase(row.TypeText, searchText)
            && !ContainsIgnoreCase(row.StrategyText, searchText))
        {
            return false;
        }

        return CustomGlossaryFilter switch
        {
            "Warnings" => row.HasLibraryWarning,
            "Duplicates" => row.LibraryStatus.Contains("Duplicate", StringComparison.OrdinalIgnoreCase),
            "Missing target" => string.IsNullOrWhiteSpace(row.TargetText),
            "Missing tag" => string.IsNullOrWhiteSpace(row.Tag),
            _ => true
        };
    }

    private static bool ContainsIgnoreCase(string text, string value)
    {
        return text.Contains(value, StringComparison.OrdinalIgnoreCase);
    }

    private static int ExtractTagNumber(string tag)
    {
        var digits = new string(tag.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());
        return int.TryParse(digits, out var value) ? value : 0;
    }

    private static async Task<CustomGlossary> ReadCustomGlossaryImportAsync(string path)
    {
        var extension = Path.GetExtension(path);
        if (string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            var json = await File.ReadAllTextAsync(path, Encoding.UTF8);
            var glossary = JsonSerializer.Deserialize<CustomGlossary>(json, GlossaryJsonOptions);
            if (glossary is not null && glossary.Entries.Count > 0)
            {
                return glossary;
            }

            var entries = JsonSerializer.Deserialize<List<CustomGlossaryEntry>>(json, GlossaryJsonOptions) ?? [];
            return new CustomGlossary
            {
                Name = Path.GetFileNameWithoutExtension(path),
                Entries = entries
            };
        }

        var lines = await File.ReadAllLinesAsync(path, Encoding.UTF8);
        var entriesFromTsv = new List<CustomGlossaryEntry>();
        foreach (var line in lines.Skip(HasGlossaryTsvHeader(lines) ? 1 : 0))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = SplitTsvLine(line);
            if (columns.Length == 0 || string.IsNullOrWhiteSpace(columns[0]))
            {
                continue;
            }

            entriesFromTsv.Add(new CustomGlossaryEntry
            {
                RawText = columns.ElementAtOrDefault(0)?.Trim() ?? string.Empty,
                TargetText = columns.ElementAtOrDefault(1)?.Trim() ?? string.Empty,
                Tag = columns.ElementAtOrDefault(2)?.Trim() ?? string.Empty,
                Type = ParseEnum(columns.ElementAtOrDefault(3) ?? string.Empty, GlossaryEntryType.Unknown),
                Strategy = ParseEnum(columns.ElementAtOrDefault(4) ?? string.Empty, GlossaryStrategy.ReplaceBeforeTranslate),
                Enabled = !bool.TryParse(columns.ElementAtOrDefault(5), out var enabled) || enabled,
                Priority = int.TryParse(columns.ElementAtOrDefault(6), out var priority) ? Math.Max(0, priority) : 0,
                OccurrenceCount = int.TryParse(columns.ElementAtOrDefault(7), out var occurrences) ? Math.Max(0, occurrences) : 0,
                Note = string.IsNullOrWhiteSpace(columns.ElementAtOrDefault(8)) ? null : columns[8].Trim(),
                SampleContexts = (columns.ElementAtOrDefault(9) ?? string.Empty)
                    .Split(" || ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            });
        }

        return new CustomGlossary
        {
            Name = Path.GetFileNameWithoutExtension(path),
            Entries = entriesFromTsv
        };
    }

    private static async Task WriteCustomGlossaryExportAsync(string path, CustomGlossary glossary)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        if (string.Equals(Path.GetExtension(path), ".tsv", StringComparison.OrdinalIgnoreCase))
        {
            var builder = new StringBuilder();
            builder.AppendLine("rawText\ttargetText\ttag\ttype\tstrategy\tenabled\tpriority\toccurrenceCount\tnote\tsampleContexts");
            foreach (var entry in glossary.Entries)
            {
                builder.AppendLine(string.Join('\t',
                [
                    EscapeTsvCell(entry.RawText),
                    EscapeTsvCell(entry.TargetText),
                    EscapeTsvCell(entry.Tag),
                    entry.Type.ToString(),
                    entry.Strategy.ToString(),
                    entry.Enabled.ToString(),
                    entry.Priority.ToString(),
                    entry.OccurrenceCount.ToString(),
                    EscapeTsvCell(entry.Note ?? string.Empty),
                    EscapeTsvCell(string.Join(" || ", entry.SampleContexts))
                ]));
            }

            await File.WriteAllTextAsync(path, builder.ToString(), new UTF8Encoding(false));
            return;
        }

        var json = JsonSerializer.Serialize(glossary, GlossaryJsonOptions);
        await File.WriteAllTextAsync(path, json, new UTF8Encoding(false));
    }

    private static bool HasGlossaryTsvHeader(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return false;
        }

        var firstColumn = SplitTsvLine(lines[0]).FirstOrDefault() ?? string.Empty;
        return string.Equals(firstColumn, "rawText", StringComparison.OrdinalIgnoreCase)
            || string.Equals(firstColumn, "source", StringComparison.OrdinalIgnoreCase)
            || string.Equals(firstColumn, "sourceText", StringComparison.OrdinalIgnoreCase);
    }

    private static string[] SplitTsvLine(string line)
    {
        var values = new List<string>();
        var builder = new StringBuilder();
        var escaping = false;
        foreach (var character in line)
        {
            if (escaping)
            {
                builder.Append(character switch
                {
                    't' => '\t',
                    'n' => '\n',
                    'r' => '\r',
                    '\\' => '\\',
                    _ => character
                });
                escaping = false;
                continue;
            }

            if (character == '\\')
            {
                escaping = true;
                continue;
            }

            if (character == '\t')
            {
                values.Add(builder.ToString());
                builder.Clear();
                continue;
            }

            builder.Append(character);
        }

        if (escaping)
        {
            builder.Append('\\');
        }

        values.Add(builder.ToString());
        return values.ToArray();
    }

    private static string EscapeTsvCell(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
    }

    private static string GetJobGlossaryApplyReportPath(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(workspace.RootPath, "work", "jobs", jobId.ToString("N"), "glossary-apply-report.jsonl");
    }

    private static IReadOnlyList<CustomGlossaryEntry> MergeCustomGlossaryEntries(IEnumerable<CustomGlossaryEntry> entries)
    {
        var merged = new Dictionary<string, CustomGlossaryEntry>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.RawText))
            {
                continue;
            }

            merged[entry.RawText.Trim()] = entry with
            {
                RawText = entry.RawText.Trim(),
                TargetText = entry.TargetText.Trim(),
                Tag = entry.Tag.Trim()
            };
        }

        return merged.Values.OrderBy(entry => entry.RawText, StringComparer.Ordinal).ToArray();
    }

    private static void ApplyRangeSelection<T>(ObservableCollection<T> rows, T? anchor, T current, bool isSelected)
        where T : class
    {
        if (anchor is null)
        {
            SetRowSelected(current, isSelected);
            return;
        }

        var start = rows.IndexOf(anchor);
        var end = rows.IndexOf(current);
        if (start < 0 || end < 0)
        {
            SetRowSelected(current, isSelected);
            return;
        }

        if (start > end)
        {
            (start, end) = (end, start);
        }

        for (var index = start; index <= end; index++)
        {
            SetRowSelected(rows[index], isSelected);
        }
    }

    private static void SetRowSelected(object row, bool isSelected)
    {
        switch (row)
        {
            case ChapterRowViewModel chapter:
                chapter.IsSelected = isSelected;
                break;
            case CustomGlossaryEntryRowViewModel customEntry:
                customEntry.IsSelected = isSelected;
                break;
            case GlossarySuggestionRowViewModel suggestion:
                suggestion.IsSelected = isSelected;
                break;
            case DictionaryEntryRowViewModel dictionaryEntry:
                dictionaryEntry.IsSelected = isSelected;
                break;
        }
    }

    private static string NormalizeCustomGlossaryTag(string tag, GlossaryEntryType type, int index)
    {
        var normalized = new string((tag ?? string.Empty).Trim().Where(character => char.IsLetterOrDigit(character) || character is '_' or '-').ToArray());
        if (!string.IsNullOrWhiteSpace(normalized))
        {
            return normalized;
        }

        var prefix = type switch
        {
            GlossaryEntryType.CharacterName => "mainchar",
            GlossaryEntryType.Location => "location",
            GlossaryEntryType.Organization => "org",
            GlossaryEntryType.SkillOrTechnique => "skill",
            GlossaryEntryType.CultivationTerm or GlossaryEntryType.RealmOrLevel => "term",
            GlossaryEntryType.TitleOrHonorific => "title",
            GlossaryEntryType.PronounOrAddressing => "pronoun",
            _ => "term"
        };

        return $"{prefix}{Math.Max(1, index)}";
    }

    private static DictionaryEntryType MapGlossaryType(GlossaryEntryType type)
    {
        return type switch
        {
            GlossaryEntryType.CharacterName => DictionaryEntryType.Character,
            GlossaryEntryType.Location => DictionaryEntryType.Place,
            GlossaryEntryType.Organization => DictionaryEntryType.Faction,
            GlossaryEntryType.SkillOrTechnique => DictionaryEntryType.Skill,
            GlossaryEntryType.CultivationTerm or GlossaryEntryType.RealmOrLevel => DictionaryEntryType.Cultivation,
            GlossaryEntryType.TitleOrHonorific => DictionaryEntryType.Title,
            GlossaryEntryType.PronounOrAddressing => DictionaryEntryType.Pronoun,
            GlossaryEntryType.Ignore => DictionaryEntryType.DoNotTranslate,
            _ => DictionaryEntryType.GeneralTerm
        };
    }

    private static GlossaryEntryType MapDictionaryTypeToGlossaryType(DictionaryEntryType type)
    {
        return type switch
        {
            DictionaryEntryType.Character => GlossaryEntryType.CharacterName,
            DictionaryEntryType.Place => GlossaryEntryType.Location,
            DictionaryEntryType.Faction => GlossaryEntryType.Organization,
            DictionaryEntryType.Skill => GlossaryEntryType.SkillOrTechnique,
            DictionaryEntryType.Cultivation => GlossaryEntryType.CultivationTerm,
            DictionaryEntryType.Title => GlossaryEntryType.TitleOrHonorific,
            DictionaryEntryType.Pronoun => GlossaryEntryType.PronounOrAddressing,
            DictionaryEntryType.DoNotTranslate => GlossaryEntryType.Ignore,
            _ => GlossaryEntryType.Unknown
        };
    }

    private static global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode MapGlossaryStrategy(GlossaryStrategy strategy)
    {
        return strategy switch
        {
            GlossaryStrategy.ProtectThenReplace => global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode.Token,
            GlossaryStrategy.ReplaceBeforeTranslate => global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode.DirectReplace,
            _ => global::AITranslateStudio.Core.Dictionaries.DictionaryLockMode.HintOnly
        };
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
