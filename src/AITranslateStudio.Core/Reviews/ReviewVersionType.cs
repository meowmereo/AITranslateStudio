namespace AITranslateStudio.Core.Reviews;

public enum ReviewVersionType
{
    RawTranslation = 0,
    Polished = 1,
    ManualEdit = 2,
    Final = 3,
    PatchApplied = 4,
    AIReviewPatch = 5,
    ApprovedVersion = 6,
    FinalVersion = 7
}
