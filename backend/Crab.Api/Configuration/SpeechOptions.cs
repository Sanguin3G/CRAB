namespace Crab.Api.Configuration;

public sealed class SpeechOptions
{
    public const string SectionName = "Speech";
    public string ModelPath { get; set; } = "artifacts/models/whisper/ggml-small.bin";
    public string DefaultLanguage { get; set; } = "auto";
    public int MaxDurationSeconds { get; set; } = 60;
    public long MaxRequestBytes { get; set; } = 6_000_000;
}
