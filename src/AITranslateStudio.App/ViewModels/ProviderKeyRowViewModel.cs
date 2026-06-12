using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.App.ViewModels;

public sealed class ProviderKeyRowViewModel
{
    public ProviderKeyRowViewModel(Guid profileId, string profileName, ProviderKey key)
    {
        ProfileId = profileId;
        KeyId = key.Id;
        DisplayName = key.DisplayName;
        ProfileName = profileName;
        Priority = key.Priority.ToString();
        Status = key.IsEnabled ? "Enabled" : "Disabled";
        LastUsed = key.LastUsedAtUtc?.ToLocalTime().ToString("g") ?? "-";
        Cooldown = key.CooldownUntilUtc is null ? "-" : key.CooldownUntilUtc.Value.ToLocalTime().ToString("g");
        LastError = string.IsNullOrWhiteSpace(key.LastError) ? "-" : key.LastError;
    }

    public Guid ProfileId { get; }

    public Guid KeyId { get; }

    public string DisplayName { get; }

    public string ProfileName { get; }

    public string Priority { get; }

    public string Status { get; }

    public string LastUsed { get; }

    public string Cooldown { get; }

    public string LastError { get; }
}
