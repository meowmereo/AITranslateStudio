namespace AITranslateStudio.Application.Importing;

public sealed record SkippedImportItem(
    string SourcePath,
    string Reason);
