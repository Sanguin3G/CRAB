using Crab.Contracts.Speech;
using Crab.Web.Components.Workspace;
using Crab.Web.Preferences;

namespace Crab.Web.Tests;

public sealed class SpeechInputTests
{
    [Theory]
    [InlineData("vi", "vi-VN")]
    [InlineData("en", "en-US")]
    [InlineData("auto", "vi-VN")]
    [InlineData("unexpected", "vi-VN")]
    public void Browser_language_mapping_is_explicit(string language, string expected)
    {
        Assert.Equal(expected, SpeechInputCatalog.BrowserLanguage(language));
    }

    [Theory]
    [InlineData("auto", "auto")]
    [InlineData("vi", "vi")]
    [InlineData("en", "en")]
    [InlineData("fr", "auto")]
    [InlineData(null, "auto")]
    public void Whisper_language_normalization_keeps_auto_separate(string? language, string expected)
    {
        Assert.Equal(expected, SpeechInputCatalog.NormalizeLanguage(language));
    }

    [Fact]
    public void Live_and_uploaded_audio_provider_preferences_are_independent()
    {
        var preferences = new UserPreferences(
            LiveSpeechProvider: LiveSpeechProvider.Browser,
            UploadedAudioTranscriptionProvider: UploadedAudioTranscriptionProvider.LocalWhisper);

        Assert.Equal(LiveSpeechProvider.Browser, preferences.LiveSpeechProvider);
        Assert.Equal(UploadedAudioTranscriptionProvider.LocalWhisper, preferences.UploadedAudioTranscriptionProvider);
    }

    [Fact]
    public void Gemini_live_is_a_live_provider_without_changing_uploaded_audio_provider()
    {
        var preferences = new UserPreferences(
            LiveSpeechProvider: LiveSpeechProvider.GeminiLive,
            UploadedAudioTranscriptionProvider: UploadedAudioTranscriptionProvider.GeminiTranscribe);

        Assert.Equal(LiveSpeechProvider.GeminiLive, preferences.LiveSpeechProvider);
        Assert.Equal(UploadedAudioTranscriptionProvider.GeminiTranscribe, preferences.UploadedAudioTranscriptionProvider);
    }

    [Fact]
    public void Interim_results_replace_one_another_and_final_text_commits_once()
    {
        var transcript = new BrowserSpeechTranscriptState();

        transcript.SetInterim("Nguyễn...");
        transcript.SetInterim("Nguyễn Văn...");

        Assert.Equal("Nguyễn Văn...", transcript.InterimText);
        Assert.Equal("Nguyễn Văn An", transcript.Commit("Nguyễn Văn An"));
        Assert.Equal(string.Empty, transcript.InterimText);
        Assert.Equal(string.Empty, transcript.Commit("Nguyễn Văn An"));
    }

    [Fact]
    public void Aborting_browser_speech_discards_interim_text()
    {
        var transcript = new BrowserSpeechTranscriptState();
        transcript.SetInterim("Do not keep this");

        transcript.Abort();

        Assert.Equal(string.Empty, transcript.InterimText);
        Assert.Equal(string.Empty, transcript.Commit("Cancelled result"));
    }
}
