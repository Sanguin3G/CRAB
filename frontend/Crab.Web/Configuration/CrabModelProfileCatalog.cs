using Crab.Contracts.AI;

namespace Crab.Web.Configuration;

public static class CrabModelProfileCatalog
{
    public static string ProfileName(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "Economy",
            CrabModelProfile.Demo => "Demo",
            _ => "Unavailable"
        };

    public static string ProviderModelLabel(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "Gemini 3.5 Flash-Lite",
            CrabModelProfile.Demo => "Gemini 3.6 Flash",
            _ => "Unavailable model"
        };

    public static string Label(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "Economy · Gemini 3.5 Flash-Lite",
            CrabModelProfile.Demo => "Demo · Gemini 3.6 Flash",
            _ => "Unavailable profile"
        };

    public static string SettingsLabel(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "Economy · Recommended",
            CrabModelProfile.Demo => "Demo",
            _ => "Unavailable profile"
        };

    public static string Description(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "Fast and efficient for everyday CRM work.",
            CrabModelProfile.Demo => "Higher capability for complex analysis and presentation demos.",
            _ => "This profile is not available."
        };

    public static string ModelId(CrabModelProfile profile) =>
        profile switch
        {
            CrabModelProfile.Economy => "gemini-3.5-flash-lite",
            CrabModelProfile.Demo => "gemini-3.6-flash",
            _ => "Unavailable"
        };
}
