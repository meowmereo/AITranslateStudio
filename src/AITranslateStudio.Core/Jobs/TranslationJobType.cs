namespace AITranslateStudio.Core.Jobs;

public enum TranslationJobType
{
    Translate = 0,
    RetryFailed = 1,
    Retranslate = 2,
    Polish = 3,
    Review = 4,
    MergeChapter = 5
}
