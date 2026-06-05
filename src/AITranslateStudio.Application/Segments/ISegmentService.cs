using AITranslateStudio.Application.Projects;

namespace AITranslateStudio.Application.Segments;

public interface ISegmentService
{
    Task<SegmentPlan> CreatePlanAsync(ProjectWorkspace workspace, string chapterSourceFilePath, SegmentSettings settings, CancellationToken cancellationToken = default);

    Task<SegmentPlan?> LoadPlanAsync(ProjectWorkspace workspace, string chapterSourceFilePath, CancellationToken cancellationToken = default);

    Task<string> MergeTranslatedSegmentsAsync(IReadOnlyList<string> translatedSegments, CancellationToken cancellationToken = default);
}
