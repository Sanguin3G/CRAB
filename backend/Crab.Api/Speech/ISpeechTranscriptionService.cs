namespace Crab.Api.Speech;

public interface ISpeechTranscriptionService
{
    bool IsAvailable { get; }

    Task<SpeechTranscriptionResult> TranscribeAsync(Stream wavAudio, string language, CancellationToken cancellationToken = default);
}

public sealed record SpeechTranscriptionResult(string Text, string? DetectedLanguage = null, int? DurationMs = null);

public sealed class SpeechModelMissingException(string message) : Exception(message);
public sealed class SpeechAudioException(string message) : Exception(message);
