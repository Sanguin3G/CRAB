namespace Crab.Contracts.Speech;

/// <summary>
/// Provider used for live microphone dictation. Browser recognition is the
/// interactive default when the current browser supports it; LocalWhisper is
/// the private/offline alternative.
/// </summary>
public enum LiveSpeechProvider
{
    Browser,
    GeminiLive,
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
    bool GeminiTranscribeConfigured,
    bool GeminiLiveConfigured);

public sealed record GeminiLiveTokenRequest(string Language = "auto");

/// <summary>
/// An opaque constrained-session value. This is never a CRAB bearer token or
/// Gemini API key and is held in browser memory only for one Live session.
/// </summary>
public sealed record GeminiLiveTokenResponse(string Token, DateTimeOffset ExpiresAtUtc);
