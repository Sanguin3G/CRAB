using Crab.Contracts.AI;
using Crab.Contracts.Speech;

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
    ReasoningPreference Reasoning = ReasoningPreference.Automatic,
    LiveSpeechProvider LiveSpeechProvider = LiveSpeechProvider.Browser,
    UploadedAudioTranscriptionProvider UploadedAudioTranscriptionProvider = UploadedAudioTranscriptionProvider.GeminiTranscribe,
    string? SelectedMicrophone = null,
    bool HoldToRecord = true,
    string SpeechLanguage = "auto");
