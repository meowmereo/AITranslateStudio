namespace AITranslateStudio.Core.Providers;

[Flags]
public enum ProviderCapability
{
    None = 0,
    Translation = 1,
    ConnectionTest = 2,
    Streaming = 4,
    JsonOutput = 8,
    LargeContext = 16
}
