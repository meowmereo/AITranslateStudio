namespace AITranslateStudio.Application.Translation;

public interface ITranslationPipeline
{
    Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default);
}
