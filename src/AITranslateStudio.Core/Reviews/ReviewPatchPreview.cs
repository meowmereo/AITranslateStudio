namespace AITranslateStudio.Core.Reviews;

public sealed record ReviewPatchPreview
{
    public Guid PatchId { get; init; }

    public bool CanApply { get; init; }

    public string Before { get; init; } = string.Empty;

    public string After { get; init; } = string.Empty;

    public string DiffText { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
