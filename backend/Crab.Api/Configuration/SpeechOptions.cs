using Crab.Integration.Configuration;
namespace Crab.Api.Configuration;

public sealed class SpeechOptions
{
    public const string SectionName = "Speech";
    public string ModelPath { get; set; } = "artifacts/models/whisper/ggml-small.bin";
    public string DefaultLanguage { get; set; } = "auto";
    public int MaxDurationSeconds { get; set; } = 60;
    public long MaxRequestBytes { get; set; } = 6_000_000;
    public GeminiTranscriptionOptions Gemini { get; set; } = new();

    public sealed class GeminiTranscriptionOptions
    {
        public string Model { get; set; } = "gemini-3.5-transcribe";

        public string LiveModel { get; set; } = "gemini-3.5-transcribe-live";

        // Composer dictation is editable input rather than an evidentiary transcript.
        public string LiveMode { get; set; } = "SMART";

        public string[] CustomVocabulary { get; set; } =
        [
            "CRAB", "CRM", "Relationship Manager", "Nguyễn Văn An", "Nguyễn Minh Anh",
            "opportunity", "campaign", "term deposit", "Family Protection", "CUS", "OPP", "CMP"
        ];
    }
}
