using Newtonsoft.Json;

namespace AITranslateStudio.Providers.OpenAI;

internal sealed record OpenAiCompatibleSettings
{
    public string BaseUrl { get; init; } = "https://api.openai.com/v1";

    public string ChatCompletionsPath { get; init; } = "/chat/completions";

    public bool ApiKeyRequired { get; init; } = true;

    public double? Temperature { get; init; }

    public static OpenAiCompatibleSettings Parse(string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return new OpenAiCompatibleSettings();
        }

        return JsonConvert.DeserializeObject<OpenAiCompatibleSettings>(settingsJson) ?? new OpenAiCompatibleSettings();
    }
}
