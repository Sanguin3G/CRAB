namespace Crab.Contracts.Speech;

/// <summary>
/// Provider used for live microphone dictation. Browser recognition is the
/// interactive default when the current browser supports it; LocalWhisper is
/// the private/offline alternative.
/// </summary>
public enum LiveSpeechProvider
{
    Browser,
    LocalWhisper
}

/// <summary>
/// Provider reserved for future uploaded-audio transcription. This is kept
/// separate from live microphone dictation because the provider capabilities
/// and privacy boundary differ.
/// </summary>
public enum UploadedAudioTranscriptionProvider
{
    GeminiTranscribe,
    LocalWhisper
}

public sealed record SpeechProviderStatus(
    bool LocalWhisperAvailable,
    bool GeminiTranscribeConfigured);
