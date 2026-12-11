using Crab.Contracts.AI;

namespace Crab.Web.Configuration;

/// <summary>Display metadata for the two model profiles. The API owns the actual model routing.</summary>
public static class CrabModelProfileCatalog
{
    private sealed record Entry(string Name, string ModelLabel, string ModelId, string SettingsLabel, string Description);

    private static readonly Entry Unavailable = new(
        "Unavailable", "Unavailable model", "Unavailable", "Unavailable profile", "This profile is not available.");

    private static readonly Dictionary<CrabModelProfile, Entry> Entries = new()
    {
        [CrabModelProfile.Economy] = new(
            "Economy",
            "Gemini 3.5 Flash-Lite",
            "gemini-3.5-flash-lite",
            "Economy · Recommended",
            "Fast and efficient for everyday CRM work."),
        [CrabModelProfile.Demo] = new(
            "Demo",
            "Gemini 4 Hydrogen",
            "gemini-4-hydrogen",
            "Demo",
            "Higher capability for complex analysis and presentation demos."),
    };

    private static Entry Get(CrabModelProfile profile) => Entries.GetValueOrDefault(profile, Unavailable);

    public static string ProfileName(CrabModelProfile profile) => Get(profile).Name;

    public static string ProviderModelLabel(CrabModelProfile profile) => Get(profile).ModelLabel;

    public static string Label(CrabModelProfile profile) =>
        Entries.ContainsKey(profile) ? $"{ProfileName(profile)} · {ProviderModelLabel(profile)}" : Unavailable.SettingsLabel;

    public static string SettingsLabel(CrabModelProfile profile) => Get(profile).SettingsLabel;

    public static string Description(CrabModelProfile profile) => Get(profile).Description;

    public static string ModelId(CrabModelProfile profile) => Get(profile).ModelId;
}
