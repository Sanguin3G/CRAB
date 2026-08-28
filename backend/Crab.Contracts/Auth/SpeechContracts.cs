namespace Crab.Contracts.Auth;

public sealed record SpeechTranscriptionResult(string Text, string? DetectedLanguage = null, int? DurationMs = null);
