using Crab.Contracts.AI;

namespace Crab.Web.Preferences;

public enum ThemePreference
{
    System,
    Dark,
    Light
}

public sealed record UserPreferences(
    ThemePreference Theme = ThemePreference.System,
    CrabModelProfile DefaultModel = CrabModelProfile.Economy,
    ReasoningPreference Reasoning = ReasoningPreference.Automatic);
